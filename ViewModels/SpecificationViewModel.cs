using CommunityToolkit.Mvvm.ComponentModel;
using Models;

namespace ViewModels
{
    public partial class SpecificationViewModel(SpecificationSummary s, UserSetting u) : ObservableObject, ISummary
    {
        public Guid Id { get; } = s.Id;
        public Guid StudentId { get; set; } = s.StudentId;
        public Guid ServiceId { get; set; } = s.ServiceId;
        public int UsageCount { get; set; } = s.UsageCount;
        public decimal TravelAllowance { get; } = u.TravelAllowance;
        public decimal WeekendFee { get; } = u.WeekendFee;
        public decimal PriceRounding { get; } = u.PriceRounding;

        [ObservableProperty] private string _name = s.Name;
        [ObservableProperty] private string _studentName = s.StudentName;
        [ObservableProperty] private string _serviceName = s.ServiceName;
        [ObservableProperty] private int _durationMinutes = s.DurationMinutes;
        [ObservableProperty] private bool _isPricePerHour = s.DurationMinutes > 0;
        [ObservableProperty] private decimal? _price = s.Price;
        [ObservableProperty] private bool _isOnline = s.IsOnline;
        [ObservableProperty] private bool _isWeekendOrHoliday = s.IsWeekendOrHoliday;
        [ObservableProperty] private decimal _servicePrice = s.ServicePrice;

        [ObservableProperty]
        private decimal _finalPrice = Session.GetPrice(s.IsOnline, u.TravelAllowance, s.IsWeekendOrHoliday,
            u.WeekendFee, s.Price ?? s.ServicePrice, s.DurationMinutes > 0 ? s.DurationMinutes : null, u.PriceRounding);

        // Recalculate price whenever pricing factors change
        partial void OnPriceChanged(decimal? value) => RecalculatePrice();
        partial void OnServicePriceChanged(decimal value) => RecalculatePrice();
        partial void OnDurationMinutesChanged(int value) => RecalculatePrice();
        partial void OnIsPricePerHourChanged(bool value)
        {
            if (value && DurationMinutes <= 0)
                DurationMinutes = 60;
            else if (!value && DurationMinutes != 0)
                DurationMinutes = 0;
            else
                RecalculatePrice();
        }
        partial void OnIsOnlineChanged(bool value) => RecalculatePrice();
        partial void OnIsWeekendOrHolidayChanged(bool value) => RecalculatePrice();

        private void RecalculatePrice()
        {
            FinalPrice = Session.GetPrice(IsOnline, TravelAllowance, IsWeekendOrHoliday,
                WeekendFee, Price ?? ServicePrice, IsPricePerHour ? DurationMinutes : null, PriceRounding);
        }

        public List<string> Validate(IStringLocalizer loc)
        {
            var errors = new List<string>();

            Name = (Name ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(Name))
                errors.Add(loc.Get(ResourceKeys.Common.SpecificationNameValidation));

            if (IsPricePerHour && DurationMinutes <= 0)
                errors.Add(loc.Get(ResourceKeys.Common.DurationValueValidation));
            if (Price != null)
            {
                if (Price <= 0)
                    errors.Add(loc.Get(ResourceKeys.Common.PriceValidation));
            }
            else
            {
                if (ServicePrice <= 0)
                    errors.Add(loc.Get(ResourceKeys.Common.PriceValidation));
            }
            return errors;
        }

        public void UpdateFrom(SpecificationViewModel other)
        {
            Name = other.Name;
            StudentId = other.StudentId;
            StudentName = other.StudentName;
            ServiceId = other.ServiceId;
            ServiceName = other.ServiceName;
            ServicePrice = other.ServicePrice;
            IsPricePerHour = other.IsPricePerHour;
            DurationMinutes = other.DurationMinutes;
            Price = other.Price;
            IsOnline = other.IsOnline;
            IsWeekendOrHoliday = other.IsWeekendOrHoliday;
            UsageCount = other.UsageCount;
            FinalPrice = other.FinalPrice;
        }

        public Specification GetSpec()
            => new()
            {
                Id = Id,
                Name = Name,
                StudentId = StudentId,
                ServiceId = ServiceId,
                DurationMinutes = IsPricePerHour ? DurationMinutes : null,
                Price = Price,
                IsOnline = IsOnline,
                IsWeekendOrHoliday = IsWeekendOrHoliday,
                UsageCount = UsageCount
            };

        public SpecificationSummary ToSummary() => new(Id, Name, StudentId, StudentName, ServiceId, ServiceName,
            IsPricePerHour ? DurationMinutes : 0, Price, IsOnline, IsWeekendOrHoliday, UsageCount, ServicePrice);

        public decimal BasePrice() => Price ?? ServicePrice;

        public Session GetSession(DateOnly date, string? notes) => new(date, Name, false, StudentId, null, IsPricePerHour ? DurationMinutes : null, BasePrice(), IsOnline,
            TravelAllowance, IsWeekendOrHoliday, WeekendFee, PriceRounding, notes);
    }
}
