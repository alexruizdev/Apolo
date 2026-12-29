using Microsoft.UI.Xaml.Controls;
using Models;
using ViewModels;

namespace Apolo.Controls
{
    public sealed partial class SpecificationFormDialog : UserControl
    {
        public SpecificationFormViewModel ViewModel { get; }

        public SpecificationFormDialog(SpecificationFormViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel;
        }

        public SpecificationFormDialog(SessionsBaseViewModel parentVM)
            : this(new SpecificationFormViewModel(
                parentVM._loc,
                parentVM._userProfileService,
                parentVM.Clients,
                parentVM.Services))
        {
        }

        public SpecificationFormDialog(SessionsBaseViewModel parentVM, SpecificationSummary specification)
            : this(new SpecificationFormViewModel(
                parentVM._loc,
                parentVM._userProfileService,
                parentVM.Clients,
                parentVM.Services,
                specification))
        {
        }

        public SpecificationFormDialog(SessionsBaseViewModel parentVM, SpecificationViewModel specification)
            : this(new SpecificationFormViewModel(
                parentVM._loc,
                parentVM._userProfileService,
                parentVM.Clients,
                parentVM.Services,
                specification))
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
    }
}
