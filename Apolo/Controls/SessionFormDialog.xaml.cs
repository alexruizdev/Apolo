using Microsoft.UI.Xaml.Controls;
using Models;
using System;
using System.Linq;
using ViewModels;

namespace Apolo.Controls
{
    public sealed partial class SessionFormDialog : UserControl
    {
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
            // We only care about user input adjustments (Reason == UserInput)
            if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
            {
                // If they cleared the box completely, force-reset the viewmodel state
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
