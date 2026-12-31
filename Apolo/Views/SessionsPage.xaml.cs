using Apolo.Controls;
using Apolo.Services;
using Apolo.ViewModels;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Navigation;
using Models;
using System;
using ViewModels;

namespace Apolo.Views
{
    public sealed partial class SessionsPage : Page
    {
        public static bool Not(bool value) => !value;

        public SessionsViewModel ViewModel => (SessionsViewModel)DataContext;
        public SessionsPage()
        {
            InitializeComponent();
            DataContext = Ioc.Default.GetService<SessionsViewModel>();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e) =>
            await ViewModel.LoadAsync();

        private async void NewSession_Click(object sender, RoutedEventArgs e)
        {
            var formControl = new SessionFormDialog(ViewModel);

            var dialog = new ContentDialog()
            {
                PrimaryButtonText = Loc.Buttons_Create,
                CloseButtonText = Loc.Buttons_Cancel,
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = Content.XamlRoot
            };
            dialog.Resources["ContentDialogMaxWidth"] = 920d;

            Binding operationsBinding = new()
            {
                Source = formControl.ViewModel,
                Path = new PropertyPath("IsPrimaryButtonEnabled"),
                Mode = BindingMode.OneWay
            };
            BindingOperations.SetBinding(dialog, ContentDialog.IsPrimaryButtonEnabledProperty, operationsBinding);

            Binding dynamicTitleBinding = new()
            {
                Source = formControl.ViewModel,
                Path = new PropertyPath("DialogTitle"),
                Mode = BindingMode.OneWay
            };
            BindingOperations.SetBinding(dialog, ContentDialog.TitleProperty, dynamicTitleBinding);

            dialog.Content = formControl;

            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary)
            {
                await ViewModel.AddSessionsAsync(formControl.ViewModel.GetSessionsToCreate());
            }

        }

        private async void DeleteSession_Click(object sender, RoutedEventArgs e)
        {
            Guid? id = await ConfirmationDialog.ConfirmMenuItemAction(sender, Loc.Action_DeleteSession);
            if (id is not null)
                await ViewModel.DeleteSessionAsync(id.Value);

        }

        private async void ChangePayment_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement element || element.DataContext is not SessionViewModel row) return;
            await ViewModel.ChangePayment(row.Id);
        }

        private async void EditSession_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not MenuFlyoutItem b || b.DataContext is not SessionViewModel row) return;

            var formControl = new SessionFormDialog(ViewModel, row);

            var dialog = new ContentDialog()
            {
                PrimaryButtonText = Loc.Buttons_Save,
                CloseButtonText = Loc.Buttons_Cancel,
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = Content.XamlRoot
            };

            Binding operationsBinding = new()
            {
                Source = formControl.ViewModel,
                Path = new PropertyPath("IsPrimaryButtonEnabled"),
                Mode = BindingMode.OneWay
            };
            BindingOperations.SetBinding(dialog, ContentDialog.IsPrimaryButtonEnabledProperty, operationsBinding);

            Binding dynamicTitleBinding = new()
            {
                Source = formControl.ViewModel,
                Path = new PropertyPath("DialogTitle"),
                Mode = BindingMode.OneWay
            };
            BindingOperations.SetBinding(dialog, ContentDialog.TitleProperty, dynamicTitleBinding);

            dialog.Content = formControl;

            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary)
            {
                await ViewModel.UpdateSessionAsync(formControl.ViewModel.Session);
            }

        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            // Call the refresh method on your ViewModel
            if (ViewModel != null)
            {
                await ViewModel.RefreshProfileAsync();

                if (e.Parameter is DateOnly endDate)
                {
                    ViewModel.FilterClientName = string.Empty;
                    ViewModel.FilterPayerName = string.Empty;
                    ViewModel.SelectedPaymentStatusIndex = 2; // Unpaid
                    ViewModel.FilterStartDate = null;
                    ViewModel.FilterEndDate = new DateTimeOffset(endDate.ToDateTime(TimeOnly.MinValue));
                }
            }
        }

        public async System.Threading.Tasks.Task ShowUnpaidSessionsUntilAsync(DateOnly endDate)
        {
            ViewModel.FilterClientName = string.Empty;
            ViewModel.FilterPayerName = string.Empty;
            ViewModel.SelectedPaymentStatusIndex = 2; // Unpaid
            ViewModel.FilterStartDate = null;
            ViewModel.FilterEndDate = new DateTimeOffset(endDate.ToDateTime(TimeOnly.MinValue));
            await ViewModel.LoadAsync();
        }

        private void InvoiceLink_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is SessionViewModel clickedSession)
            {
                if (clickedSession.BillingDocumentId == null) return;

                if (App.Current is App app && app.MainWindow is MainWindow mainWindow)
                {
                    mainWindow.NavigateToInvoice(clickedSession.BillingDocumentId.Value, "document");
                }
            }
        }
    }
}
