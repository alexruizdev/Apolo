using Microsoft.UI.Xaml.Controls;
using ViewModels;

namespace Apolo.Controls
{
    public sealed partial class PayerFormDialog : UserControl
    {
        public PayerFormViewModel ViewModel { get; }

        public PayerFormDialog(PayerFormViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel;
        }

        public PayerFormDialog(BaseViewModel parentVM)
            : this(new PayerFormViewModel(parentVM._loc, parentVM._userProfileService))
        {
        }

        public PayerFormDialog(BaseViewModel parentVM, PayerViewModel payer)
            : this(new PayerFormViewModel(payer, parentVM._loc, parentVM._userProfileService))
        {
        }
    }
}
