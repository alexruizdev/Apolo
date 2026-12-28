using Apolo.Controls;
using Apolo.Services;
using Apolo.ViewModels;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using System;
using System.Threading.Tasks;
using ViewModels;

namespace Apolo.Pages
{
    public sealed partial class PayersPage : Page
    {

        public PayersViewModel ViewModel => (PayersViewModel)DataContext;
        public PayersPage()
        {
            InitializeComponent();
            DataContext = Ioc.Default.GetService<PayersViewModel>();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e) =>
            await ViewModel.LoadAsync();

        private async void DeletePayer_Click(object sender, RoutedEventArgs e)
        {
            Guid? id = await ConfirmationDialog.ConfirmButtonItemAction(sender, Loc.Action_DeletePayer);
            if (id is not null)
            {
                await ViewModel.DeletePayerAsync(id.Value);
            }
        }

        private async void EditPayer_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.DataContext is not PayerViewModel item)
                return;

            var formControl = new PayerFormDialog(ViewModel, item);
            if (await ShowFormDialogAsync(Loc.Buttons_Save, formControl, formControl.ViewModel))
            {
                await ViewModel.UpdatePayerAsync(formControl.ViewModel.Payer);
            }
        }

        private async void NewPayer_Click(object sender, RoutedEventArgs e)
        {
            var formControl = new PayerFormDialog(ViewModel);
            if (await ShowFormDialogAsync(Loc.Buttons_Create, formControl, formControl.ViewModel))
            {
                await ViewModel.AddPayerAsync(formControl.ViewModel.Payer);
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

        private void OutstandingLink_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is PayerViewModel clickedPayer)
            {
                if (App.Current is App app && app.MainWindow is MainWindow mainWindow)
                {
                    mainWindow.NavigateToInvoice(clickedPayer.Id, "payer");
                }
            }
        }
    }
}
