using CommunityToolkit.Mvvm.ComponentModel;
using Models;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace ViewModels
{
    public partial class SessionFormViewModel : BaseFormViewModel
    {
        private readonly Func<List<Guid>, Task<IEnumerable<SpecificationOption>>>? _getSpecificationsAsync;

        public ObservableCollection<SpecificationOption> Specifications { get; } = [];
        public ObservableCollection<DateOnly> SelectedDates { get; } = [];

        [ObservableProperty] private SessionViewModel _session;
        [ObservableProperty] private SpecificationOption? _selectedSpecification;
        [ObservableProperty] private bool _isSpecificationEnabled;
        [ObservableProperty] private string _datesHeader = string.Empty;

        public SessionFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            IEnumerable<ClientOption> clients,
            IEnumerable<ServiceSummary> services,
            Func<List<Guid>, Task<IEnumerable<SpecificationOption>>>? getSpecificationsAsync = null)
            : base(stringLocalizer, userProfileService, clients, services, editMode: false)
        {
            _getSpecificationsAsync = getSpecificationsAsync;
            _editTitle = ResourceKeys.Sessions.EditTitle;
            _newTitle = ResourceKeys.Sessions.NewTitle;

            Session = new SessionViewModel(Helper.NewSession())
            {
                TravelAllowance = Profile.TravelAllowance,
                WeekendFee = Profile.WeekendFee,
                PriceRounding = Profile.PriceRounding
            };

            _isUpdating = true;
            try
            {
                if (Services.Count > 0)
                {
                    SelectedService = Services[0];
                    UpdateServiceDerivedFields(null);
                }
            }
            finally
            {
                _isUpdating = false;
            }

            UpdatePriceHeader();
            UpdateDatesHeader();
            ValidateForm(showErrors: false);
        }

        public SessionFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            IEnumerable<ClientOption> clients,
            IEnumerable<ServiceSummary> services,
            SessionSummary session,
            Func<List<Guid>, Task<IEnumerable<SpecificationOption>>>? getSpecificationsAsync = null)
            : base(stringLocalizer, userProfileService, clients, services, editMode: true)
        {
            _getSpecificationsAsync = getSpecificationsAsync;
            _editTitle = ResourceKeys.Sessions.EditTitle;
            _newTitle = ResourceKeys.Sessions.NewTitle;
            Session = new SessionViewModel(session);

            UpdatePriceHeader();
            ValidateForm(showErrors: true);
        }

        public SessionFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            IEnumerable<ClientOption> clients,
            IEnumerable<ServiceSummary> services,
            SessionViewModel session,
            Func<List<Guid>, Task<IEnumerable<SpecificationOption>>>? getSpecificationsAsync = null)
            : this(stringLocalizer, userProfileService, clients, services, session.ToSummary(), getSpecificationsAsync)
        {
        }

        public SessionFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            IEnumerable<ClientOption> clients,
            IEnumerable<ServiceSummary> services,
            SpecificationSummary spec,
            Func<List<Guid>, Task<IEnumerable<SpecificationOption>>>? getSpecificationsAsync = null)
            : base(stringLocalizer, userProfileService, clients, services, editMode: false)
        {
            _getSpecificationsAsync = getSpecificationsAsync;
            _editTitle = ResourceKeys.Sessions.EditTitle;
            _newTitle = ResourceKeys.Sessions.NewTitle;

            Session = new SessionViewModel(Helper.NewSession(spec))
            {
                TravelAllowance = Profile.TravelAllowance,
                WeekendFee = Profile.WeekendFee,
                PriceRounding = Profile.PriceRounding
            };

            _isUpdating = true;
            try
            {
                SelectedClient = Clients.FirstOrDefault(s => s.Id == spec.ClientId);
                SelectedService = Services.FirstOrDefault(s => s.Id == spec.ServiceId);
                ClientSearchText = spec.ClientName;
                if (SelectedClient != null)
                {
                    Session.ClientId = SelectedClient.Id;
                    Session.ClientName = SelectedClient.FullName;
                }
            }
            finally
            {
                _isUpdating = false;
            }

            UpdatePriceHeader();
            UpdateDatesHeader();
            ValidateForm(showErrors: false);
        }

        // --- CASCADING LOGIC ---

        partial void OnSessionChanged(SessionViewModel? oldValue, SessionViewModel newValue)
        {
            if (oldValue != null)
                oldValue.PropertyChanged -= OnSessionPropertyChanged;
            if (newValue != null)
            {
                newValue.PropertyChanged += OnSessionPropertyChanged;
                UpdatePriceHeader();
            }
        }

        private void OnSessionPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_isUpdating) return;

            switch (e.PropertyName)
            {
                case nameof(SessionViewModel.IsPricePerHour):
                    UpdatePriceHeader();
                    ValidateForm();
                    break;

                case nameof(SessionViewModel.Name):
                case nameof(SessionViewModel.BasePrice):
                case nameof(SessionViewModel.DurationMinutes):
                    ValidateForm();
                    break;

                case nameof(SessionViewModel.FinalPrice):
                    // Validity didn't change, but title price needs update
                    UpdateTitle(!IsPrimaryButtonEnabled);
                    break;
            }
        }

        override public void ValidateItem(ref List<string> errors)
        {
            if (Session != null)
            {
                errors.AddRange(Session.Validate(_loc));
            }

            if (!IsEditMode && SelectedDates.Count == 0)
            {
                errors.Add(_loc.Get(ResourceKeys.Sessions.SelectDateValidation));
            }
        }

        private void UpdateDatesHeader()
        {
            DatesHeader = _loc.Get(ResourceKeys.Sessions.SelectedDatesHeader, SelectedDates.Count);
        }

        public void SetSelectedDates(IEnumerable<DateOnly> dates)
        {
            var sortedDates = dates.Distinct().OrderBy(d => d).ToList();

            SelectedDates.Clear();
            foreach (var date in sortedDates)
            {
                SelectedDates.Add(date);
            }

            if (sortedDates.Count > 0)
            {
                Session.Date = sortedDates[0];
            }

            UpdateDatesHeader();
            ValidateForm();
        }

        public List<SessionViewModel> GetSessionsToCreate()
        {
            return [.. SelectedDates
                .Distinct()
                .OrderBy(d => d)
                .Select(date => new SessionViewModel(Session.ToSummary() with { Id = Guid.NewGuid(), Date = date }))];
        }

        override protected void UpdatePriceHeader()
        {
            if (Session == null) return;

            PriceHeader = Session.IsPricePerHour
                ? _loc.Get(ResourceKeys.Common.PricePerHour)
                : _loc.Get(ResourceKeys.Common.Price);
        }

        protected override async Task OnClientChangedAsync(ClientOption? value)
        {
            if (value != null)
            {
                Session.ClientId = value.Id;
                Session.ClientName = value.FullName;
            }
            else
            {
                Session.ClientId = Guid.Empty;
                Session.ClientName = string.Empty;
            }

            Specifications.Clear();

            if (value == null)
            {
                IsSpecificationEnabled = false;
                if (!_isUpdating)
                {
                    ValidateForm();
                }
                return;
            }

            if (_getSpecificationsAsync != null)
            {
                try
                {
                    var ids = new List<Guid> { value.Id };
                    var specs = await _getSpecificationsAsync(ids);
                    foreach (var spec in specs)
                    {
                        Specifications.Add(spec);
                    }
                    IsSpecificationEnabled = Specifications.Count > 0;
                }
                catch
                {
                    IsSpecificationEnabled = false;
                }
            }

            if (!_isUpdating)
            {
                ValidateForm();
            }
        }

        protected override void OnServiceChangedCore(ServiceSummary? value)
        {
            SelectedSpecification = null;
        }

        partial void OnSelectedSpecificationChanged(SpecificationOption? value)
        {
            if (value == null) return;

            _isUpdating = true;
            try
            {
                SelectedService = Services.FirstOrDefault(x => x.Id == value.ServiceId);
                Session.DurationMinutes = value.DurationMinutes ?? 0;
                Session.IsOnline = value.IsOnline;
                Session.IsWeekendOrHoliday = value.IsWeekend;
                UpdateServiceDerivedFields(value.Price);
            }
            finally
            {
                _isUpdating = false;
            }

            UpdatePriceHeader();
            ValidateForm(showErrors: true);
        }

        override protected void UpdateServiceDerivedFields(decimal? forcedPrice)
        {
            if (SelectedService is ServiceSummary s)
            {
                Session.Name = s.Name;
                Session.BasePrice = forcedPrice ?? s.Price;

                Session.IsPricePerHour = s.IsPricePerHour;
                if (s.IsPricePerHour && Session.DurationMinutes <= 0)
                {
                    Session.DurationMinutes = 60;
                }
            }
            else
            {
                Session.Name = string.Empty;
                Session.BasePrice = 0;
                Session.IsPricePerHour = false;
            }
        }

        override protected decimal GetFinalPrice() => Session?.FinalPrice ?? 0;
    }
}
