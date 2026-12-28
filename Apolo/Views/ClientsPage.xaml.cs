using Apolo.Controls;
using Apolo.Services;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using System;
using System.Threading.Tasks;
using ViewModels;

namespace Apolo.ViewModels
{
    public sealed partial class ClientsPage : Page
    {
        public ClientsViewModel ViewModel => (ClientsViewModel)DataContext;
        public ClientsPage()
        {
            InitializeComponent();
            DataContext = Ioc.Default.GetService<ClientsViewModel>();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e) =>
            await ViewModel.LoadAsync();

        private async void DeleteClient_Click(object sender, RoutedEventArgs e)
        {
            Guid? id = await ConfirmationDialog.ConfirmButtonItemAction(sender, Loc.Action_DeleteClient);
            if (id is not null)
            {
                await ViewModel.DeleteClientAsync(id.Value);
            }
        }

        private async void NewClient_Click(object sender, RoutedEventArgs e)
        {
            var formControl = new ClientFormDialog(ViewModel);
            if (await ShowFormDialogAsync(Loc.Buttons_Create, formControl, formControl.ViewModel))
            {
                await ViewModel.AddClientAsync(formControl.ViewModel.Client);
            }
        }

        private async void EditClient_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.DataContext is not ClientViewModel item)
                return;

            var formControl = new ClientFormDialog(ViewModel, item);
            if (await ShowFormDialogAsync(Loc.Buttons_Save, formControl, formControl.ViewModel))
            {
                await ViewModel.UpdateClientAsync(formControl.ViewModel.Client);
            }
        }

        private async Task<bool> ShowFormDialogAsync(string primaryButtonText, UserControl formControl, object formViewModel)
        {
            var dialog = new ContentDialog()
            {
                PrimaryButtonText = primaryButtonText,
                CloseButtonText = Loc.Buttons_Cancel,
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = Content.XamlRoot
            };

            Binding operationsBinding = new()
            {
                Source = formViewModel,
                Path = new PropertyPath("IsPrimaryButtonEnabled"),
                Mode = BindingMode.OneWay
            };
            BindingOperations.SetBinding(dialog, ContentDialog.IsPrimaryButtonEnabledProperty, operationsBinding);

            Binding dynamicTitleBinding = new()
            {
                Source = formViewModel,
                Path = new PropertyPath("DialogTitle"),
                Mode = BindingMode.OneWay
            };
            BindingOperations.SetBinding(dialog, ContentDialog.TitleProperty, dynamicTitleBinding);

            dialog.Content = formControl;
            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }
    }
}
