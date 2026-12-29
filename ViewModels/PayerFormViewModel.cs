using CommunityToolkit.Mvvm.ComponentModel;
using Models;
using System.ComponentModel;

namespace ViewModels
{
    public partial class PayerFormViewModel : BaseViewModel
    {
        public PayerViewModel Payer { get; }

        [ObservableProperty]
        private bool _isEditMode;

        [ObservableProperty]
        private bool _isPrimaryButtonEnabled;

        [ObservableProperty]
        private string _dialogTitle = string.Empty;

        public PayerFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService)
            : base(stringLocalizer, userProfileService)
        {
            Payer = new PayerViewModel(Helper.NewPayer());
            _isEditMode = false;
            Payer.PropertyChanged += OnPayerPropertyChanged;
            ValidateForm();
        }

        public PayerFormViewModel(
            PayerSummary payer,
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService)
            : base(stringLocalizer, userProfileService)
        {
            Payer = new PayerViewModel(payer);
            _isEditMode = true;
            Payer.PropertyChanged += OnPayerPropertyChanged;
            ValidateForm();
        }

        public PayerFormViewModel(
            PayerViewModel payer,
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService)
            : this(payer.ToSummary(), stringLocalizer, userProfileService)
        {
        }

        private void OnPayerPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            ValidateForm();
        }

        public bool ValidateForm()
        {
            var errors = Payer.Validate(_loc);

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
                ? _loc.Get(ResourceKeys.Payers.EditTitle)
                : _loc.Get(ResourceKeys.Payers.NewTitle);

            IsPrimaryButtonEnabled = errors.Count == 0;
            return IsPrimaryButtonEnabled;
        }
    }
}
