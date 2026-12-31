using Apolo.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Models;
using System;
using ViewModels;

namespace Apolo.Controls
{
    public sealed partial class BillingFormDialog : UserControl
    {
        private const double TwoColumnBreakpoint = 920.0;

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

        private void Dialog_Loaded(object sender, RoutedEventArgs e)
        {
            if (XamlRoot != null)
            {
                XamlRoot.Changed -= XamlRoot_Changed;
                XamlRoot.Changed += XamlRoot_Changed;
            }
            UpdateResponsiveLayout();
        }

        private void Dialog_Unloaded(object sender, RoutedEventArgs e)
        {
            if (XamlRoot != null)
            {
                XamlRoot.Changed -= XamlRoot_Changed;
            }
        }

        private void XamlRoot_Changed(XamlRoot sender, XamlRootChangedEventArgs args)
        {
            UpdateResponsiveLayout();
        }

        private void UpdateResponsiveLayout()
        {
            double windowWidth = XamlRoot?.Size.Width > 0 ? XamlRoot.Size.Width : 1024.0;
            double windowHeight = XamlRoot?.Size.Height > 0 ? XamlRoot.Size.Height : 768.0;
            double maxBodyHeight = Math.Clamp(windowHeight - 230.0, 260.0, 560.0);

            bool useTwoColumns = windowWidth >= TwoColumnBreakpoint;
            if (useTwoColumns)
            {
                RootGrid.Width = Math.Min(820.0, windowWidth - 96.0);
                LeftColumnDef.Width = new GridLength(320.0);
                RightColumnDef.Width = new GridLength(1.0, GridUnitType.Star);

                Grid.SetRow(BillDetailsCard, 0);
                Grid.SetColumn(BillDetailsCard, 0);

                Grid.SetRow(SessionsScrollViewer, 0);
                Grid.SetColumn(SessionsScrollViewer, 1);
                SessionsScrollViewer.Margin = new Thickness(16, 0, 0, 0);
                SessionsScrollViewer.MaxHeight = maxBodyHeight;
                SessionsScrollViewer.VerticalScrollMode = ScrollMode.Enabled;
                SessionsScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;

                OuterScrollViewer.MaxHeight = maxBodyHeight;
            }
            else
            {
                RootGrid.Width = Math.Clamp(windowWidth - 96.0, 280.0, 520.0);
                LeftColumnDef.Width = new GridLength(1.0, GridUnitType.Star);
                RightColumnDef.Width = new GridLength(0.0);

                Grid.SetRow(BillDetailsCard, 0);
                Grid.SetColumn(BillDetailsCard, 0);

                Grid.SetRow(SessionsScrollViewer, 1);
                Grid.SetColumn(SessionsScrollViewer, 0);
                SessionsScrollViewer.Margin = new Thickness(0, 12, 0, 0);
                SessionsScrollViewer.MaxHeight = double.PositiveInfinity;
                SessionsScrollViewer.VerticalScrollMode = ScrollMode.Disabled;
                SessionsScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;

                OuterScrollViewer.MaxHeight = maxBodyHeight;
            }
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
