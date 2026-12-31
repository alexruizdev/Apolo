using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Models;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace ViewModels
{
    public partial class ClientFormViewModel : BaseViewModel
    {
        private bool _isUpdating;
        private bool _hasInteracted;

        public ClientViewModel Client { get; }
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

        public ClientFormViewModel(
            IEnumerable<PayerOption> payers,
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService)
            : base(stringLocalizer, userProfileService)
        {
            Client = new ClientViewModel(Helper.NewClient());
            _isEditMode = false;

            foreach (var payer in payers)
            {
                Payers.Add(payer);
            }

            Client.PropertyChanged += OnClientPropertyChanged;
            ValidateForm(showErrors: false);
        }

        public ClientFormViewModel(
            IEnumerable<PayerOption> payers,
            ClientSummary client,
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService)
            : base(stringLocalizer, userProfileService)
        {
            Client = new ClientViewModel(client);
            _isEditMode = true;

            foreach (var payer in payers)
            {
                Payers.Add(payer);
            }

            _isUpdating = true;
            try
            {
                SelectedPayer = Payers.FirstOrDefault(p => p.Id == client.PayerId);
                if (SelectedPayer is not null)
                {
                    Client.PayerId = SelectedPayer.Id;
                    Client.PayerName = SelectedPayer.FullName;
                }
            }
            finally
            {
                _isUpdating = false;
            }

            Client.PropertyChanged += OnClientPropertyChanged;
            ValidateForm(showErrors: true);
        }

        public ClientFormViewModel(
            IEnumerable<PayerOption> payers,
            ClientViewModel client,
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService)
            : this(payers, client.ToSummary(), stringLocalizer, userProfileService)
        {
        }

        partial void OnSelectedPayerChanged(PayerOption? value)
        {
            if (_isUpdating)
                return;

            _isUpdating = true;
            try
            {
                Client.PayerId = value?.Id ?? Guid.Empty;
                Client.PayerName = value?.FullName ?? string.Empty;
            }
            finally
            {
                _isUpdating = false;
            }

            _hasInteracted = true;
            ValidateForm(showErrors: true);
        }

        [RelayCommand]
        public void ClearPayer()
        {
            SelectedPayer = null;
        }

        private void OnClientPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_isUpdating)
                return;

            _hasInteracted = true;
            ValidateForm(showErrors: true);
        }

        public bool ValidateForm(bool showErrors = true)
        {
            var errors = Client.Validate(_loc, IsEditMode);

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
                ? _loc.Get(ResourceKeys.Clients.EditTitle)
                : _loc.Get(ResourceKeys.Clients.NewTitle);

            IsPrimaryButtonEnabled = errors.Count == 0;
            return IsPrimaryButtonEnabled;
        }
    }
}
