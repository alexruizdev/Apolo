using Apolo.ViewModels;
using Microsoft.UI.Xaml.Controls;
using ViewModels;

namespace Apolo.Controls
{
    public sealed partial class StudentFormDialog : UserControl
    {
        public StudentFormViewModel ViewModel { get; }

        public StudentFormDialog(StudentFormViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel;
        }

        public StudentFormDialog(StudentsViewModel parentVM)
            : this(new StudentFormViewModel(parentVM.Payers, parentVM._loc, parentVM._userProfileService))
        {
        }

        public StudentFormDialog(StudentsViewModel parentVM, StudentViewModel student)
            : this(new StudentFormViewModel(parentVM.Payers, student, parentVM._loc, parentVM._userProfileService))
        {
        }
    }
}
