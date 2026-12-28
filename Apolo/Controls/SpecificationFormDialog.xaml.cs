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
                parentVM.Students,
                parentVM.Services))
        {
        }

        public SpecificationFormDialog(SessionsBaseViewModel parentVM, SpecificationSummary specification)
            : this(new SpecificationFormViewModel(
                parentVM._loc,
                parentVM._userProfileService,
                parentVM.Students,
                parentVM.Services,
                specification))
        {
        }

        public SpecificationFormDialog(SessionsBaseViewModel parentVM, SpecificationViewModel specification)
            : this(new SpecificationFormViewModel(
                parentVM._loc,
                parentVM._userProfileService,
                parentVM.Students,
                parentVM.Services,
                specification))
        {
        }
        private void StudentBox_SuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
        {
            if (args.SelectedItem is StudentOption selectedStudent)
            {
                ViewModel.SelectedStudent = selectedStudent;
                sender.Text = selectedStudent.FullName;
            }
        }

        private void StudentBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            // We only care about user input adjustments (Reason == UserInput)
            if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
            {
                // If they cleared the box completely, force-reset the viewmodel state
                if (string.IsNullOrWhiteSpace(sender.Text))
                {
                    ViewModel.SelectedStudent = null;
                }
            }
        }
    }
}
