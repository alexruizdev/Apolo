using CommunityToolkit.Mvvm.ComponentModel;
using Models;
using System.ComponentModel;

namespace ViewModels
{
    public partial class SpecificationFormViewModel : BaseFormViewModel
    {
        [ObservableProperty] private SpecificationViewModel _specification;

        public SpecificationFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            IEnumerable<StudentOption> students,
            IEnumerable<ServiceSummary> services)
            : base(stringLocalizer, userProfileService, students, services, editMode: false)
        {
            Specification = new SpecificationViewModel(Helper.NewSpecification(), Profile);
            _editTitle = ResourceKeys.Specifications.EditTitle;
            _newTitle = ResourceKeys.Specifications.NewTitle;
            UpdatePriceHeader();
            ValidateForm();
        }

        public SpecificationFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            IEnumerable<StudentOption> students,
            IEnumerable<ServiceSummary> services,
            SpecificationSummary specification)
            : base(stringLocalizer, userProfileService, students, services, editMode: true)
        {
            Specification = new SpecificationViewModel(specification, Profile);
            _editTitle = ResourceKeys.Specifications.EditTitle;
            _newTitle = ResourceKeys.Specifications.NewTitle;

            _isUpdating = true;
            try
            {
                SelectedStudent = Students.FirstOrDefault(s => s.Id == specification.StudentId);
                SelectedService = Services.FirstOrDefault(s => s.Id == specification.ServiceId);
                StudentSearchText = specification.StudentName;
                if (SelectedStudent != null)
                {
                    Specification.StudentId = SelectedStudent.Id;
                    Specification.StudentName = SelectedStudent.FullName;
                }
            }
            finally
            {
                _isUpdating = false;
            }

            UpdatePriceHeader();
            ValidateForm();
        }

        public SpecificationFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            IEnumerable<StudentOption> students,
            IEnumerable<ServiceSummary> services,
            SpecificationViewModel specification)
            : this(stringLocalizer, userProfileService, students, services, specification.ToSummary())
        {
        }

        // --- CASCADING LOGIC ---

        partial void OnSpecificationChanged(SpecificationViewModel? oldValue, SpecificationViewModel newValue)
        {
            if (oldValue != null)
                oldValue.PropertyChanged -= OnSpecificationPropertyChanged;
            if (newValue != null)
            {
                newValue.PropertyChanged += OnSpecificationPropertyChanged;
                UpdatePriceHeader();
            }
        }

        private void OnSpecificationPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_isUpdating) return;

            switch (e.PropertyName)
            {
                case nameof(SpecificationViewModel.IsPricePerHour):
                    UpdatePriceHeader();
                    ValidateForm();
                    break;

                case nameof(SpecificationViewModel.Name):
                case nameof(SpecificationViewModel.Price):
                case nameof(SpecificationViewModel.DurationMinutes):
                    ValidateForm();
                    break;

                case nameof(SpecificationViewModel.ServicePrice):
                case nameof(SpecificationViewModel.FinalPrice):
                    // Validity didn't change, but title price needs update
                    UpdateTitle(!IsPrimaryButtonEnabled);
                    break;
            }
        }

        override public void ValidateItem(ref List<string> errors)
        {
            if (Specification != null)
            {
                errors.AddRange(Specification.Validate(_loc));
            }
        }

        override protected void UpdatePriceHeader()
        {
            if (Specification == null) return;

            PriceHeader = Specification.IsPricePerHour
                ? _loc.Get(ResourceKeys.Common.PricePerHour)
                : _loc.Get(ResourceKeys.Common.Price);
        }

        protected override async Task OnStudentChangedAsync(StudentOption? value)
        {
            if (value != null)
            {
                Specification.StudentId = value.Id;
                Specification.StudentName = value.FullName;
            }
            else
            {
                Specification.StudentId = Guid.Empty;
                Specification.StudentName = string.Empty;
            }

            if (!_isUpdating)
            {
                ValidateForm();
            }
        }

        override protected void UpdateServiceDerivedFields(decimal? forcedPrice)
        {
            if (SelectedService is ServiceSummary s)
            {
                Specification.ServiceId = s.Id;
                Specification.ServiceName = s.Name;
                Specification.ServicePrice = s.Price;
                Specification.Name = s.Name;
                Specification.Price = forcedPrice ?? s.Price;
                Specification.IsPricePerHour = s.IsPricePerHour;
                if (s.IsPricePerHour && Specification.DurationMinutes <= 0)
                {
                    Specification.DurationMinutes = 60;
                }
            }
            else
            {
                Specification.ServiceId = Guid.Empty;
                Specification.ServiceName = string.Empty;
                Specification.ServicePrice = 0;
                Specification.Name = string.Empty;
                Specification.Price = 0;
                Specification.IsPricePerHour = false;
            }
        }

        override protected decimal GetFinalPrice() => Specification?.FinalPrice ?? 0;
    }
}
