using Apolo.Pages;
using Apolo.Services;
using Apolo.ViewModels;
using Apolo.Views;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;
using Models;
using Repository;
using Serilog;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using ViewModels;
using WinRT;

namespace Apolo
{
    public static class NavigationTags
    {
        public const string Sessions = "sessions";
        public const string Invoicing = "invoicing";
        public const string Payers = "payers";
        public const string Clients = "clients";
        public const string Services = "services";
        public const string Specifications = "specifications";
        public const string Dashboard = "dashboard";
        public const string Proposal = "proposal";
        public const string Settings = "settings";
    }
    public sealed partial class MainWindow : Window, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private BaseViewModel? _currentViewModel;
        public BaseViewModel? CurrentViewModel
        {
            get => _currentViewModel;
            set
            {
                if (_currentViewModel != value)
                {
                    if (_currentViewModel != null)
                    {
                        _currentViewModel.PropertyChanged -= CurrentViewModel_PropertyChanged;
                    }
                    _currentViewModel = value;
                    if (_currentViewModel != null)
                    {
                        _currentViewModel.PropertyChanged += CurrentViewModel_PropertyChanged;
                    }
                    OnPropertyChanged();
                    Bindings.Update();
                }
            }
        }

        private void CurrentViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            Bindings.Update();
        }

        public InfoBarSeverity GetInfoBarSeverity(InfoBarType type) => type switch
        {
            InfoBarType.Success => InfoBarSeverity.Success,
            InfoBarType.Warning => InfoBarSeverity.Warning,
            InfoBarType.Error => InfoBarSeverity.Error,
            InfoBarType.Info => InfoBarSeverity.Informational,
            _ => InfoBarSeverity.Informational
        };

        public Visibility GetProgressBarVisibility(bool isBusy) =>
            isBusy ? Visibility.Visible : Visibility.Collapsed;

        public Visibility GetActionButtonVisibility(string? text) =>
            string.IsNullOrWhiteSpace(text) ? Visibility.Collapsed : Visibility.Visible;

        MicaController? _mica;
        SystemBackdropConfiguration? _config;
        private bool _hasCheckedUnpaidSessions;

        public MainWindow()
        {
            InitializeComponent();
            TrySetMicaBackdrop();
            ExtendsContentIntoTitleBar = true;
            Loc.LanguageChanged += Loc_LanguageChanged;
            RootFrame.Navigated += RootFrame_Navigated;
            NavView.SelectedItem = NavView.MenuItems[0] as NavigationViewItem;
            RootFrame.Navigate(typeof(SessionsPage));
        }

        private void RootFrame_Navigated(object sender, NavigationEventArgs e)
        {
            UpdateCurrentViewModel();
        }

        private void UpdateCurrentViewModel()
        {
            if (RootFrame.Content is Page page)
            {
                if (page.DataContext is BaseViewModel vm)
                {
                    CurrentViewModel = vm;
                }
                else
                {
                    page.DataContextChanged -= Page_DataContextChanged;
                    page.DataContextChanged += Page_DataContextChanged;
                }
            }
            else
            {
                CurrentViewModel = null;
            }
        }

        private void Page_DataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
        {
            if (sender is Page page)
            {
                page.DataContextChanged -= Page_DataContextChanged;
                if (page.DataContext is BaseViewModel vm)
                {
                    CurrentViewModel = vm;
                }
            }
        }

        private void Loc_LanguageChanged(object? sender, EventArgs e)
        {
            // This forces all {x:Bind} elements in this XAML file to re-fetch their properties
            this.Bindings.Update();

            if (RootFrame.CurrentSourcePageType != null)
            {
                // Capture the current page and any parameters it was passed
                var currentPageType = RootFrame.CurrentSourcePageType;

                // Temporarily disable the cache. 
                // If we don't do this, WinUI might pull the old English/Spanish page from memory instead of rebuilding it.
                var oldCacheSize = RootFrame.CacheSize;
                RootFrame.CacheSize = 0;

                // Re-navigate to the exact same page, suppressing the animation so it looks like an instant text swap
                RootFrame.Navigate(
                    currentPageType,
                    null,
                    new SuppressNavigationTransitionInfo());

                // Restore the original cache size
                RootFrame.CacheSize = oldCacheSize;
            }
        }

        bool TrySetMicaBackdrop()
        {
            if (!MicaController.IsSupported())
                return false;

            _config = new SystemBackdropConfiguration
            {
                IsInputActive = true,
                Theme = SystemBackdropTheme.Default
            };

            _mica = new MicaController();
            _mica.AddSystemBackdropTarget(this.As<ICompositionSupportsSystemBackdrop>());
            _mica.SetSystemBackdropConfiguration(_config);
            return true;
        }

        private async void Window_Activated(object sender, WindowActivatedEventArgs e)
        {
            System.ArgumentNullException.ThrowIfNull(e);
            if (!_hasCheckedUnpaidSessions)
            {
                _hasCheckedUnpaidSessions = true;
                await CheckOverdueUnpaidSessionsAsync();
            }
        }

        private async Task CheckOverdueUnpaidSessionsAsync()
        {
            try
            {
                if (Application.Current is not App app) return;

                using var scope = app.Services.CreateScope();
                var profileService = scope.ServiceProvider.GetRequiredService<IUserProfileService>();
                var profile = await profileService.LoadProfileAsync();

                if (profile.UnpaidNotificationMonths <= 0)
                    return;

                var cutoffDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(-profile.UnpaidNotificationMonths));
                var sessionRepository = scope.ServiceProvider.GetRequiredService<ISessionRepository>();
                var overdueSessions = (await sessionRepository.GetSessionsAsync(
                    clientName: string.Empty,
                    payerName: string.Empty,
                    isPaid: false,
                    startDate: null,
                    endDate: cutoffDate)).ToList();

                if (overdueSessions.Count == 0)
                    return;

                var message = FormatUnpaidSessionsMessage(
                    overdueSessions,
                    profile.UnpaidNotificationMonths,
                    CurrencyHelper.NormalizeCode(profile.Currency));

                var cutoffArgument = cutoffDate.ToString("yyyy-MM-dd");
                var notification = new AppNotificationBuilder()
                    .AddArgument("action", "viewUnpaidSessions")
                    .AddArgument("cutoff", cutoffArgument)
                    .AddText(Loc.App_UnpaidSessionsTitle)
                    .AddText(message)
                    .AddButton(new AppNotificationButton(Loc.App_ViewSessions)
                        .AddArgument("action", "viewUnpaidSessions")
                        .AddArgument("cutoff", cutoffArgument))
                    .BuildNotification();

                AppNotificationManager.Default.Show(notification);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to check overdue unpaid sessions on startup.");
            }
        }

        private static string FormatUnpaidSessionsMessage(List<SessionSummary> overdueSessions, int months, string currency)
        {
            var totalAmount = overdueSessions.Sum(s => s.FinalPrice);
            var formattedTotal = CurrencyHelper.Format(totalAmount, currency);

            const int maxClientsShown = 5;
            var groupedClients = overdueSessions
                .GroupBy(s => s.ClientName)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key)
                .Select(g => $"{g.Key} ({g.Count()})")
                .ToList();

            string clientsSummary;
            if (groupedClients.Count > maxClientsShown)
            {
                var remaining = groupedClients.Count - maxClientsShown;
                clientsSummary = string.Join(", ", groupedClients.Take(maxClientsShown))
                    + $", {Loc.F("App/UnpaidSessionsMoreClients", remaining)}";
            }
            else
            {
                clientsSummary = string.Join(", ", groupedClients);
            }

            return Loc.F(
                "App/UnpaidSessionsMessage",
                overdueSessions.Count,
                months,
                formattedTotal,
                clientsSummary);
        }

        public async Task NavigateToUnpaidSessionsAsync(DateOnly cutoffDate)
        {
            NavView.SelectionChanged -= NavView_SelectionChanged;
            foreach (var item in NavView.MenuItems)
            {
                if (item is NavigationViewItem navItem && navItem.Tag?.ToString() == NavigationTags.Sessions)
                {
                    NavView.SelectedItem = navItem;
                    break;
                }
            }
            NavView.SelectionChanged += NavView_SelectionChanged;

            if (RootFrame.Content is SessionsPage sessionsPage)
            {
                await sessionsPage.ShowUnpaidSessionsUntilAsync(cutoffDate);
            }
            else
            {
                RootFrame.Navigate(typeof(SessionsPage), cutoffDate);
            }
        }

        private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            var tag = (args.SelectedItem as NavigationViewItem)?.Tag?.ToString();
            switch (tag)
            {
                case NavigationTags.Sessions:
                    RootFrame.Navigate(typeof(SessionsPage));
                    break;
                case NavigationTags.Invoicing:
                    RootFrame.Navigate(typeof(InvoicesPage));
                    break;
                case NavigationTags.Payers:
                    RootFrame.Navigate(typeof(PayersPage)); 
                    break;
                case NavigationTags.Clients:
                    RootFrame.Navigate(typeof(ClientsPage));
                    break;
                case NavigationTags.Services:
                    RootFrame.Navigate(typeof(ServicesPage));
                    break;
                case NavigationTags.Specifications:
                    RootFrame.Navigate(typeof(SpecificationsPage));
                    break;
                case NavigationTags.Dashboard:
                    RootFrame.Navigate(typeof(DashboardPage));
                    break;
                case NavigationTags.Proposal:
                    RootFrame.Navigate(typeof(ProposalPage));
                    break;
                case NavigationTags.Settings:
                    RootFrame.Navigate(typeof(SettingsPage));
                    break;
            }
        }

        public void NavigateToInvoice(Guid id, string mode)
        {
            NavView.SelectionChanged -= NavView_SelectionChanged;
            foreach (var item in NavView.MenuItems)
            {
                if (item is NavigationViewItem navItem && navItem.Tag?.ToString() == NavigationTags.Invoicing)
                {
                    NavView.SelectedItem = navItem;
                    break;
                }
            }
            NavView.SelectionChanged += NavView_SelectionChanged;

            RootFrame.Navigate(typeof(InvoicesPage), $"{mode}:{id}");
        }
    }
}
