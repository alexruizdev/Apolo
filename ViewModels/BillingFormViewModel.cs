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
        private readonly Func<Guid, Task<IEnumerable<LessonLine>>> _getUnbilledLessonsAsync;
        private readonly Func<Guid, Task<IEnumerable<LessonLine>>> _getBillLessonsAsync;
        private readonly Func<DocumentType, int, Task<int>> _getNextSequenceNumberAsync;
        private readonly HashSet<Guid> _initialBillLessonIds = [];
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

        public ObservableCollection<InvoiceLine> BillLessons { get; } = [];
        public ObservableCollection<InvoiceLine> AvailableLessons { get; } = [];

        public bool HasBillLessons => BillLessons.Count > 0;
        public bool HasNoBillLessons => BillLessons.Count == 0;
        public bool HasAvailableLessons => AvailableLessons.Count > 0;
        public bool HasNoAvailableLessons => AvailableLessons.Count == 0;

        public BillingFormViewModel(
            BillViewModel bill,
            IEnumerable<PayerOption> payers,
            Func<Guid, Task<IEnumerable<LessonLine>>> getUnbilledLessonsAsync,
            Func<Guid, Task<IEnumerable<LessonLine>>> getBillLessonsAsync,
            Func<DocumentType, int, Task<int>> getNextSequenceNumberAsync,
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            bool isEditMode = false)
            : base(stringLocalizer, userProfileService)
        {
            Bill = bill;
            _isEditMode = isEditMode;
            _getUnbilledLessonsAsync = getUnbilledLessonsAsync;
            _getBillLessonsAsync = getBillLessonsAsync;
            _getNextSequenceNumberAsync = getNextSequenceNumberAsync;
            _lastSequenceYear = Bill.Date.Year;

            foreach (var payer in payers)
            {
                Payers.Add(payer);
            }

            BillLessons.CollectionChanged += OnBillLessonsCollectionChanged;
            AvailableLessons.CollectionChanged += OnAvailableLessonsCollectionChanged;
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
                var billLines = await _getBillLessonsAsync(Bill.Id);
                var unbilledLines = Bill.PayerId != Guid.Empty
                    ? await _getUnbilledLessonsAsync(Bill.PayerId)
                    : [];

                ClearBillLessons();
                AvailableLessons.Clear();
                _initialBillLessonIds.Clear();
                _initialPaidStates.Clear();

                foreach (var line in billLines)
                {
                    var invoiceLine = new InvoiceLine(line);
                    _initialBillLessonIds.Add(invoiceLine.Id);
                    _initialPaidStates[invoiceLine.Id] = invoiceLine.IsPaid;
                    BillLessons.Add(invoiceLine);
                }

                foreach (var line in unbilledLines)
                {
                    if (!_initialBillLessonIds.Contains(line.Id))
                    {
                        AvailableLessons.Add(new InvoiceLine(line));
                    }
                }

                UpdateBillTotalsFromLessons();
            }
            catch (Exception)
            {
                InfoMessage = _loc.Get(ResourceKeys.Billing.LoadBillLessonsError);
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

            ClearBillLessons();
            AvailableLessons.Clear();

            if (value is null || value.Id == Guid.Empty)
            {
                Bill.SetPayer(Guid.Empty, string.Empty);
                UpdateBillTotalsFromLessons();
                ValidateForm();
                return;
            }

            Bill.SetPayer(value.Id, value.FullName);
            _ = LoadUnbilledLessonsForPayerAsync(value.Id);
        }

        private async Task LoadUnbilledLessonsForPayerAsync(Guid payerId)
        {
            IsBusy = true;
            try
            {
                var unbilled = await _getUnbilledLessonsAsync(payerId);
                AvailableLessons.Clear();
                foreach (var line in unbilled)
                {
                    AvailableLessons.Add(new InvoiceLine(line));
                }
            }
            catch (Exception)
            {
                InfoMessage = _loc.Get(ResourceKeys.Billing.LoadLessonsError);
                InfoBarType = InfoBarType.Error;
                OpenInfoBar = true;
            }
            finally
            {
                IsBusy = false;
                UpdateBillTotalsFromLessons();
                ValidateForm();
            }
        }

        [RelayCommand]
        public void AddLesson(InvoiceLine? line)
        {
            if (line is null || !AvailableLessons.Remove(line))
                return;

            InsertSortedByDate(BillLessons, line);
            UpdateBillTotalsFromLessons();
            ValidateForm();
        }

        [RelayCommand]
        public void RemoveLesson(InvoiceLine? line)
        {
            if (line is null || !BillLessons.Remove(line))
                return;

            InsertSortedByDate(AvailableLessons, line);
            UpdateBillTotalsFromLessons();
            ValidateForm();
        }

        [RelayCommand]
        public void AddAllLessons()
        {
            if (AvailableLessons.Count == 0)
                return;

            var toMove = AvailableLessons.ToList();
            AvailableLessons.Clear();
            foreach (var line in toMove)
            {
                InsertSortedByDate(BillLessons, line);
            }

            UpdateBillTotalsFromLessons();
            ValidateForm();
        }

        [RelayCommand]
        public void RemoveAllLessons()
        {
            if (BillLessons.Count == 0)
                return;

            var toMove = BillLessons.ToList();
            ClearBillLessons();
            foreach (var line in toMove)
            {
                InsertSortedByDate(AvailableLessons, line);
            }

            UpdateBillTotalsFromLessons();
            ValidateForm();
        }

        [RelayCommand]
        public void ToggleLessonPayment(InvoiceLine? line)
        {
            if (line is null)
                return;

            line.IsPaid = !line.IsPaid;
        }

        [RelayCommand]
        public void MarkAllPaid()
        {
            foreach (var line in BillLessons)
            {
                line.IsPaid = true;
            }
        }

        [RelayCommand]
        public void MarkAllUnpaid()
        {
            foreach (var line in BillLessons)
            {
                line.IsPaid = false;
            }
        }

        public List<Guid> GetSelectedLessonIds() => [.. BillLessons.Select(l => l.Id)];

        public List<Guid> GetAddedLessonIds() =>
            [.. BillLessons.Where(l => !_initialBillLessonIds.Contains(l.Id)).Select(l => l.Id)];

        public List<Guid> GetRemovedLessonIds() =>
            [.. _initialBillLessonIds.Where(id => BillLessons.All(l => l.Id != id))];

        public List<Guid> GetLessonsMarkedPaidIds() =>
            [.. BillLessons
                .Where(l => l.IsPaid && (!_initialPaidStates.TryGetValue(l.Id, out bool wasPaid) || !wasPaid))
                .Select(l => l.Id)];

        public List<Guid> GetLessonsMarkedUnpaidIds() =>
            [.. BillLessons
                .Where(l => !l.IsPaid && _initialPaidStates.TryGetValue(l.Id, out bool wasPaid) && wasPaid)
                .Select(l => l.Id)];

        public bool ValidateForm()
        {
            var errors = Bill.Validate(_loc);

            bool hasPayer = IsEditMode || (SelectedPayer is not null && SelectedPayer.Id != Guid.Empty);
            bool hasLessons = BillLessons.Count > 0;

            if (errors.Count > 0)
            {
                InfoMessage = string.Join(" ", errors);
                InfoBarType = InfoBarType.Error;
                OpenInfoBar = true;
            }
            else if (hasPayer && !hasLessons && IsEditMode)
            {
                InfoMessage = _loc.Get(ResourceKeys.Billing.NoLessonsValidation);
                InfoBarType = InfoBarType.Warning;
                OpenInfoBar = true;
            }
            else
            {
                OpenInfoBar = false;
            }

            UpdateDialogTitle();
            IsPrimaryButtonEnabled = errors.Count == 0 && hasPayer && hasLessons;
            return IsPrimaryButtonEnabled;
        }

        private void UpdateDialogTitle()
        {
            string titlePrefix = IsEditMode
                ? _loc.Get(ResourceKeys.Billing.EditBillTitle, Bill.Name)
                : _loc.Get(ResourceKeys.Billing.CreateBillTitle);

            DialogTitle = $"{titlePrefix} — {CurrencyHelper.Format(Bill.InvoiceTotal, Currency)}";
        }

        private void UpdateBillTotalsFromLessons()
        {
            Bill.LessonsTotal = BillLessons.Sum(l => l.Price);
            Bill.LessonCount = BillLessons.Count;
            Bill.IsPaid = BillLessons.Count > 0 && BillLessons.All(l => l.IsPaid);
        }

        private void ClearBillLessons()
        {
            foreach (var line in BillLessons)
            {
                line.PropertyChanged -= OnLessonPropertyChanged;
            }
            BillLessons.Clear();
        }

        private void OnBillLessonsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems is not null)
            {
                foreach (InvoiceLine line in e.NewItems)
                {
                    line.PropertyChanged += OnLessonPropertyChanged;
                }
            }
            if (e.OldItems is not null)
            {
                foreach (InvoiceLine line in e.OldItems)
                {
                    line.PropertyChanged -= OnLessonPropertyChanged;
                }
            }

            OnPropertyChanged(nameof(HasBillLessons));
            OnPropertyChanged(nameof(HasNoBillLessons));
        }

        private void OnAvailableLessonsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(HasAvailableLessons));
            OnPropertyChanged(nameof(HasNoAvailableLessons));
        }

        private void OnLessonPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(InvoiceLine.IsPaid))
            {
                Bill.IsPaid = BillLessons.Count > 0 && BillLessons.All(l => l.IsPaid);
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
