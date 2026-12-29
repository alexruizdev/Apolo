using Apolo.ViewModels;
using Microsoft.UI.Xaml.Controls;
using ViewModels;

namespace Apolo.Controls
{
    public sealed partial class ClientFormDialog : UserControl
    {
        public ClientFormViewModel ViewModel { get; }

        public ClientFormDialog(ClientFormViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel;
        }

        public ClientFormDialog(ClientsViewModel parentVM)
            : this(new ClientFormViewModel(parentVM.Payers, parentVM._loc, parentVM._userProfileService))
        {
        }

        public ClientFormDialog(ClientsViewModel parentVM, ClientViewModel client)
            : this(new ClientFormViewModel(parentVM.Payers, client, parentVM._loc, parentVM._userProfileService))
        {
        }
    }
}
