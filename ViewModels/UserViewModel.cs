using CommunityToolkit.Mvvm.ComponentModel;
using Models;
using System.Collections.ObjectModel;

namespace ViewModels
{
    public partial class UserSetting : ObservableObject
    {
        [ObservableProperty] string language = string.Empty;
        [ObservableProperty] string fullName = string.Empty;
        [ObservableProperty] string address = string.Empty;
        [ObservableProperty] string zipCode = string.Empty;
        [ObservableProperty] string city = string.Empty;
        [ObservableProperty] string phone = string.Empty;
        [ObservableProperty] string taxId = string.Empty;
        [ObservableProperty] string email = string.Empty;
        [ObservableProperty] string bankName = string.Empty;
        [ObservableProperty] string bankAccount = string.Empty;
        [ObservableProperty] decimal ivaPercent = 0;
        [ObservableProperty] decimal irpfPercent = 0;

        [ObservableProperty] decimal travelAllowance = 0;
        [ObservableProperty] decimal weekendFee = 0;
        [ObservableProperty] string billingFolder = string.Empty;
        [ObservableProperty] string backupFolder = string.Empty;
        [ObservableProperty] bool generateTicketWithInvoice = false;
        [ObservableProperty] bool showIvaDisclaimer = false;
        [ObservableProperty] bool showProposalCancellationPolicy = true;
        [ObservableProperty] string proposalCancellationPolicyTitle = string.Empty;
        public ObservableCollection<SectionItem> ProposalCancellationPolicyItems = [];

        [ObservableProperty] bool developerMode = false;
        [ObservableProperty] decimal priceRounding = 0.5m;
        [ObservableProperty] string currency = CurrencyHelper.DefaultCurrencyCode;
        [ObservableProperty] int unpaidNotificationMonths = 0;
        [ObservableProperty] string shareMessageTemplate = string.Empty;
        [ObservableProperty] string sessionTerm = string.Empty;
        [ObservableProperty] string clientTerm = string.Empty;

        // Invoice Columns
        [ObservableProperty] bool showInvoiceDateColumn = true;
        [ObservableProperty] bool showInvoiceConceptColumn = true;
        [ObservableProperty] bool showInvoiceClientColumn = true;
        [ObservableProperty] bool showInvoiceDurationColumn = true;
        [ObservableProperty] bool showInvoicePriceColumn = true;

        // Ticket Columns
        [ObservableProperty] bool showTicketDateColumn = true;
        [ObservableProperty] bool showTicketConceptColumn = true;
        [ObservableProperty] bool showTicketClientColumn = true;
        [ObservableProperty] bool showTicketDurationColumn = true;
        [ObservableProperty] bool showTicketPriceColumn = true;

        public UserSetting(UserProfile p)
        {
            // Main information
            FullName = p.FullName;
            Address = p.Address;
            ZipCode = p.ZipCode;
            City = p.City;
            Phone = p.Phone;

            // Billing & Tax Details
            TaxId = p.TaxId;
            Email = p.Email;
            BankName = p.BankName;
            BankAccount = p.BankAccount;
            IvaPercent = p.IvaPercent;
            IrpfPercent = p.IrpfPercent;
            BillingFolder = p.BillingFolder;

            // Billing Document Configuration
            ShowIvaDisclaimer = p.ShowIvaDisclaimer;
            GenerateTicketWithInvoice = p.GenerateTicketWithInvoice;
            SessionTerm = p.SessionTerm;
            ClientTerm = p.ClientTerm;
            ShowInvoiceDateColumn = p.ShowInvoiceDateColumn;
            ShowInvoiceConceptColumn = p.ShowInvoiceConceptColumn;
            ShowInvoiceClientColumn = p.ShowInvoiceClientColumn;
            ShowInvoiceDurationColumn = p.ShowInvoiceDurationColumn;
            ShowInvoicePriceColumn = p.ShowInvoicePriceColumn;
            ShowTicketDateColumn = p.ShowTicketDateColumn;
            ShowTicketConceptColumn = p.ShowTicketConceptColumn;
            ShowTicketClientColumn = p.ShowTicketClientColumn;
            ShowTicketDurationColumn = p.ShowTicketDurationColumn;
            ShowTicketPriceColumn = p.ShowTicketPriceColumn;

            // Proposal Configuration
            ShowProposalCancellationPolicy = p.ShowProposalCancellationPolicy;
            ProposalCancellationPolicyTitle = p.ProposalCancellationPolicyTitle;
            ProposalCancellationPolicyItems.Clear();
            foreach (var i in p.ProposalCancellationPolicyItems)
                ProposalCancellationPolicyItems.Add(new SectionItem(i));

            // fees
            TravelAllowance = p.TravelAllowance;
            WeekendFee = p.WeekendFee;

            // App Configuration
            BackupFolder = p.BackupFolder;
            Language = p.Language;
            DeveloperMode = p.DeveloperMode;
            PriceRounding = p.PriceRounding;
            Currency = CurrencyHelper.NormalizeCode(p.Currency);
            UnpaidNotificationMonths = p.UnpaidNotificationMonths;

            // Communications Configuration
            ShareMessageTemplate = p.ShareMessageTemplate ?? string.Empty;
        }

        public UserSetting() { }

        public UserProfile Export()
        {
            return new UserProfile()
            {
                // Main information
                FullName = FullName,
                Address = Address,
                ZipCode = ZipCode,
                City = City,
                Phone = Phone,

                // Billing & Tax Details
                TaxId = TaxId,
                Email = Email,
                BankAccount = BankAccount,
                BankName = BankName,
                IvaPercent = IvaPercent,
                IrpfPercent = IrpfPercent,
                BillingFolder = BillingFolder,

                // Billing Document Configuration
                ShowIvaDisclaimer = ShowIvaDisclaimer,
                GenerateTicketWithInvoice = GenerateTicketWithInvoice,
                SessionTerm = SessionTerm,
                ClientTerm = ClientTerm,
                ShowInvoiceDateColumn = ShowInvoiceDateColumn,
                ShowInvoiceConceptColumn = ShowInvoiceConceptColumn,
                ShowInvoiceClientColumn = ShowInvoiceClientColumn,
                ShowInvoiceDurationColumn = ShowInvoiceDurationColumn,
                ShowInvoicePriceColumn = ShowInvoicePriceColumn,
                ShowTicketDateColumn = ShowTicketDateColumn,
                ShowTicketConceptColumn = ShowTicketConceptColumn,
                ShowTicketClientColumn = ShowTicketClientColumn,
                ShowTicketDurationColumn = ShowTicketDurationColumn,
                ShowTicketPriceColumn = ShowTicketPriceColumn,

                // Proposal Configuration
                ShowProposalCancellationPolicy = ShowProposalCancellationPolicy,
                ProposalCancellationPolicyTitle = ProposalCancellationPolicyTitle,
                ProposalCancellationPolicyItems = GetSections(),

                // fees
                TravelAllowance = TravelAllowance,
                WeekendFee = WeekendFee,

                // App Configuration
                BackupFolder = BackupFolder,
                Language = Language,
                DeveloperMode = DeveloperMode,
                PriceRounding = PriceRounding,
                Currency = CurrencyHelper.NormalizeCode(Currency),
                UnpaidNotificationMonths = UnpaidNotificationMonths,

                // Communications Configuration
                ShareMessageTemplate = ShareMessageTemplate ?? string.Empty,
            };
        }

        public List<PolicySectionItem> GetSections()
        {
            return [.. ProposalCancellationPolicyItems.Select(i => new PolicySectionItem()
            {
                Content = i.Content,
                Subtitle = i.Subtitle,
                Note = i.Note
            })];
        }
    }
}
