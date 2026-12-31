using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Models;
using Repository;
using System.Collections.ObjectModel;

namespace ViewModels
{
    public enum InfoBarType
    {
        Success,
        Warning,
        Error,
        Info
    }

    public partial class SectionItem : ObservableObject
    {
        [ObservableProperty] string subtitle = string.Empty;
        [ObservableProperty] string content = string.Empty;
        [ObservableProperty] string? note;
        public SectionItem() { }
        public SectionItem(PolicySectionItem i)
        {
            Subtitle = i.Subtitle;
            Content = i.Content;
            Note = i.Note;
        }
    }

    
    public partial class BaseViewModel(IStringLocalizer stringLocalizer, IUserProfileService userProfileService) : ObservableObject
    {
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsNotBusy))]
        protected bool isBusy;
        public bool IsNotBusy => !IsBusy;
        [ObservableProperty] protected string? infoMessage;
        [ObservableProperty] protected bool openInfoBar;
        [ObservableProperty] protected InfoBarType infoBarType;
        [ObservableProperty] protected string? actionButtonText;
        [ObservableProperty] protected System.Windows.Input.ICommand? actionButtonCommand;
        [ObservableProperty] protected UserSetting profile = LoadInitialProfile(userProfileService);

        private static UserSetting LoadInitialProfile(IUserProfileService userProfileService)
        {
            var loadTask = userProfileService.LoadProfileAsync();
            return loadTask.IsCompletedSuccessfully
                ? new UserSetting(loadTask.Result)
                : new UserSetting();
        }

        public IStringLocalizer _loc = stringLocalizer;
        public IUserProfileService _userProfileService = userProfileService;


        public decimal TravelAllowance => (decimal)Profile.TravelAllowance;
        public decimal WeekendFee => (decimal)Profile.WeekendFee;
        public decimal PriceRounding => (decimal)Profile.PriceRounding;
        public string Currency => CurrencyHelper.NormalizeCode(Profile.Currency);

        [RelayCommand]
        public virtual async Task RefreshProfileAsync()
        {
            Profile = new UserSetting(await _userProfileService.LoadProfileAsync());
        }

        public bool SetEnterFunction(string errorMessage)
        {
            if (IsBusy)
            {
                SetExitBusy(errorMessage);
                return false;
            }
            SetEnterFunction();
            return true;
        }

        public void SetEnterFunction()
        {
            IsBusy = true;
            InfoMessage = null;
            OpenInfoBar = false;
            InfoBarType = InfoBarType.Success;
            ActionButtonText = null;
            ActionButtonCommand = null;
        }

        public void SetExitFunction()
        {
            IsBusy = false;
            OpenInfoBar = false;
            InfoMessage = null;
            InfoBarType = InfoBarType.Success;
            ActionButtonText = null;
            ActionButtonCommand = null;
        }

        public void SetExitFunction(string message, InfoBarType severity, string? actionText = null, System.Windows.Input.ICommand? actionCommand = null)
        {
            IsBusy = false;
            InfoBarType = severity;
            InfoMessage = message;
            OpenInfoBar = true;
            ActionButtonText = actionText;
            ActionButtonCommand = actionCommand;
        }

        protected void SetExitBusy(string message_error)
        {
            InfoBarType = InfoBarType.Warning;
            InfoMessage = $"{_loc.Get(message_error)}: {_loc.Get(ResourceKeys.Common.ReasonBusy)}.";
            OpenInfoBar = true;
            ActionButtonText = null;
            ActionButtonCommand = null;
        }

        public static string FormatValidationErrors(IReadOnlyList<string> errors)
        {
            if (errors.Count == 0)
                return string.Empty;

            if (errors.Count == 1)
                return errors[0].TrimStart('•', ' ');

            return string.Join(
                Environment.NewLine,
                errors.Select(e => $"• {e.TrimStart('•', ' ')}"));
        }

    }

    public partial class SessionsBaseViewModel(ISessionRepository sessionRepository, IClientRepository clientRepository, IServiceRepository serviceRepository, IStringLocalizer stringLocalizer, IUserProfileService userProfileService) :
        BaseViewModel(stringLocalizer, userProfileService)
    {
        readonly IClientRepository _clientRepository = clientRepository;
        readonly IServiceRepository _serviceRepository = serviceRepository;
        protected readonly ISessionRepository _sessionRepository = sessionRepository;
        public ObservableCollection<ClientOption> Clients { get; } = [];
        public ObservableCollection<ServiceSummary> Services { get; } = [];


        public virtual async Task LoadAsync()
        {
            var clientItems = await _clientRepository.GetClientOptionsAsync();

            Clients.Clear();
            foreach (var s in clientItems) Clients.Add(s);

            var serviceItems = await _serviceRepository.GetServicesAsync();

            Services.Clear();
            foreach (var s in serviceItems) Services.Add(s);
        }

        public (ServiceSummary value, int index) GetService(Guid id)
        {
            var service = Services.FirstOrDefault(s => s.Id == id);
            if (service is null)
            {
                SetExitFunction();
                throw new InvalidDataException($"{_loc.Get(ResourceKeys.Common.ServiceNotLoaded, id.ToString())}.");
            }
            return (service, Services.IndexOf(service));
        }

        public virtual async Task<IEnumerable<SpecificationOption>> GetSpecificationOptionsAsync(List<Guid> clientsIds) => [];

        public virtual async Task AddSessionsAsync(IEnumerable<SessionViewModel> sessions)
        {
            if (!SetEnterFunction(ResourceKeys.Sessions.AddError)) return;

            var list = sessions.ToList();
            if (list.Count == 0)
            {
                SetExitFunction();
                return;
            }

            try
            {
                await _sessionRepository.AddSessionsAsync(list.Select(s => s.GetSession()));

                var message = list.Count == 1
                    ? $"{_loc.Get(ResourceKeys.Sessions.AddSuccess, list[0].Name)}."
                    : $"{_loc.Get(ResourceKeys.Sessions.AddMultipleSuccess, list.Count, list[0].Name)}.";

                SetExitFunction(message, InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        public virtual async Task UpdateSessionAsync(SessionViewModel l)
        { }

        public virtual async Task AddSpecificationAsync(SpecificationViewModel s)
        { }
        public virtual async Task UpdateSpecificationAsync(SpecificationViewModel s)
        { }
    }
}
