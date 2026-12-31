using Apolo.Controls;
using Apolo.Services;
using Apolo.ViewModels;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Linq;
using System.Threading.Tasks;
using ViewModels;
using Windows.Storage;

namespace Apolo.Views
{
    public sealed partial class InvoicesPage : Page
    {
        private string? _pendingNavigationParameter;

        public BillsViewModel ViewModel => (BillsViewModel)DataContext;

        public InvoicesPage()
        {
            InitializeComponent();
            DataContext = Ioc.Default.GetService<BillsViewModel>();
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            _pendingNavigationParameter = e.Parameter as string;

            if (ViewModel != null)
            {
                if (string.IsNullOrWhiteSpace(_pendingNavigationParameter) ||
                    (!_pendingNavigationParameter.StartsWith("payer:", StringComparison.OrdinalIgnoreCase) &&
                     !_pendingNavigationParameter.StartsWith("document:", StringComparison.OrdinalIgnoreCase)))
                {
                    ViewModel.FilterBillName = string.Empty;
                    ViewModel.FilterPayerName = string.Empty;
                    ViewModel.SelectedDocumentTypeIndex = 0;
                    ViewModel.SelectedPaymentStatusIndex = 0;
                    ViewModel.FilterStartDate = DateTimeOffset.Now.AddMonths(-2);
                    ViewModel.FilterEndDate = null;
                }

                await ViewModel.RefreshProfileAsync();
            }
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (ViewModel is null)
                return;

            string? navParam = _pendingNavigationParameter;
            _pendingNavigationParameter = null;

            if (!string.IsNullOrWhiteSpace(navParam) && navParam.StartsWith("payer:", StringComparison.OrdinalIgnoreCase))
            {
                if (Guid.TryParse(navParam["payer:".Length..], out Guid payerId))
                {
                    string payerName = await ViewModel.GetPayerNameAsync(payerId);
                    ViewModel.FilterPayerName = payerName;
                    ViewModel.SelectedPaymentStatusIndex = 2; // Unpaid
                    ViewModel.FilterStartDate = null;
                    ViewModel.IsFilterPanelOpen = true;
                }

                await ViewModel.LoadAsync();
                return;
            }

            if (!string.IsNullOrWhiteSpace(navParam) && navParam.StartsWith("document:", StringComparison.OrdinalIgnoreCase))
            {
                if (Guid.TryParse(navParam["document:".Length..], out Guid docId))
                {
                    var target = await ViewModel.GetBillByIdAsync(docId);

                    if (target is not null)
                    {
                        ViewModel.FilterBillName = target.Name;
                        ViewModel.FilterPayerName = string.Empty;
                        ViewModel.SelectedDocumentTypeIndex = 0;
                        ViewModel.SelectedPaymentStatusIndex = 0;
                        ViewModel.FilterStartDate = null;
                        ViewModel.FilterEndDate = null;
                        ViewModel.IsFilterPanelOpen = true;

                        await ViewModel.LoadAsync();
                        ViewModel.Bills.Clear();
                        ViewModel.Bills.Add(target);
                        return;
                    }
                }
            }

            await ViewModel.LoadAsync();
        }

        private async void ApplyFilters_Click(object sender, RoutedEventArgs e)
        {
            await ViewModel.LoadAsync();

            if (FilterSplitView.DisplayMode == SplitViewDisplayMode.Overlay)
            {
                FilterSplitView.IsPaneOpen = false;
            }
        }

        private async void NewBill_Click(object sender, RoutedEventArgs e)
        {
            var formControl = new BillingFormDialog(ViewModel);
            var dialog = CreateFormDialog(formControl.ViewModel, Loc.Buttons_Create, formControl);

            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary)
            {
                await ViewModel.AddBillAsync(formControl.ViewModel);
            }
        }

        private async void EditBill_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not MenuFlyoutItem item || item.DataContext is not BillViewModel row)
                return;

            await OpenEditBillDialogAsync(row);
        }

        private async Task OpenEditBillDialogAsync(BillViewModel bill)
        {
            var formControl = new BillingFormDialog(ViewModel, bill);
            var dialog = CreateFormDialog(formControl.ViewModel, Loc.Buttons_Save, formControl);

            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary)
            {
                await ViewModel.UpdateBillAsync(formControl.ViewModel);
            }
        }

        private async void ExportBill_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not MenuFlyoutItem item || item.DataContext is not BillViewModel row)
                return;

            await ViewModel.ExportBillAsync(row);
        }

        private async void ShareBill_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.DataContext is not BillViewModel row)
                return;

            await ViewModel.ShareBillAsync(row);
        }

        private async void DeleteBill_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not MenuFlyoutItem item || item.DataContext is not BillViewModel row)
                return;

            Guid? id = await ConfirmationDialog.ConfirmMenuItemAction(sender, Loc.Action_DeleteBill);
            if (id is not null)
            {
                await ViewModel.DeleteBillAsync(row);
            }
        }

        private ContentDialog CreateFormDialog(BillingFormViewModel formViewModel, string primaryButtonText, UIElement content)
        {
            var dialog = new ContentDialog
            {
                PrimaryButtonText = primaryButtonText,
                CloseButtonText = Loc.Buttons_Cancel,
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = Content.XamlRoot,
                Content = content
            };
            dialog.Resources["ContentDialogMaxWidth"] = 920d;

            BindingOperations.SetBinding(dialog, ContentDialog.IsPrimaryButtonEnabledProperty, new Binding
            {
                Source = formViewModel,
                Path = new PropertyPath("IsPrimaryButtonEnabled"),
                Mode = BindingMode.OneWay
            });

            BindingOperations.SetBinding(dialog, ContentDialog.TitleProperty, new Binding
            {
                Source = formViewModel,
                Path = new PropertyPath("DialogTitle"),
                Mode = BindingMode.OneWay
            });

            return dialog;
        }
    }
}
