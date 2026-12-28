using CommunityToolkit.Mvvm.ComponentModel;
using Models;
using System.Collections.ObjectModel;
using System.Globalization;

namespace ViewModels
{
    public partial class BaseFormViewModel : BaseViewModel
    {
        // Dropdown Items Sources
        public ObservableCollection<StudentOption> Students { get; } = [];
        public ObservableCollection<ServiceSummary> Services { get; } = [];
        public ObservableCollection<StudentOption> FilteredStudents { get; } = [];

        // Form Fields
        [ObservableProperty] protected StudentOption? _selectedStudent;
        [ObservableProperty] protected ServiceSummary? _selectedService;

        // Dynamic UI Configurations
        [ObservableProperty] private string _priceHeader = string.Empty;
        [ObservableProperty] protected string _studentSearchText = string.Empty;
        [ObservableProperty] private bool _isPrimaryButtonEnabled;
        [ObservableProperty] private bool _isEditMode = false;

        [ObservableProperty] private string _dialogTitle = string.Empty;
        protected bool _isUpdating;
        protected string _editTitle = string.Empty;
        protected string _newTitle = string.Empty;

        public BaseFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            IEnumerable<StudentOption> students,
            IEnumerable<ServiceSummary> services,
            bool editMode = false)
            : base(stringLocalizer, userProfileService)
        {
            IsEditMode = editMode;

            foreach (var student in students) Students.Add(student);
            foreach (var service in services) Services.Add(service);

            if (!editMode)
            {
                foreach (var student in Students) FilteredStudents.Add(student);
            }
        }

        virtual protected void UpdateServiceDerivedFields(decimal? forcedPrice) { }
        virtual protected void UpdatePriceHeader() { }
        virtual protected decimal GetFinalPrice() => 0;

        protected void UpdateTitle(bool hasErrors)
        {
            if (IsEditMode)
            {
                DialogTitle = hasErrors
                    ? _loc.Get(_editTitle, CurrencyHelper.GetPlaceholder(Currency))
                    : _loc.Get(_editTitle, CurrencyHelper.Format(GetFinalPrice(), Currency));
            }
            else
            {
                DialogTitle = (hasErrors || SelectedService == null)
                    ? _loc.Get(_newTitle, CurrencyHelper.GetPlaceholder(Currency))
                    : _loc.Get(_newTitle, CurrencyHelper.Format(GetFinalPrice(), Currency));
            }
        }

        virtual public void ValidateItem(ref List<string> errors) { }

        public bool ValidateForm()
        {
            var errors = new List<string>();

            if (!IsEditMode)
            {
                if (SelectedStudent == null)
                    errors.Add(_loc.Get(ResourceKeys.Common.SelectStudentValidation));

                if (SelectedService == null)
                    errors.Add(_loc.Get(ResourceKeys.Common.SelectServiceValidation));
            }

            ValidateItem(ref errors);

            bool isValid = errors.Count == 0;
            IsPrimaryButtonEnabled = isValid;

            UpdateTitle(!isValid);

            if (isValid)
            {
                SetExitFunction();
            }
            else
            {
                SetExitFunction(string.Join(Environment.NewLine, errors), InfoBarType.Error);
            }

            return isValid;
        }

        partial void OnStudentSearchTextChanged(string value)
        {
            FilteredStudents.Clear();

            if (string.IsNullOrWhiteSpace(value))
            {
                SelectedStudent = null;

                foreach (var student in Students) FilteredStudents.Add(student);
                return;
            }

            // Perform case-insensitive containment filter
            var matches = Students.Where(s => s.FullName.Contains(value, StringComparison.OrdinalIgnoreCase));
            foreach (var student in matches)
            {
                FilteredStudents.Add(student);
            }

            if (SelectedStudent != null && !string.Equals(SelectedStudent.FullName, value, StringComparison.OrdinalIgnoreCase))
            {
                SelectedStudent = null;
            }
        }

        partial void OnSelectedServiceChanged(ServiceSummary? value)
        {
            if (_isUpdating) return;

            _isUpdating = true;
            try
            {
                UpdateServiceDerivedFields(null);
                OnServiceChangedCore(value);
            }
            finally
            {
                _isUpdating = false;
            }

            UpdatePriceHeader();
            ValidateForm();
        }

        async partial void OnSelectedStudentChanged(StudentOption? value)
        {
            await OnStudentChangedAsync(value);
        }

        protected virtual async Task OnStudentChangedAsync(StudentOption? value)
        { }

        protected virtual void OnServiceChangedCore(ServiceSummary? value) { }
    }
}
