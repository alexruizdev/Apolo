using CommunityToolkit.Mvvm.ComponentModel;
using Models;

namespace ViewModels
{
    public partial class PayerViewModel : ObservableObject, ISummary
    {
        public Guid Id { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Name))]
        private string _firstName = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Name))]
        private string _lastName = string.Empty;

        public string Name => Helper.GetFullName(FirstName, LastName);

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasOutstanding))]
        [NotifyPropertyChangedFor(nameof(HasNoOutstanding))]
        private decimal _outstanding;

        public bool HasOutstanding => Outstanding > 0m;
        public bool HasNoOutstanding => Outstanding <= 0m;

        [ObservableProperty]
        private string _address = string.Empty;

        [ObservableProperty]
        private string _zip = string.Empty;

        [ObservableProperty]
        private string _city = string.Empty;

        [ObservableProperty]
        private string _taxId = string.Empty;

        public PayerViewModel(PayerSummary p)
        {
            Id = p.Id;
            FirstName = p.FirstName ?? string.Empty;
            LastName = p.LastName ?? string.Empty;
            Outstanding = p.Outstanding;
            Address = p.Address ?? string.Empty;
            Zip = p.Zip ?? string.Empty;
            City = p.City ?? string.Empty;
            TaxId = p.TaxId ?? string.Empty;
        }

        public void TrimFields()
        {
            FirstName = (FirstName ?? string.Empty).Trim();
            LastName = (LastName ?? string.Empty).Trim();
            Address = (Address ?? string.Empty).Trim();
            Zip = (Zip ?? string.Empty).Trim();
            City = (City ?? string.Empty).Trim();
            TaxId = (TaxId ?? string.Empty).Trim();
        }

        public List<string> Validate(IStringLocalizer loc)
        {
            List<string> errors = [];
            if (string.IsNullOrWhiteSpace(FirstName) && string.IsNullOrWhiteSpace(LastName))
            {
                errors.Add(loc.Get(ResourceKeys.Common.PersonNameValidation));
            }
            return errors;
        }

        public void UpdateFrom(PayerViewModel other)
        {
            FirstName = other.FirstName;
            LastName = other.LastName;
            Outstanding = other.Outstanding;
            Address = other.Address;
            Zip = other.Zip;
            City = other.City;
            TaxId = other.TaxId;
        }

        public PayerSummary ToSummary() => new(
            Id, FirstName, LastName, Outstanding, Address, Zip, City, TaxId);

        public Payer ToEntity()
        {
            TrimFields();
            return new Payer
            {
                Id = Id == Guid.Empty ? Guid.NewGuid() : Id,
                FirstName = FirstName,
                LastName = LastName,
                Address = Address,
                ZipCode = Zip,
                City = City,
                TaxId = TaxId
            };
        }
    }
}
