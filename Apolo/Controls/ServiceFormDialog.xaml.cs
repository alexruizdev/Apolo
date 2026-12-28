using Microsoft.UI.Xaml.Controls;
using ViewModels;

namespace Apolo.Controls
{
    public sealed partial class ServiceFormDialog : UserControl
    {
        public ServiceFormViewModel ViewModel { get; }

        public ServiceFormDialog(ServiceFormViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel;
        }

        public ServiceFormDialog(BaseViewModel parentVM)
            : this(new ServiceFormViewModel(parentVM._loc, parentVM._userProfileService))
        {
        }

        public ServiceFormDialog(BaseViewModel parentVM, ServiceViewModel service)
            : this(new ServiceFormViewModel(service, parentVM._loc, parentVM._userProfileService))
        {
        }
    }
}
