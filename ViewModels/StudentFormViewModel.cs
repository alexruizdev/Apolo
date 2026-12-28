using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Models;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace ViewModels
{
    public partial class StudentFormViewModel : BaseViewModel
    {
        private bool _isUpdating;

        public StudentViewModel Student { get; }
        public ObservableCollection<PayerOption> Payers { get; } = [];

        [ObservableProperty]
        private PayerOption? _selectedPayer;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsCreateMode))]
        private bool _isEditMode;

        public bool IsCreateMode => !IsEditMode;

        [ObservableProperty]
        private bool _isPrimaryButtonEnabled;

        [ObservableProperty]
        private string _dialogTitle = string.Empty;

        public StudentFormViewModel(
            IEnumerable<PayerOption> payers,
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService)
            : base(stringLocalizer, userProfileService)
        {
            Student = new StudentViewModel(Helper.NewStudent());
            _isEditMode = false;

            foreach (var payer in payers)
            {
                Payers.Add(payer);
            }

            Student.PropertyChanged += OnStudentPropertyChanged;
            ValidateForm();
        }

        public StudentFormViewModel(
            IEnumerable<PayerOption> payers,
            StudentSummary student,
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService)
            : base(stringLocalizer, userProfileService)
        {
            Student = new StudentViewModel(student);
            _isEditMode = true;

            foreach (var payer in payers)
            {
                Payers.Add(payer);
            }

            _isUpdating = true;
            try
            {
                SelectedPayer = Payers.FirstOrDefault(p => p.Id == student.PayerId);
                if (SelectedPayer is not null)
                {
                    Student.PayerId = SelectedPayer.Id;
                    Student.PayerName = SelectedPayer.FullName;
                }
            }
            finally
            {
                _isUpdating = false;
            }

            Student.PropertyChanged += OnStudentPropertyChanged;
            ValidateForm();
        }

        public StudentFormViewModel(
            IEnumerable<PayerOption> payers,
            StudentViewModel student,
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService)
            : this(payers, student.ToSummary(), stringLocalizer, userProfileService)
        {
        }

        partial void OnSelectedPayerChanged(PayerOption? value)
        {
            if (_isUpdating)
                return;

            _isUpdating = true;
            try
            {
                Student.PayerId = value?.Id ?? Guid.Empty;
                Student.PayerName = value?.FullName ?? string.Empty;
            }
            finally
            {
                _isUpdating = false;
            }

            ValidateForm();
        }

        [RelayCommand]
        public void ClearPayer()
        {
            SelectedPayer = null;
        }

        private void OnStudentPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_isUpdating)
                return;

            ValidateForm();
        }

        public bool ValidateForm()
        {
            var errors = Student.Validate(_loc, IsEditMode);

            if (errors.Count > 0)
            {
                InfoMessage = string.Join(Environment.NewLine, errors);
                InfoBarType = InfoBarType.Error;
                OpenInfoBar = true;
            }
            else
            {
                InfoMessage = null;
                OpenInfoBar = false;
            }

            DialogTitle = IsEditMode
                ? _loc.Get(ResourceKeys.Students.EditTitle)
                : _loc.Get(ResourceKeys.Students.NewTitle);

            IsPrimaryButtonEnabled = errors.Count == 0;
            return IsPrimaryButtonEnabled;
        }
    }
}
