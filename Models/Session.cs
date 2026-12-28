using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Models
{
    public sealed record SessionLine(
        Guid Id,
        Guid StudentId,
        DateOnly Date,
        string Name,
        string StudentName,
        decimal FinalPrice,
        bool IsPaid,
        int? DurationMinutes,
        bool IsLateCancellation = false)
    { }

    public sealed record SessionSummary (
        Guid Id,
        DateOnly Date,
        string Name,
        decimal FinalPrice,
        bool IsPaid,
        Guid StudentId,
        string StudentName,
        Guid? BillingDocumentId,
        string BillingName,
        bool IsPricePerHour,
        int DurationMinutes,
        decimal BasePrice,
        bool IsOnline,
        decimal TravelAllowance,
        bool IsWeekendOrHoliday,
        decimal WeekendFee,
        decimal PriceRounding,
        string? Notes,
        bool IsLateCancellation = false)
    {
        public string ShortNote => Session.Truncate(Notes, 70);
    }
    public sealed class Session
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public DateOnly Date { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public decimal FinalPrice { get; private set; }
        public bool IsPaid { get; set; }
        [Precision(18, 2)]
        public Guid StudentId { get; set; }
        public Student Student { get; set; } = null!;
        public Guid? BillingDocumentId { get; set; }
        public BillingDocument? BillingDocument { get; set; }
        public int? DurationMinutes { get; private set; }
        [Precision(18, 2)]
        public decimal BasePrice { get; private set; }
        public bool IsOnline { get; private set; }
        public decimal TravelAllowance { get; private set; }
        public bool IsWeekendOrHoliday{ get; private set; }
        public decimal WeekendFee { get; private set; }
        public decimal PriceRounding { get; private set; }
        public string? Notes { get; set; }
        public bool IsLateCancellation { get; private set; }

        public Session(DateOnly date, string name, bool isPaid, Guid studentId, Guid? billingDocumentId, 
            int? durationMinutes, decimal basePrice, 
            bool isOnline, decimal travelAllowance, bool isWeekendOrHoliday, decimal weekendFee, decimal priceRounding, string? notes, bool isLateCancellation = false)
        {
            Date = date;
            Name = name;
            IsPaid = isPaid;
            StudentId = studentId;
            BillingDocumentId = billingDocumentId;
            DurationMinutes = durationMinutes;
            BasePrice = basePrice;
            IsOnline = isOnline;
            TravelAllowance = travelAllowance;
            IsWeekendOrHoliday = isWeekendOrHoliday;
            WeekendFee = weekendFee;
            PriceRounding = priceRounding;
            Notes = notes;
            IsLateCancellation = isLateCancellation;
            FinalPrice = GetPrice();
        }

        // We allow to update session core information when is not paid
        public bool Set(int? duration, decimal price, bool online, decimal travel, bool weekend, decimal fee, decimal priceRounding, bool isLateCancellation = false)
        {
            if (IsPaid || BillingDocumentId is not null)
                return false;
            DurationMinutes = duration;
            BasePrice = price;
            IsOnline = online;
            TravelAllowance = travel;
            IsWeekendOrHoliday = weekend;
            WeekendFee = fee;
            PriceRounding = priceRounding;
            IsLateCancellation = isLateCancellation;
            FinalPrice = GetPrice();
            return true;
        }

        private decimal GetPrice() => GetPrice(IsOnline, TravelAllowance, IsWeekendOrHoliday, WeekendFee,
            BasePrice, DurationMinutes, PriceRounding);

        public static decimal GetPrice(bool isOnline, decimal travelAllowance,
            bool isWeekend, decimal weekendFee, 
            decimal basePrice, int? duration,
            decimal priceRounding)
        {
            decimal travel = isOnline ? 0 : travelAllowance;
            decimal price = isWeekend ? weekendFee + basePrice : basePrice;
            if (duration is not null && duration > 0)
            {
                price *= duration.Value / 60m;
            }
            decimal total = travel + price;
            return RoundPrice(total, priceRounding);
        }

        public static decimal RoundPrice(decimal total, decimal priceRounding)
        {
            if (priceRounding <= 0m)
            {
                return Math.Round(total, 2, MidpointRounding.AwayFromZero);
            }

            decimal factor = 1m / priceRounding;
            return Math.Round(total * factor, MidpointRounding.AwayFromZero) / factor;
        }

        public static string GetRate(bool isPricePerHour, int duration)
            => isPricePerHour ? $"{Math.Round(duration / 60m, 2)}" : "1";  

        public static string Truncate(string? input, int maxLength)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;

            return input.Length <= maxLength
                ? input
                : $"{input[..maxLength]}...";
        }
    }
}
