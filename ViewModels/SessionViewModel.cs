using CommunityToolkit.Mvvm.ComponentModel;
using Models;

namespace ViewModels
{
    public partial class SessionViewModel(SessionSummary l) : ObservableObject, ISummary
    {
        public Guid Id { get; } = l.Id;
        public Guid? BillingDocumentId { get; } = l.BillingDocumentId;
        public Guid StudentId { get; set; } = l.StudentId;
        public string ShortNote => Session.Truncate(Notes, 70);

        [ObservableProperty] private DateOnly _date = l.Date;
        [ObservableProperty] private string _name = l.Name;
        [ObservableProperty] private decimal _finalPrice = l.FinalPrice;
        [ObservableProperty] private bool _isPaid = l.IsPaid;
        [ObservableProperty] private string _studentName = l.StudentName;
        [ObservableProperty] private string _billingName = l.BillingName;
        [ObservableProperty] private bool _isPricePerHour = l.IsPricePerHour;
        [ObservableProperty] private int _durationMinutes = l.DurationMinutes;
        [ObservableProperty] private decimal _basePrice = l.BasePrice;
        [ObservableProperty] private bool _isOnline = l.IsOnline;
        [ObservableProperty] private decimal _travelAllowance = l.TravelAllowance;
        [ObservableProperty] private bool _isWeekendOrHoliday = l.IsWeekendOrHoliday;
        [ObservableProperty] private decimal _weekendFee = l.WeekendFee;
        [ObservableProperty] private decimal _priceRounding = l.PriceRounding;

        [ObservableProperty] private bool _isLateCancellation = l.IsLateCancellation;
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ShortNote))]
        private string? _notes = l.Notes;

        // Recalculate price whenever pricing factors change
        partial void OnIsPricePerHourChanged(bool value)
        {
            if (value && DurationMinutes <= 0)
                DurationMinutes = 60;
            else if (!value && DurationMinutes != 0)
                DurationMinutes = 0;
            else
                RecalculatePrice();
        }
        partial void OnBasePriceChanged(decimal value) => RecalculatePrice();
        partial void OnDurationMinutesChanged(int value) => RecalculatePrice();
        partial void OnIsOnlineChanged(bool value) => RecalculatePrice();
        partial void OnIsWeekendOrHolidayChanged(bool value) => RecalculatePrice();
        partial void OnTravelAllowanceChanged(decimal value) => RecalculatePrice();
        partial void OnWeekendFeeChanged(decimal value) => RecalculatePrice();
        partial void OnPriceRoundingChanged(decimal value) => RecalculatePrice();

        private void RecalculatePrice()
        {
            FinalPrice = Session.GetPrice(IsOnline, TravelAllowance, IsWeekendOrHoliday, WeekendFee, BasePrice,
                IsPricePerHour ? DurationMinutes : null, PriceRounding);
        }

        public List<string> Validate(IStringLocalizer loc)
        {
            var errors = new List<string>();

            if (IsPricePerHour && DurationMinutes <= 0)
                errors.Add(loc.Get(ResourceKeys.Common.DurationValueValidation));
            if (BasePrice <= 0)
                errors.Add(loc.Get(ResourceKeys.Common.PriceValidation));
            if (string.IsNullOrWhiteSpace(Name))
                errors.Add(loc.Get(ResourceKeys.Common.SessionNameValidation));
            return errors;
        }

        public List<string> IsEditable(IStringLocalizer loc)
        {
            var errors = new List<string>();

            if (IsPaid)
                errors.Add(loc.Get(ResourceKeys.Common.SessionPaidValidation));
            if (BillingDocumentId != null)
                errors.Add(loc.Get(ResourceKeys.Common.SessionBillValidation));
            
            return errors;
        }

        public List<string> IsDeletable(IStringLocalizer loc)
        {
            var errors = new List<string>();

            if (BillingDocumentId is not null)
                errors.Add($"{loc.Get(ResourceKeys.Sessions.DeleteError)}: {loc.Get(ResourceKeys.Sessions.SessionAssigned, Name, StudentName, BillingName)}.");

            return errors;
        }

        public void ChangePayment() => IsPaid = !IsPaid;

        public void UpdateFrom(SessionViewModel other)
        {
            Date = other.Date;
            Name = other.Name;
            StudentId = other.StudentId;
            StudentName = other.StudentName;
            BillingName = other.BillingName;
            IsPricePerHour = other.IsPricePerHour;
            DurationMinutes = other.DurationMinutes;
            BasePrice = other.BasePrice;
            IsOnline = other.IsOnline;
            TravelAllowance = other.TravelAllowance;
            IsWeekendOrHoliday = other.IsWeekendOrHoliday;
            WeekendFee = other.WeekendFee;
            PriceRounding = other.PriceRounding;
            IsLateCancellation = other.IsLateCancellation;
            Notes = other.Notes;
            FinalPrice = other.FinalPrice;
        }

        public SessionSummary ToSummary()
            => new(Id, Date, Name, FinalPrice, IsPaid, StudentId, StudentName, BillingDocumentId, BillingName,
                IsPricePerHour, DurationMinutes, BasePrice, IsOnline, TravelAllowance, IsWeekendOrHoliday,
                WeekendFee, PriceRounding, Notes, IsLateCancellation);

        public Session GetSession()
            => new(Date, Name, IsPaid, StudentId, BillingDocumentId, IsPricePerHour ? DurationMinutes : null, BasePrice, IsOnline,
                TravelAllowance, IsWeekendOrHoliday, WeekendFee, PriceRounding, Notes, IsLateCancellation)
            {
                Id = Id
            };
    }
}
