using Models;

namespace Models
{
    public class LanguageOption
    {
        public string DisplayName { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
    }
    public class PriceRoundingOption
    {
        public string DisplayName { get; set; } = string.Empty;
        public decimal Value { get; set; }
    }
    public class CurrencyOption
    {
        public string DisplayName { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Symbol { get; set; } = string.Empty;
    }
    public sealed class UserProfile
    {
        public string Language { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string ZipCode { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;

        public string TaxId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string BankName { get; set; } = string.Empty;
        public string BankAccount { get; set; } = string.Empty;
        public decimal IvaPercent { get; set; } = 0;
        public decimal IrpfPercent { get; set; } = 0;
        public string BillingFolder { get; set; } = string.Empty;

        public bool ShowIvaDisclaimer { get; set; } = false;
        public bool GenerateTicketWithInvoice { get; set; } = false;
        public string SessionTerm { get; set; } = string.Empty;
        public string ClientTerm { get; set; } = string.Empty;

        // Invoice Columns
        public bool ShowInvoiceDateColumn { get; set; } = true;
        public bool ShowInvoiceConceptColumn { get; set; } = true;
        public bool ShowInvoiceClientColumn { get; set; } = true;
        public bool ShowInvoiceDurationColumn { get; set; } = true;
        public bool ShowInvoicePriceColumn { get; set; } = true;

        // Ticket Columns
        public bool ShowTicketDateColumn { get; set; } = true;
        public bool ShowTicketConceptColumn { get; set; } = true;
        public bool ShowTicketClientColumn { get; set; } = true;
        public bool ShowTicketDurationColumn { get; set; } = true;
        public bool ShowTicketPriceColumn { get; set; } = true;

        public decimal TravelAllowance { get; set; } = 0;
        public decimal WeekendFee { get; set; } = 0;
        public string BackupFolder { get; set; } = string.Empty;
        public bool ShowProposalCancellationPolicy { get; set; } = true;
        public string ProposalCancellationPolicyTitle { get; set; } = string.Empty;
        public List<PolicySectionItem> ProposalCancellationPolicyItems { get; set; } = [];

        public bool DeveloperMode { get; set; } = false;
        public decimal PriceRounding { get; set; } = 0.5m;
        public string Currency { get; set; } = CurrencyHelper.DefaultCurrencyCode;
        public int UnpaidNotificationMonths { get; set; } = 0;

        // Communications Configuration
        public string ShareMessageTemplate { get; set; } = string.Empty;

    }

    public interface IUserProfileService
    {
        Task<UserProfile> LoadProfileAsync();
        Task SaveAsync(UserProfile profile);
    }

    public interface ILanguageService
    {
        void ApplyLanguage(string languageCode);
    }

    public interface IStringLocalizer
    {
        string Get(string key);
        string Get(string key, params object[] args);
    }

    public interface IShareService
    {
        /// <summary>
        /// Opens the native Windows Share Sheet with the PDF file directly attached.
        /// </summary>
        Task ShareFileAsync(string title, string message, string attachmentFilePath);
    }

}