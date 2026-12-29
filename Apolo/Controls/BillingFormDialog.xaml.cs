using Apolo.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Models;
using ViewModels;

namespace Apolo.Controls
{
    public sealed partial class BillingFormDialog : UserControl
    {
        public BillingFormViewModel ViewModel { get; }

        public BillingFormDialog(BillsViewModel parentViewModel)
        {
            InitializeComponent();
            var newBillSummary = Helper.NewBill() with
            {
                IrpfPercent = parentViewModel.Profile.IrpfPercent,
                IvaPercent = parentViewModel.Profile.IvaPercent
            };
            var newBill = new BillViewModel(newBillSummary);
            ViewModel = new BillingFormViewModel(
                newBill,
                parentViewModel.Payers,
                parentViewModel.GetUnbilledSessionsForPayerAsync,
                parentViewModel.GetSessionsFromBillAsync,
                parentViewModel.GetNextSequenceNumberAsync,
                parentViewModel._loc,
                parentViewModel._userProfileService,
                isEditMode: false);
        }

        public BillingFormDialog(BillsViewModel parentViewModel, BillViewModel bill)
        {
            InitializeComponent();
            var editableCopy = new BillViewModel(bill.ToSummary());
            ViewModel = new BillingFormViewModel(
                editableCopy,
                parentViewModel.Payers,
                parentViewModel.GetUnbilledSessionsForPayerAsync,
                parentViewModel.GetSessionsFromBillAsync,
                parentViewModel.GetNextSequenceNumberAsync,
                parentViewModel._loc,
                parentViewModel._userProfileService,
                isEditMode: true);
        }

        private void AddSession_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is InvoiceLine line)
            {
                ViewModel.AddSession(line);
            }
        }

        private void RemoveSession_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is InvoiceLine line)
            {
                ViewModel.RemoveSession(line);
            }
        }

        private void TogglePayment_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is InvoiceLine line)
            {
                ViewModel.ToggleSessionPayment(line);
            }
        }
    }
}
