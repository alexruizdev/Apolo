using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Models;
using PDF;
using Repository;
using System.Collections.ObjectModel;
using ViewModels;

namespace Apolo.ViewModels
{
    public partial class BillsViewModel : BaseViewModel
    {
        private readonly IBillingRepository _billingRepository;
        private readonly ISessionRepository _sessionRepository;
        private readonly IPayerRepository _payerRepository;
        private readonly IWriter _pdfWriter;
        private readonly IShareService _shareService;
        private string _lastExportFolder = string.Empty;

        public ObservableCollection<BillViewModel> Bills { get; } = [];
        public ObservableCollection<PayerOption> Payers { get; } = [];
        public int ItemCount => Bills.Count;

        public BillsViewModel(
            IBillingRepository billingRepository,
            ISessionRepository sessionRepository,
            IPayerRepository payerRepository,
            IWriter pdfWriter,
            IShareService shareService,
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService)
            : base(stringLocalizer, userProfileService)
        {
            _billingRepository = billingRepository;
            _sessionRepository = sessionRepository;
            _payerRepository = payerRepository;
            _pdfWriter = pdfWriter;
            _shareService = shareService;
            Bills.CollectionChanged += (_, _) => OnPropertyChanged(nameof(ItemCount));
        }

        [ObservableProperty]
        private bool _isFilterPanelOpen;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AreFiltersActive))]
        private string _filterBillName = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AreFiltersActive))]
        private string _filterPayerName = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AreFiltersActive))]
        private int _selectedDocumentTypeIndex; // 0: All, 1: Invoice, 2: Ticket

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AreFiltersActive))]
        private int _selectedPaymentStatusIndex; // 0: All, 1: Paid, 2: Unpaid

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AreFiltersActive))]
        private DateTimeOffset? _filterStartDate = DateTimeOffset.Now.AddMonths(-2);

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AreFiltersActive))]
        private DateTimeOffset? _filterEndDate;

        public bool AreFiltersActive =>
            !string.IsNullOrWhiteSpace(FilterBillName) ||
            !string.IsNullOrWhiteSpace(FilterPayerName) ||
            SelectedDocumentTypeIndex != 0 ||
            SelectedPaymentStatusIndex != 0 ||
            FilterStartDate != null ||
            FilterEndDate != null;

        [RelayCommand]
        public void ToggleFilterPanel() => IsFilterPanelOpen = !IsFilterPanelOpen;

        public async Task LoadAsync()
        {
            if (!SetEnterFunction(_loc.Get(ResourceKeys.Billing.LoadError)))
                return;

            try
            {
                await RefreshProfileAsync();

                DocumentType? typeFilter = SelectedDocumentTypeIndex switch
                {
                    1 => DocumentType.Invoice,
                    2 => DocumentType.Ticket,
                    _ => null
                };

                bool? isPaidFilter = SelectedPaymentStatusIndex switch
                {
                    1 => true,
                    2 => false,
                    _ => null
                };

                DateOnly? startDate = FilterStartDate.HasValue
                    ? DateOnly.FromDateTime(FilterStartDate.Value.DateTime)
                    : null;

                DateOnly? endDate = FilterEndDate.HasValue
                    ? DateOnly.FromDateTime(FilterEndDate.Value.DateTime)
                    : null;

                var bills = await _billingRepository.GetBillsAsync(
                    FilterBillName,
                    FilterPayerName,
                    typeFilter,
                    isPaidFilter,
                    startDate,
                    endDate);

                Bills.Clear();
                foreach (var bill in bills)
                {
                    Bills.Add(new BillViewModel(bill));
                }

                await RefreshPayerOptionsAsync();
            }
            catch (Exception)
            {
                SetExitFunction(_loc.Get(ResourceKeys.Billing.LoadError), InfoBarType.Error);
                return;
            }

            SetExitFunction();
        }

        [RelayCommand]
        public async Task ClearFiltersAsync()
        {
            FilterBillName = string.Empty;
            FilterPayerName = string.Empty;
            SelectedDocumentTypeIndex = 0;
            SelectedPaymentStatusIndex = 0;
            FilterStartDate = null;
            FilterEndDate = null;

            await LoadAsync();
        }

        public Task<IEnumerable<SessionLine>> GetUnbilledSessionsForPayerAsync(Guid payerId) =>
            _billingRepository.GetUnbilledSessionsAsync(payerId);

        public Task<IEnumerable<SessionLine>> GetSessionsFromBillAsync(Guid billId) =>
            _billingRepository.GetSessionsFromBillAsync(billId);

        public Task<int> GetNextSequenceNumberAsync(DocumentType type, int year) =>
            _billingRepository.GetNextSequenceNumberAsync(type, year);

        public async Task<BillViewModel?> GetBillByIdAsync(Guid billId)
        {
            var summary = await _billingRepository.GetBillSummaryAsync(billId);
            return summary is null ? null : new BillViewModel(summary);
        }

        public async Task<string> GetPayerNameAsync(Guid payerId)
        {
            try
            {
                var payer = await _payerRepository.GetPayerSummaryNoOutstandingAsync(payerId);
                return payer?.Name ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        public async Task AddBillAsync(BillingFormViewModel form)
        {
            if (!SetEnterFunction(_loc.Get(ResourceKeys.Billing.CreateBillError)))
                return;

            try
            {
                var selectedIds = form.GetSelectedSessionIds();
                var created = await _billingRepository.CreateBillAsync(
                    form.Bill.PayerId,
                    selectedIds,
                    form.Bill.Type,
                    form.Bill.CreatedUTC,
                    form.Bill.Tip,
                    form.Bill.SequenceNumber,
                    form.Bill.IrpfPercent,
                    form.Bill.IvaPercent);

                var markPaid = form.GetSessionsMarkedPaidIds();
                if (markPaid.Count > 0)
                {
                    await _sessionRepository.UpdateSessionsPayment(markPaid, true);
                }

                var markUnpaid = form.GetSessionsMarkedUnpaidIds();
                if (markUnpaid.Count > 0)
                {
                    await _sessionRepository.UpdateSessionsPayment(markUnpaid, false);
                }

                var summary = await _billingRepository.GetBillSummaryAsync(created.Id);
                var vm = new BillViewModel(summary ?? Helper.ConverToBillSumary(created));
                Bills.Insert(0, vm);

                await RefreshPayerOptionsAsync();

                SetExitFunction(
                    _loc.Get(ResourceKeys.Billing.CreateBillSuccess, vm.Name),
                    InfoBarType.Success);
            }
            catch (ArgumentException ex)
            {
                string detail = int.TryParse(ex.Message, out int nextSequence)
                    ? _loc.Get(ResourceKeys.Billing.SequenceTakenReason, nextSequence)
                    : ex.Message;

                SetExitFunction($"{_loc.Get(ResourceKeys.Billing.CreateBillError)}: {detail}", InfoBarType.Error);
            }
            catch (Exception)
            {
                SetExitFunction(_loc.Get(ResourceKeys.Billing.CreateBillError), InfoBarType.Error);
            }
        }

        public async Task UpdateBillAsync(BillingFormViewModel form)
        {
            if (!SetEnterFunction(_loc.Get(ResourceKeys.Billing.EditBillError)))
                return;

            try
            {
                var removedIds = form.GetRemovedSessionIds();
                var addedIds = form.GetAddedSessionIds();
                var markPaid = form.GetSessionsMarkedPaidIds();
                var markUnpaid = form.GetSessionsMarkedUnpaidIds();

                await _billingRepository.UpdateBillAsync(
                    form.Bill.Id,
                    form.Bill.Type,
                    form.Bill.SequenceNumber,
                    form.Bill.CreatedUTC,
                    form.Bill.Tip,
                    form.Bill.IrpfPercent,
                    form.Bill.IvaPercent,
                    removedIds,
                    addedIds,
                    markPaid,
                    markUnpaid);

                var updatedSummary = await _billingRepository.GetBillSummaryAsync(form.Bill.Id);
                if (updatedSummary is not null)
                {
                    var existing = Bills.FirstOrDefault(b => b.Id == form.Bill.Id);
                    existing?.ApplySummary(updatedSummary);
                }

                await RefreshPayerOptionsAsync();

                string displayName = updatedSummary?.Name ?? form.Bill.Name;
                SetExitFunction(
                    _loc.Get(ResourceKeys.Billing.EditBillSuccess, displayName),
                    InfoBarType.Success);
            }
            catch (ArgumentException ex)
            {
                string detail = int.TryParse(ex.Message, out int nextSequence)
                    ? _loc.Get(ResourceKeys.Billing.SequenceTakenReason, nextSequence)
                    : ex.Message;

                SetExitFunction($"{_loc.Get(ResourceKeys.Billing.EditBillError)}: {detail}", InfoBarType.Error);
            }
            catch (Exception)
            {
                SetExitFunction(_loc.Get(ResourceKeys.Billing.EditBillError), InfoBarType.Error);
            }
        }

        public async Task DeleteBillAsync(BillViewModel bill)
        {
            if (!SetEnterFunction(_loc.Get(ResourceKeys.Billing.DeleteBillError)))
                return;

            try
            {
                await _billingRepository.DeleteAsync(bill.Id);
                var existing = Bills.FirstOrDefault(b => b.Id == bill.Id);
                if (existing is not null)
                {
                    Bills.Remove(existing);
                }
                await RefreshPayerOptionsAsync();

                SetExitFunction(
                    _loc.Get(ResourceKeys.Billing.DeleteBillSuccess, bill.Name),
                    InfoBarType.Success);
            }
            catch (Exception)
            {
                SetExitFunction(_loc.Get(ResourceKeys.Billing.DeleteBillError), InfoBarType.Error);
            }
        }

        public async Task ExportBillAsync(BillViewModel bill)
        {
            if (!SetEnterFunction(_loc.Get(ResourceKeys.Billing.GenerateBillError)))
                return;

            try
            {
                var result = await GenerateBillPdfAsync(bill);
                if (result is null)
                    return;

                SetExitFunction(
                    _loc.Get(ResourceKeys.Billing.GenerateBillSuccess, result.Value.DocumentNumber, result.Value.FilePath),
                    InfoBarType.Success,
                    _loc.Get(ResourceKeys.Billing.OpenFolder),
                    OpenBillingFolderCommand);
            }
            catch (Exception)
            {
                SetExitFunction(_loc.Get(ResourceKeys.Billing.GenerateBillError), InfoBarType.Error);
            }
        }

        public async Task ShareBillAsync(BillViewModel bill)
        {
            if (!SetEnterFunction(_loc.Get(ResourceKeys.Billing.ShareFileError)))
                return;

            try
            {
                var result = await GenerateBillPdfAsync(bill);
                if (result is null)
                    return;

                string title = _loc.Get(ResourceKeys.Billing.ShareEmailSubject, result.Value.DocumentNumber);

                string message = ResolveMessageTemplate(
                    Profile.ShareMessageTemplate,
                    _loc.Get(ResourceKeys.Billing.ShareEmailBody, result.Value.Payer.Name, result.Value.DocumentNumber),
                    result.Value.Payer.Name,
                    result.Value.DocumentNumber);

                await _shareService.ShareFileAsync(title, message, result.Value.FilePath);

                SetExitFunction(
                    _loc.Get(ResourceKeys.Billing.ShareFileSuccess, result.Value.DocumentNumber),
                    InfoBarType.Success,
                    _loc.Get(ResourceKeys.Billing.OpenFolder),
                    OpenBillingFolderCommand);
            }
            catch (Exception)
            {
                SetExitFunction(_loc.Get(ResourceKeys.Billing.ShareFileError), InfoBarType.Error);
            }
        }

        private static string ResolveMessageTemplate(string template, string fallback, string payerName, string billNumber)
        {
            if (string.IsNullOrWhiteSpace(template))
                return fallback;

            return template
                .Replace("{payer}", payerName, StringComparison.OrdinalIgnoreCase)
                .Replace("{bill}", billNumber, StringComparison.OrdinalIgnoreCase);
        }

        private async Task<(string DocumentNumber, string FilePath, PayerSummary Payer)?> GenerateBillPdfAsync(BillViewModel bill)
        {
            await RefreshProfileAsync();

            string billingFolder = Profile.BillingFolder;
            if (string.IsNullOrWhiteSpace(billingFolder) || !Directory.Exists(billingFolder))
            {
                SetExitFunction(
                    $"{_loc.Get(ResourceKeys.Billing.GenerateBillError)}: {_loc.Get(ResourceKeys.Billing.BillingFolderReason, billingFolder ?? string.Empty)}",
                    InfoBarType.Error);
                return null;
            }

            var doc = await _billingRepository.GetBill(bill.Id);
            var payer = await _payerRepository.GetPayerSummaryNoOutstandingAsync(doc.PayerId);
            var sessions = (await _billingRepository.GetSessionsFromBillAsync(bill.Id)).ToList();

            var summary = Helper.ConverToBillSumary(doc);
            string filePath = Path.Combine(billingFolder, $"{doc.DocumentNumber}.pdf");
            var userProfile = Profile.Export();

            if (doc.Type == DocumentType.Invoice)
            {
                _pdfWriter.GenerateInvoice(doc.DocumentNumber, payer, sessions, userProfile, filePath, summary.Date, doc.IrpfPercent, doc.IvaPercent);

                if (Profile.GenerateTicketWithInvoice)
                {
                    string ticketPath = Path.Combine(billingFolder, $"{doc.DocumentNumber}-list.pdf");
                    _pdfWriter.GenerateTicket(doc.DocumentNumber, payer, sessions, userProfile, ticketPath, summary.Date);
                }
            }
            else
            {
                _pdfWriter.GenerateTicket(doc.DocumentNumber, payer, sessions, userProfile, filePath, summary.Date);
            }

            _lastExportFolder = billingFolder;
            return (doc.DocumentNumber, filePath, payer);
        }

        [RelayCommand]
        public void OpenBillingFolder()
        {
            string folder = !string.IsNullOrWhiteSpace(_lastExportFolder) && Directory.Exists(_lastExportFolder)
                ? _lastExportFolder
                : Profile.BillingFolder;

            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                return;

            try
            {
                System.Diagnostics.Process.Start("explorer.exe", folder);
            }
            catch
            {
                // Silently ignore shell launch errors
            }
        }

        private async Task RefreshPayerOptionsAsync()
        {
            var payers = await _payerRepository.GetPayerOptionsByUnbilledSessions();
            Payers.Clear();
            foreach (var payer in payers)
            {
                Payers.Add(payer);
            }
        }
    }
}
