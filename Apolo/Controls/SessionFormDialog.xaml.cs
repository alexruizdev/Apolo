using Microsoft.UI.Xaml.Controls;
using Models;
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
                parentVM.Students,
                parentVM.Services,
                parentVM.GetSpecificationOptionsAsync))
        {
        }

        public SessionFormDialog(SessionsBaseViewModel parentVM, SessionViewModel session)
            : this(new SessionFormViewModel(
                parentVM._loc,
                parentVM._userProfileService,
                parentVM.Students,
                parentVM.Services,
                session,
                parentVM.GetSpecificationOptionsAsync))
        {
        }

        public SessionFormDialog(SessionsBaseViewModel parentVM, SpecificationSummary spec)
            : this(new SessionFormViewModel(
                parentVM._loc,
                parentVM._userProfileService,
                parentVM.Students,
                parentVM.Services,
                spec,
                parentVM.GetSpecificationOptionsAsync))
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
