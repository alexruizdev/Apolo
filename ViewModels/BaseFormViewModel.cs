using CommunityToolkit.Mvvm.ComponentModel;
using Models;
using System.Collections.ObjectModel;
using System.Globalization;

namespace ViewModels
{
    public partial class BaseFormViewModel : BaseViewModel
    {
        // Dropdown Items Sources
        public ObservableCollection<ClientOption> Clients { get; } = [];
        public ObservableCollection<ServiceSummary> Services { get; } = [];
        public ObservableCollection<ClientOption> FilteredClients { get; } = [];

        // Form Fields
        [ObservableProperty] protected ClientOption? _selectedClient;
        [ObservableProperty] protected ServiceSummary? _selectedService;

        // Dynamic UI Configurations
        [ObservableProperty] private string _priceHeader = string.Empty;
        [ObservableProperty] protected string _clientSearchText = string.Empty;
        [ObservableProperty] private bool _isPrimaryButtonEnabled;
        [ObservableProperty] private bool _isEditMode = false;

        [ObservableProperty] private string _dialogTitle = string.Empty;
        protected bool _isUpdating;
        protected bool _hasInteracted;
        protected string _editTitle = string.Empty;
        protected string _newTitle = string.Empty;

        public BaseFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            IEnumerable<ClientOption> clients,
            IEnumerable<ServiceSummary> services,
            bool editMode = false)
            : base(stringLocalizer, userProfileService)
        {
            IsEditMode = editMode;

            foreach (var client in clients) Clients.Add(client);
            foreach (var service in services) Services.Add(service);

            if (!editMode)
            {
                foreach (var client in Clients) FilteredClients.Add(client);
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

        public bool ValidateForm(bool showErrors = true)
        {
            if (showErrors)
            {
                _hasInteracted = true;
            }

            var errors = new List<string>();

            if (!IsEditMode)
            {
                if (SelectedClient == null)
                    errors.Add(_loc.Get(ResourceKeys.Common.SelectClientValidation));

                if (SelectedService == null)
                    errors.Add(_loc.Get(ResourceKeys.Common.SelectServiceValidation));
            }

            ValidateItem(ref errors);

            bool isValid = errors.Count == 0;
            IsPrimaryButtonEnabled = isValid;

            UpdateTitle(!isValid);

            if (isValid || (!showErrors && !_hasInteracted))
            {
                SetExitFunction();
            }
            else
            {
                SetExitFunction(FormatValidationErrors(errors), InfoBarType.Error);
            }

            return isValid;
        }

        partial void OnClientSearchTextChanged(string value)
        {
            FilteredClients.Clear();

            if (string.IsNullOrWhiteSpace(value))
            {
                SelectedClient = null;

                foreach (var client in Clients) FilteredClients.Add(client);
                return;
            }

            // Perform case-insensitive containment filter
            var matches = Clients.Where(s => s.FullName.Contains(value, StringComparison.OrdinalIgnoreCase));
            foreach (var client in matches)
            {
                FilteredClients.Add(client);
            }

            if (SelectedClient != null && !string.Equals(SelectedClient.FullName, value, StringComparison.OrdinalIgnoreCase))
            {
                SelectedClient = null;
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

        async partial void OnSelectedClientChanged(ClientOption? value)
        {
            await OnClientChangedAsync(value);
        }

        protected virtual async Task OnClientChangedAsync(ClientOption? value)
        { }

        protected virtual void OnServiceChangedCore(ServiceSummary? value) { }
    }
}
