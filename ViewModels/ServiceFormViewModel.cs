using CommunityToolkit.Mvvm.ComponentModel;
using Models;
using System.ComponentModel;

namespace ViewModels
{
    public partial class ServiceFormViewModel : BaseViewModel
    {
        private bool _hasInteracted;

        public ServiceViewModel Service { get; }

        [ObservableProperty]
        private bool _isEditMode;

        [ObservableProperty]
        private bool _isPrimaryButtonEnabled;

        [ObservableProperty]
        private string _dialogTitle = string.Empty;

        public ServiceFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService)
            : base(stringLocalizer, userProfileService)
        {
            Service = new ServiceViewModel(Helper.NewService());
            _isEditMode = false;
            Service.PropertyChanged += OnServicePropertyChanged;
            ValidateForm(showErrors: false);
        }

        public ServiceFormViewModel(
            ServiceSummary service,
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService)
            : base(stringLocalizer, userProfileService)
        {
            Service = new ServiceViewModel(service);
            _isEditMode = true;
            Service.PropertyChanged += OnServicePropertyChanged;
            ValidateForm(showErrors: true);
        }

        public ServiceFormViewModel(
            ServiceViewModel service,
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService)
            : this(service.ToSummary(), stringLocalizer, userProfileService)
        {
        }

        private void OnServicePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            _hasInteracted = true;
            ValidateForm(showErrors: true);
        }

        public bool ValidateForm(bool showErrors = true)
        {
            var errors = Service.Validate(_loc);

            if (errors.Count > 0 && (showErrors || _hasInteracted))
            {
                InfoMessage = FormatValidationErrors(errors);
                InfoBarType = InfoBarType.Error;
                OpenInfoBar = true;
            }
            else
            {
                InfoMessage = null;
                OpenInfoBar = false;
            }

            DialogTitle = IsEditMode
                ? _loc.Get(ResourceKeys.Services.EditTitle)
                : _loc.Get(ResourceKeys.Services.NewTitle);

            IsPrimaryButtonEnabled = errors.Count == 0;
            return IsPrimaryButtonEnabled;
        }
    }
}
