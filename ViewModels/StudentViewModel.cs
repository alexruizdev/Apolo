using CommunityToolkit.Mvvm.ComponentModel;
using Models;

namespace ViewModels
{
    public partial class StudentViewModel : ObservableObject, ISummary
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
        private Guid _payerId;

        [ObservableProperty]
        private string _payerName = string.Empty;

        public StudentViewModel(StudentSummary s)
        {
            ApplySummary(s);
        }

        public void ApplySummary(StudentSummary s)
        {
            Id = s.Id;
            FirstName = s.FirstName ?? string.Empty;
            LastName = s.LastName ?? string.Empty;
            PayerId = s.PayerId;
            PayerName = s.PayerName ?? string.Empty;
        }

        public void TrimFields()
        {
            FirstName = (FirstName ?? string.Empty).Trim();
            LastName = (LastName ?? string.Empty).Trim();
        }

        public List<string> Validate(IStringLocalizer loc, bool isEditMode = false)
        {
            List<string> errors = [];
            if (string.IsNullOrWhiteSpace(FirstName) && string.IsNullOrWhiteSpace(LastName))
            {
                errors.Add(loc.Get(ResourceKeys.Common.PersonNameValidation));
            }
            if (isEditMode && PayerId == Guid.Empty)
            {
                errors.Add(loc.Get(ResourceKeys.Students.SelectPayerValidation));
            }
            return errors;
        }

        public void UpdateFrom(StudentViewModel other)
        {
            FirstName = other.FirstName;
            LastName = other.LastName;
            PayerId = other.PayerId;
            PayerName = other.PayerName;
        }

        public StudentSummary ToSummary() => new(Id, FirstName, LastName, PayerId, PayerName);

        public Student ToEntity()
        {
            TrimFields();
            return new Student
            {
                Id = Id == Guid.Empty ? Guid.NewGuid() : Id,
                FirstName = FirstName,
                LastName = LastName,
                PayerId = PayerId
            };
        }
    }
}
