using CommunityToolkit.Mvvm.ComponentModel;
using Models;

namespace ViewModels
{
    public partial class InvoiceLine(SessionLine session) : ObservableObject
    {
        public Guid Id { get; } = session.Id;
        public Guid StudentId { get; } = session.StudentId;
        public DateOnly Date { get; } = session.Date;
        public string Name { get; } = session.Name;
        public string StudentName { get; } = session.StudentName;
        public decimal Price { get; } = session.FinalPrice;
        public int? DurationMinutes { get; } = session.DurationMinutes;
        public bool IsLateCancellation { get; } = session.IsLateCancellation;

        [ObservableProperty]
        private bool _isPaid = session.IsPaid;

        [ObservableProperty]
        private bool _isSelected;

        public SessionLine ToSessionLine() => new(
            Id, StudentId, Date, Name, StudentName, Price, IsPaid, DurationMinutes, IsLateCancellation);
    }

    public partial class BillViewModel : ObservableObject, ISummary
    {
        private TimeOnly _createdTime;

        public Guid Id { get; private set; }
        public Guid PayerId { get; private set; }

        [ObservableProperty]
        private string _payerName = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsInvoice))]
        [NotifyPropertyChangedFor(nameof(IsTicket))]
        [NotifyPropertyChangedFor(nameof(DocumentTypeIndex))]
        private DocumentType _type;

        [ObservableProperty]
        private int _sequenceNumber;

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CreatedUTC))]
        private DateOnly _date;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(TotalPrice))]
        [NotifyPropertyChangedFor(nameof(HasTip))]
        private decimal _tip;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IrpfAmount))]
        [NotifyPropertyChangedFor(nameof(NegativeIrpfAmount))]
        [NotifyPropertyChangedFor(nameof(InvoiceTotal))]
        [NotifyPropertyChangedFor(nameof(HasIrpf))]
        [NotifyPropertyChangedFor(nameof(IrpfPercentText))]
        private decimal _irpfPercent;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IvaAmount))]
        [NotifyPropertyChangedFor(nameof(InvoiceTotal))]
        [NotifyPropertyChangedFor(nameof(HasIva))]
        [NotifyPropertyChangedFor(nameof(IvaPercentText))]
        private decimal _ivaPercent;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(TotalPrice))]
        [NotifyPropertyChangedFor(nameof(IvaAmount))]
        [NotifyPropertyChangedFor(nameof(IrpfAmount))]
        [NotifyPropertyChangedFor(nameof(NegativeIrpfAmount))]
        [NotifyPropertyChangedFor(nameof(InvoiceTotal))]
        private decimal _sessionsTotal;

        [ObservableProperty]
        private int _sessionCount;

        [ObservableProperty]
        private bool _isPaid;

        public DateTime CreatedUTC => Date.ToDateTime(_createdTime);
        public decimal TotalPrice => SessionsTotal + Tip;
        public decimal IvaAmount => IvaPercent > 0
            ? Math.Round(SessionsTotal * IvaPercent / 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;
        public decimal IrpfAmount => IrpfPercent > 0
            ? Math.Round(SessionsTotal * IrpfPercent / 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;
        public decimal NegativeIrpfAmount => -IrpfAmount;
        public decimal InvoiceTotal => SessionsTotal + IvaAmount - IrpfAmount;
        public bool HasTip => Tip > 0;
        public bool HasIva => IvaPercent > 0;
        public bool HasIrpf => IrpfPercent > 0;
        public string IvaPercentText => $"{IvaPercent:0.##}%";
        public string IrpfPercentText => $"{IrpfPercent:0.##}%";
        public bool IsInvoice => Type == DocumentType.Invoice;
        public bool IsTicket => Type == DocumentType.Ticket;

        public int DocumentTypeIndex
        {
            get => (int)Type;
            set => Type = (DocumentType)value;
        }

        public BillViewModel(BillSummary b)
        {
            ApplySummary(b);
        }

        public static string FormatDocumentNumber(DocumentType type, DateOnly date, int sequenceNumber) =>
            type == DocumentType.Invoice
                ? $"{date:MM-yyyy}-{sequenceNumber}"
                : $"TCK-{date:MM-yyyy}-{sequenceNumber}";

        partial void OnTypeChanged(DocumentType value) => RefreshDocumentNumber();
        partial void OnSequenceNumberChanged(int value) => RefreshDocumentNumber();
        partial void OnDateChanged(DateOnly value) => RefreshDocumentNumber();

        private void RefreshDocumentNumber()
        {
            if (SequenceNumber > 0)
            {
                Name = FormatDocumentNumber(Type, Date, SequenceNumber);
            }
        }

        public void SetPayer(Guid payerId, string payerName)
        {
            PayerId = payerId;
            PayerName = payerName;
        }

        public void ApplySummary(BillSummary b)
        {
            Id = b.Id ?? Guid.NewGuid();
            PayerId = b.PayerId;
            PayerName = b.PayerName;
            _createdTime = TimeOnly.FromDateTime(b.CreatedUTC);
            Date = DateOnly.FromDateTime(b.CreatedUTC);
            SequenceNumber = b.SequenceNumber;
            Type = b.Type;
            Name = b.Name;
            Tip = b.Tip;
            IrpfPercent = b.IrpfPercent;
            IvaPercent = b.IvaPercent;
            SessionsTotal = b.SessionsTotal;
            SessionCount = b.SessionCount;
            IsPaid = b.IsPaid;
        }

        public void UpdateFrom(BillViewModel other)
        {
            PayerId = other.PayerId;
            PayerName = other.PayerName;
            _createdTime = other._createdTime;
            Date = other.Date;
            SequenceNumber = other.SequenceNumber;
            Type = other.Type;
            Name = other.Name;
            Tip = other.Tip;
            IrpfPercent = other.IrpfPercent;
            IvaPercent = other.IvaPercent;
            SessionsTotal = other.SessionsTotal;
            SessionCount = other.SessionCount;
            IsPaid = other.IsPaid;
        }

        public BillSummary ToSummary() => new(
            Id, PayerId, Type, SequenceNumber, Name, CreatedUTC, Tip, IrpfPercent, PayerName, SessionsTotal, SessionCount, IsPaid, IvaPercent);

        public List<string> Validate(IStringLocalizer loc)
        {
            List<string> errors = [];
            if (Tip < 0)
            {
                errors.Add(loc.Get(ResourceKeys.Billing.NegativeTipValidation));
            }
            if (SequenceNumber <= 0)
            {
                errors.Add(loc.Get(ResourceKeys.Billing.InvalidSequenceValidation));
            }
            if (IrpfPercent < 0 || IrpfPercent > 100)
            {
                errors.Add(loc.Get(ResourceKeys.Billing.InvalidIrpfValidation));
            }
            if (IvaPercent < 0 || IvaPercent > 100)
            {
                errors.Add(loc.Get(ResourceKeys.Billing.InvalidIvaValidation));
            }
            return errors;
        }
    }
}
