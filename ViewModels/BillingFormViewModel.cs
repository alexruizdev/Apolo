using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Models;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace ViewModels
{
    public partial class BillingFormViewModel : BaseViewModel
    {
        private readonly Func<Guid, Task<IEnumerable<SessionLine>>> _getUnbilledSessionsAsync;
        private readonly Func<Guid, Task<IEnumerable<SessionLine>>> _getBillSessionsAsync;
        private readonly Func<DocumentType, int, Task<int>> _getNextSequenceNumberAsync;
        private readonly HashSet<Guid> _initialBillSessionIds = [];
        private readonly Dictionary<Guid, bool> _initialPaidStates = [];
        private int _lastSequenceYear;

        public BillViewModel Bill { get; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsCreateMode))]
        private bool _isEditMode;

        public bool IsCreateMode => !IsEditMode;

        [ObservableProperty]
        private bool _isPrimaryButtonEnabled;

        [ObservableProperty]
        private string _dialogTitle = string.Empty;

        public ObservableCollection<PayerOption> Payers { get; } = [];

        [ObservableProperty]
        private PayerOption? _selectedPayer;

        public ObservableCollection<InvoiceLine> BillSessions { get; } = [];
        public ObservableCollection<InvoiceLine> AvailableSessions { get; } = [];

        public bool HasBillSessions => BillSessions.Count > 0;
        public bool HasNoBillSessions => BillSessions.Count == 0;
        public bool HasAvailableSessions => AvailableSessions.Count > 0;
        public bool HasNoAvailableSessions => AvailableSessions.Count == 0;

        public BillingFormViewModel(
            BillViewModel bill,
            IEnumerable<PayerOption> payers,
            Func<Guid, Task<IEnumerable<SessionLine>>> getUnbilledSessionsAsync,
            Func<Guid, Task<IEnumerable<SessionLine>>> getBillSessionsAsync,
            Func<DocumentType, int, Task<int>> getNextSequenceNumberAsync,
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            bool isEditMode = false)
            : base(stringLocalizer, userProfileService)
        {
            Bill = bill;
            _isEditMode = isEditMode;
            _getUnbilledSessionsAsync = getUnbilledSessionsAsync;
            _getBillSessionsAsync = getBillSessionsAsync;
            _getNextSequenceNumberAsync = getNextSequenceNumberAsync;
            _lastSequenceYear = Bill.Date.Year;

            foreach (var payer in payers)
            {
                Payers.Add(payer);
            }

            BillSessions.CollectionChanged += OnBillSessionsCollectionChanged;
            AvailableSessions.CollectionChanged += OnAvailableSessionsCollectionChanged;
            Bill.PropertyChanged += OnBillPropertyChanged;

            if (isEditMode)
            {
                _ = InitializeEditModeAsync();
            }
            else
            {
                _ = LoadNextSequenceNumberAsync();
            }
        }

        private async Task LoadNextSequenceNumberAsync()
        {
            IsBusy = true;
            try
            {
                int nextSequence = await _getNextSequenceNumberAsync(Bill.Type, Bill.Date.Year);
                Bill.SequenceNumber = nextSequence;
                _lastSequenceYear = Bill.Date.Year;
            }
            catch (Exception)
            {
                if (Bill.SequenceNumber <= 0)
                {
                    Bill.SequenceNumber = 1;
                }
            }
            finally
            {
                IsBusy = false;
                ValidateForm();
            }
        }

        private async Task InitializeEditModeAsync()
        {
            IsBusy = true;
            try
            {
                var billLines = await _getBillSessionsAsync(Bill.Id);
                var unbilledLines = Bill.PayerId != Guid.Empty
                    ? await _getUnbilledSessionsAsync(Bill.PayerId)
                    : [];

                ClearBillSessions();
                AvailableSessions.Clear();
                _initialBillSessionIds.Clear();
                _initialPaidStates.Clear();

                foreach (var line in billLines)
                {
                    var invoiceLine = new InvoiceLine(line);
                    _initialBillSessionIds.Add(invoiceLine.Id);
                    _initialPaidStates[invoiceLine.Id] = invoiceLine.IsPaid;
                    BillSessions.Add(invoiceLine);
                }

                foreach (var line in unbilledLines)
                {
                    if (!_initialBillSessionIds.Contains(line.Id))
                    {
                        AvailableSessions.Add(new InvoiceLine(line));
                    }
                }

                UpdateBillTotalsFromSessions();
            }
            catch (Exception)
            {
                InfoMessage = _loc.Get(ResourceKeys.Billing.LoadBillSessionsError);
                InfoBarType = InfoBarType.Error;
                OpenInfoBar = true;
            }
            finally
            {
                IsBusy = false;
                ValidateForm();
            }
        }

        partial void OnSelectedPayerChanged(PayerOption? value)
        {
            if (IsEditMode)
                return;

            ClearBillSessions();
            AvailableSessions.Clear();

            if (value is null || value.Id == Guid.Empty)
            {
                Bill.SetPayer(Guid.Empty, string.Empty);
                UpdateBillTotalsFromSessions();
                ValidateForm();
                return;
            }

            Bill.SetPayer(value.Id, value.FullName);
            _ = LoadUnbilledSessionsForPayerAsync(value.Id);
        }

        private async Task LoadUnbilledSessionsForPayerAsync(Guid payerId)
        {
            IsBusy = true;
            try
            {
                var unbilled = await _getUnbilledSessionsAsync(payerId);
                AvailableSessions.Clear();
                foreach (var line in unbilled)
                {
                    AvailableSessions.Add(new InvoiceLine(line));
                }
            }
            catch (Exception)
            {
                InfoMessage = _loc.Get(ResourceKeys.Billing.LoadSessionsError);
                InfoBarType = InfoBarType.Error;
                OpenInfoBar = true;
            }
            finally
            {
                IsBusy = false;
                UpdateBillTotalsFromSessions();
                ValidateForm();
            }
        }

        [RelayCommand]
        public void AddSession(InvoiceLine? line)
        {
            if (line is null || !AvailableSessions.Remove(line))
                return;

            InsertSortedByDate(BillSessions, line);
            UpdateBillTotalsFromSessions();
            ValidateForm();
        }

        [RelayCommand]
        public void RemoveSession(InvoiceLine? line)
        {
            if (line is null || !BillSessions.Remove(line))
                return;

            InsertSortedByDate(AvailableSessions, line);
            UpdateBillTotalsFromSessions();
            ValidateForm();
        }

        [RelayCommand]
        public void AddAllSessions()
        {
            if (AvailableSessions.Count == 0)
                return;

            var toMove = AvailableSessions.ToList();
            AvailableSessions.Clear();
            foreach (var line in toMove)
            {
                InsertSortedByDate(BillSessions, line);
            }

            UpdateBillTotalsFromSessions();
            ValidateForm();
        }

        [RelayCommand]
        public void RemoveAllSessions()
        {
            if (BillSessions.Count == 0)
                return;

            var toMove = BillSessions.ToList();
            ClearBillSessions();
            foreach (var line in toMove)
            {
                InsertSortedByDate(AvailableSessions, line);
            }

            UpdateBillTotalsFromSessions();
            ValidateForm();
        }

        [RelayCommand]
        public void ToggleSessionPayment(InvoiceLine? line)
        {
            if (line is null)
                return;

            line.IsPaid = !line.IsPaid;
        }

        [RelayCommand]
        public void MarkAllPaid()
        {
            foreach (var line in BillSessions)
            {
                line.IsPaid = true;
            }
        }

        [RelayCommand]
        public void MarkAllUnpaid()
        {
            foreach (var line in BillSessions)
            {
                line.IsPaid = false;
            }
        }

        public List<Guid> GetSelectedSessionIds() => [.. BillSessions.Select(l => l.Id)];

        public List<Guid> GetAddedSessionIds() =>
            [.. BillSessions.Where(l => !_initialBillSessionIds.Contains(l.Id)).Select(l => l.Id)];

        public List<Guid> GetRemovedSessionIds() =>
            [.. _initialBillSessionIds.Where(id => BillSessions.All(l => l.Id != id))];

        public List<Guid> GetSessionsMarkedPaidIds() =>
            [.. BillSessions
                .Where(l => l.IsPaid && (!_initialPaidStates.TryGetValue(l.Id, out bool wasPaid) || !wasPaid))
                .Select(l => l.Id)];

        public List<Guid> GetSessionsMarkedUnpaidIds() =>
            [.. BillSessions
                .Where(l => !l.IsPaid && _initialPaidStates.TryGetValue(l.Id, out bool wasPaid) && wasPaid)
                .Select(l => l.Id)];

        public bool ValidateForm()
        {
            var errors = Bill.Validate(_loc);

            bool hasPayer = IsEditMode || (SelectedPayer is not null && SelectedPayer.Id != Guid.Empty);
            bool hasSessions = BillSessions.Count > 0;

            if (errors.Count > 0)
            {
                InfoMessage = FormatValidationErrors(errors);
                InfoBarType = InfoBarType.Error;
                OpenInfoBar = true;
            }
            else if (hasPayer && !hasSessions && IsEditMode)
            {
                InfoMessage = _loc.Get(ResourceKeys.Billing.NoSessionsValidation);
                InfoBarType = InfoBarType.Warning;
                OpenInfoBar = true;
            }
            else
            {
                OpenInfoBar = false;
            }

            UpdateDialogTitle();
            IsPrimaryButtonEnabled = errors.Count == 0 && hasPayer && hasSessions;
            return IsPrimaryButtonEnabled;
        }

        private void UpdateDialogTitle()
        {
            string titlePrefix = IsEditMode
                ? _loc.Get(ResourceKeys.Billing.EditBillTitle, Bill.Name)
                : _loc.Get(ResourceKeys.Billing.CreateBillTitle);

            DialogTitle = $"{titlePrefix} — {CurrencyHelper.Format(Bill.InvoiceTotal, Currency)}";
        }

        private void UpdateBillTotalsFromSessions()
        {
            Bill.SessionsTotal = BillSessions.Sum(l => l.Price);
            Bill.SessionCount = BillSessions.Count;
            Bill.IsPaid = BillSessions.Count > 0 && BillSessions.All(l => l.IsPaid);
        }

        private void ClearBillSessions()
        {
            foreach (var line in BillSessions)
            {
                line.PropertyChanged -= OnSessionPropertyChanged;
            }
            BillSessions.Clear();
        }

        private void OnBillSessionsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems is not null)
            {
                foreach (InvoiceLine line in e.NewItems)
                {
                    line.PropertyChanged += OnSessionPropertyChanged;
                }
            }
            if (e.OldItems is not null)
            {
                foreach (InvoiceLine line in e.OldItems)
                {
                    line.PropertyChanged -= OnSessionPropertyChanged;
                }
            }

            OnPropertyChanged(nameof(HasBillSessions));
            OnPropertyChanged(nameof(HasNoBillSessions));
        }

        private void OnAvailableSessionsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(HasAvailableSessions));
            OnPropertyChanged(nameof(HasNoAvailableSessions));
        }

        private void OnSessionPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(InvoiceLine.IsPaid))
            {
                Bill.IsPaid = BillSessions.Count > 0 && BillSessions.All(l => l.IsPaid);
            }
        }

        private void OnBillPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (!IsEditMode &&
                (e.PropertyName == nameof(BillViewModel.Type) ||
                 (e.PropertyName == nameof(BillViewModel.Date) && Bill.Date.Year != _lastSequenceYear)))
            {
                _ = LoadNextSequenceNumberAsync();
                return;
            }

            if (e.PropertyName is nameof(BillViewModel.Tip)
                or nameof(BillViewModel.IrpfPercent)
                or nameof(BillViewModel.IvaPercent)
                or nameof(BillViewModel.SequenceNumber)
                or nameof(BillViewModel.Type)
                or nameof(BillViewModel.Date)
                or nameof(BillViewModel.Name)
                or nameof(BillViewModel.TotalPrice)
                or nameof(BillViewModel.InvoiceTotal))
            {
                ValidateForm();
            }
        }

        private static void InsertSortedByDate(ObservableCollection<InvoiceLine> target, InvoiceLine item)
        {
            int index = 0;
            while (index < target.Count && target[index].Date <= item.Date)
            {
                index++;
            }
            target.Insert(index, item);
        }
    }
}
