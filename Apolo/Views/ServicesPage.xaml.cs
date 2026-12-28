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

namespace Apolo.Views;

public sealed partial class ServicesPage : Page
{
    public ServicesViewModel ViewModel => (ServicesViewModel)DataContext;
    public ServicesPage()
    {
        InitializeComponent();
        DataContext = Ioc.Default.GetService<ServicesViewModel>();
    }

    private async void Page_Loaded(object sender, RoutedEventArgs e) =>
        await ViewModel.LoadAsync();

    private async void DeleteService_Click(object sender, RoutedEventArgs e)
    {
        Guid? id = await ConfirmationDialog.ConfirmButtonItemAction(sender, Loc.Action_DeleteService);
        if (id is not null)
            await ViewModel.DeleteServiceAsync(id.Value);
    }

    private async void EditService_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.DataContext is not ServiceViewModel item)
            return;

        var formControl = new ServiceFormDialog(ViewModel, item);
        if (await ShowFormDialogAsync(Loc.Buttons_Save, formControl, formControl.ViewModel))
        {
            await ViewModel.UpdateServiceAsync(formControl.ViewModel.Service);
        }
    }

    private async void NewService_Click(object sender, RoutedEventArgs e)
    {
        var formControl = new ServiceFormDialog(ViewModel);
        if (await ShowFormDialogAsync(Loc.Buttons_Create, formControl, formControl.ViewModel))
        {
            await ViewModel.AddServiceAsync(formControl.ViewModel.Service);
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
