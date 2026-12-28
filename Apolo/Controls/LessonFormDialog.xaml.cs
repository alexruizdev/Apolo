using Microsoft.UI.Xaml.Controls;
using Models;
using ViewModels;

namespace Apolo.Controls
{
    public sealed partial class LessonFormDialog : UserControl
    {
        public LessonFormViewModel ViewModel { get; }

        public LessonFormDialog(LessonFormViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel;
        }

        public LessonFormDialog(LessonsBaseViewModel parentVM)
            : this(new LessonFormViewModel(
                parentVM._loc,
                parentVM._userProfileService,
                parentVM.Students,
                parentVM.Services,
                parentVM.GetSpecificationOptionsAsync))
        {
        }

        public LessonFormDialog(LessonsBaseViewModel parentVM, LessonViewModel lesson)
            : this(new LessonFormViewModel(
                parentVM._loc,
                parentVM._userProfileService,
                parentVM.Students,
                parentVM.Services,
                lesson,
                parentVM.GetSpecificationOptionsAsync))
        {
        }

        public LessonFormDialog(LessonsBaseViewModel parentVM, SpecificationSummary spec)
            : this(new LessonFormViewModel(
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
