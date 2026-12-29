using CommunityToolkit.Mvvm.ComponentModel;
using Models;

namespace ViewModels
{
    public partial class ServiceViewModel : ObservableObject, ISummary
    {
        public Guid Id { get; set; }

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        private bool _isPricePerHour;

        [ObservableProperty]
        private decimal _price;

        public ServiceViewModel(ServiceSummary s)
        {
            ApplySummary(s);
        }

        public void ApplySummary(ServiceSummary s)
        {
            Id = s.Id;
            Name = s.Name ?? string.Empty;
            IsPricePerHour = s.IsPricePerHour;
            Price = s.Price;
        }

        public void TrimFields()
        {
            Name = (Name ?? string.Empty).Trim();
        }

        public List<string> Validate(IStringLocalizer loc)
        {
            List<string> errors = [];
            if (string.IsNullOrWhiteSpace(Name))
            {
                errors.Add(loc.Get(ResourceKeys.Common.ServiceNameValidation));
            }
            if (Price < 0)
            {
                errors.Add(loc.Get(ResourceKeys.Common.PriceValidation));
            }
            return errors;
        }

        public void UpdateFrom(ServiceViewModel other)
        {
            Name = other.Name;
            IsPricePerHour = other.IsPricePerHour;
            Price = other.Price;
        }

        public ServiceSummary ToSummary() => new(Id, Name, IsPricePerHour, Price);

        public Service ToEntity()
        {
            TrimFields();
            return new Service
            {
                Id = Id == Guid.Empty ? Guid.NewGuid() : Id,
                Name = Name,
                IsPricePerHour = IsPricePerHour,
                Price = Price
            };
        }
    }
}
