using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Models;
using System;
using System.Linq;
using ViewModels;

namespace Apolo.Controls
{
    public sealed partial class SessionFormDialog : UserControl
    {
        private const double TwoColumnBreakpoint = 920.0;

        public SessionFormViewModel ViewModel { get; }

        public SessionFormDialog(SessionFormViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel;
        }

        public SessionFormDialog(SessionsBaseViewModel parentVM)
            : this(new SessionFormViewModel(
                parentVM._loc,
                parentVM._userProfileService,
                parentVM.Clients,
                parentVM.Services,
                parentVM.GetSpecificationOptionsAsync))
        {
        }

        public SessionFormDialog(SessionsBaseViewModel parentVM, SessionViewModel session)
            : this(new SessionFormViewModel(
                parentVM._loc,
                parentVM._userProfileService,
                parentVM.Clients,
                parentVM.Services,
                session,
                parentVM.GetSpecificationOptionsAsync))
        {
        }

        public SessionFormDialog(SessionsBaseViewModel parentVM, SpecificationSummary spec)
            : this(new SessionFormViewModel(
                parentVM._loc,
                parentVM._userProfileService,
                parentVM.Clients,
                parentVM.Services,
                spec,
                parentVM.GetSpecificationOptionsAsync))
        {
        }

        private void Dialog_Loaded(object sender, RoutedEventArgs e)
        {
            if (XamlRoot != null)
            {
                XamlRoot.Changed -= XamlRoot_Changed;
                XamlRoot.Changed += XamlRoot_Changed;
            }
            UpdateResponsiveLayout();
        }

        private void Dialog_Unloaded(object sender, RoutedEventArgs e)
        {
            if (XamlRoot != null)
            {
                XamlRoot.Changed -= XamlRoot_Changed;
            }
        }

        private void XamlRoot_Changed(XamlRoot sender, XamlRootChangedEventArgs args)
        {
            UpdateResponsiveLayout();
        }

        private void UpdateResponsiveLayout()
        {
            double windowWidth = XamlRoot?.Size.Width > 0 ? XamlRoot.Size.Width : 1024.0;
            double windowHeight = XamlRoot?.Size.Height > 0 ? XamlRoot.Size.Height : 768.0;
            MainScrollViewer.MaxHeight = Math.Clamp(windowHeight - 230.0, 260.0, 580.0);

            bool useTwoColumns = !ViewModel.IsEditMode && windowWidth >= TwoColumnBreakpoint;
            double targetWidth = useTwoColumns
                ? Math.Min(820.0, windowWidth - 96.0)
                : Math.Clamp(windowWidth - 96.0, 280.0, 520.0);

            RootGrid.Width = targetWidth;

            if (useTwoColumns)
            {
                Grid.SetRow(SessionDetailsCard, 0);
                Grid.SetColumn(SessionDetailsCard, 0);

                Grid.SetRow(PricingCard, 1);
                Grid.SetColumn(PricingCard, 0);
                PricingCard.Margin = new Thickness(0, 12, 0, 0);

                Grid.SetRow(DatesCard, 0);
                Grid.SetRowSpan(DatesCard, 2);
                Grid.SetColumn(DatesCard, 1);
                DatesCard.Margin = new Thickness(16, 0, 0, 0);
            }
            else
            {
                Grid.SetRow(SessionDetailsCard, 0);
                Grid.SetColumn(SessionDetailsCard, 0);

                Grid.SetRow(DatesCard, 1);
                Grid.SetRowSpan(DatesCard, 1);
                Grid.SetColumn(DatesCard, 0);
                DatesCard.Margin = new Thickness(0, 12, 0, 0);

                Grid.SetRow(PricingCard, ViewModel.IsEditMode ? 1 : 2);
                Grid.SetColumn(PricingCard, 0);
                PricingCard.Margin = new Thickness(0, 12, 0, 0);
            }

            bool stackToggles = targetWidth < 460.0;
            if (stackToggles)
            {
                Grid.SetRow(OnlineToggle, 0);
                Grid.SetColumn(OnlineToggle, 0);
                Grid.SetColumnSpan(OnlineToggle, 3);

                Grid.SetRow(WeekendToggle, 1);
                Grid.SetColumn(WeekendToggle, 0);
                Grid.SetColumnSpan(WeekendToggle, 3);

                Grid.SetRow(LateCancelToggle, 2);
                Grid.SetColumn(LateCancelToggle, 0);
                Grid.SetColumnSpan(LateCancelToggle, 3);
            }
            else
            {
                Grid.SetRow(OnlineToggle, 0);
                Grid.SetColumn(OnlineToggle, 0);
                Grid.SetColumnSpan(OnlineToggle, 1);

                Grid.SetRow(WeekendToggle, 0);
                Grid.SetColumn(WeekendToggle, 1);
                Grid.SetColumnSpan(WeekendToggle, 1);

                Grid.SetRow(LateCancelToggle, 0);
                Grid.SetColumn(LateCancelToggle, 2);
                Grid.SetColumnSpan(LateCancelToggle, 1);
            }
        }

        private void ClientBox_SuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
        {
            if (args.SelectedItem is ClientOption selectedClient)
            {
                ViewModel.SelectedClient = selectedClient;
                sender.Text = selectedClient.FullName;
            }
        }

        private void ClientBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
            {
                if (string.IsNullOrWhiteSpace(sender.Text))
                {
                    ViewModel.SelectedClient = null;
                }
            }
        }

        private void DatesCalendarView_SelectedDatesChanged(CalendarView sender, CalendarViewSelectedDatesChangedEventArgs args)
        {
            if (ViewModel.IsEditMode) return;

            var dates = sender.SelectedDates.Select(d => DateOnly.FromDateTime(d.DateTime));
            ViewModel.SetSelectedDates(dates);
        }
    }
}
