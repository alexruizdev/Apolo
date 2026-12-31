using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Models;
using Repository;
using System.Collections.ObjectModel;
using ViewModels;

namespace Apolo.ViewModels
{
    public partial class SessionsViewModel : SessionsBaseViewModel
    {
        readonly ISpecificationRepository _specificationRepository;

        public ObservableCollection<SessionViewModel> Sessions { get; } = [];
        public int ItemCount => Sessions.Count;

        // Filter
        [ObservableProperty] private string _filterClientName = string.Empty;
        [ObservableProperty] private string _filterPayerName = string.Empty;
        [ObservableProperty] private int _selectedPaymentStatusIndex = 0; // 0 = All, 1 = Paid, 2 = Unpaid
        [ObservableProperty] private DateTimeOffset? _filterStartDate;
        [ObservableProperty] private DateTimeOffset? _filterEndDate;
        [ObservableProperty] private bool _areFiltersActive;
        [ObservableProperty] private bool _isFilterPanelOpen;
        public bool CheckFilters =>
            !string.IsNullOrWhiteSpace(FilterClientName) ||
            !string.IsNullOrWhiteSpace(FilterPayerName) ||
            SelectedPaymentStatusIndex != 0 ||
            FilterStartDate.HasValue ||
            FilterEndDate.HasValue;

        public SessionsViewModel(ISessionRepository sessionRepository, IClientRepository clientRepository, 
            IServiceRepository serviceRepository, ISpecificationRepository specificationRepository, IUserProfileService userProfile,
            IStringLocalizer stringLocalizer)
            : base(sessionRepository, clientRepository, serviceRepository, stringLocalizer, userProfile)
        {
            _specificationRepository = specificationRepository;
            FilterStartDate = DateTimeOffset.Now.AddMonths(-2);
            Sessions.CollectionChanged += (_, _) => OnPropertyChanged(nameof(ItemCount));
        }

        [RelayCommand]
        public override async Task LoadAsync()
        {
            if (!SetEnterFunction(ResourceKeys.Sessions.LoadError)) return;

            await base.LoadAsync();

            // Filters

            // 1. Map ComboBox Index (0=All, 1=Paid, 2=Unpaid) to nullable bool
            bool? repoIsPaid = SelectedPaymentStatusIndex switch
            {
                1 => true,
                2 => false,
                _ => null
            };

            // 2. Map DateTimeOffset? from WinUI DatePickers to EF-friendly DateOnly?
            DateOnly? repoStartDate = FilterStartDate.HasValue
                ? DateOnly.FromDateTime(FilterStartDate.Value.DateTime)
                : null;

            DateOnly? repoEndDate = FilterEndDate.HasValue
                ? DateOnly.FromDateTime(FilterEndDate.Value.DateTime)
                : null;

            var items = await _sessionRepository.GetSessionsAsync(
                FilterClientName,
                FilterPayerName,
                repoIsPaid,
                repoStartDate,
                repoEndDate);

            Sessions.Clear();
            foreach (var item in items) Sessions.Add(new SessionViewModel(item));

            AreFiltersActive = CheckFilters;

            SetExitFunction();
        }

        public SessionViewModel GetSession(Guid id) 
        {
            var session = Sessions.FirstOrDefault(l => l.Id == id);
            if (session is null)
            {
                SetExitFunction();
                throw new InvalidDataException(_loc.Get(ResourceKeys.Common.SessionNotLoaded));
            }
            return session;
        }

        public async Task ChangePayment(Guid id)
        {
            if (!SetEnterFunction(ResourceKeys.Common.ChangePaymentError)) return;

            var item = GetSession(id);
            try
            {
                await _sessionRepository.UpdateSessionsPayment([id], !item.IsPaid);
                item.ChangePayment();

                if (item.IsPaid)
                    SetExitFunction($"{_loc.Get(ResourceKeys.Common.MarkPaid, item.Name)}.", InfoBarType.Success);
                else
                    SetExitFunction($"{_loc.Get(ResourceKeys.Common.MarkUnpaid, item.Name)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        public async Task DeleteSessionAsync(Guid id)
        {
            if (!SetEnterFunction(ResourceKeys.Sessions.DeleteError)) return;
            var oldItem = GetSession(id);

            var errors = oldItem.IsDeletable(_loc);
            if (errors.Count != 0)
            {
                SetExitFunction(string.Join(Environment.NewLine, errors), InfoBarType.Error);
                return;
            }

            try
            {
                await _sessionRepository.DeleteAsync(id);
                Sessions.Remove(oldItem);
                SetExitFunction($"{_loc.Get(ResourceKeys.Sessions.DeleteSuccess, oldItem.Name, oldItem.ClientName)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        public override async Task AddSessionsAsync(IEnumerable<SessionViewModel> sessions)
        {
            var list = sessions.ToList();
            await base.AddSessionsAsync(list);

            // Add to UI with newest dates at the top
            if (InfoBarType == InfoBarType.Success)
            {
                foreach (var session in list.OrderBy(s => s.Date))
                {
                    Sessions.Insert(0, session);
                }
            }
        }

        public override async Task UpdateSessionAsync(SessionViewModel l)
        {
            if (!SetEnterFunction(ResourceKeys.Sessions.EditError)) return;

            var session = GetSession(l.Id);

            // Check if session can be edit
            var errors = l.IsEditable(_loc);
            if (errors.Count != 0)
            {
                SetExitFunction(string.Join(Environment.NewLine, errors), InfoBarType.Warning);
                return;
            }

            try
            {
                await _sessionRepository.UpdateSession(l.GetSession());

                if (!ReferenceEquals(session, l))
                    session.UpdateFrom(l);

                SetExitFunction($"{_loc.Get(ResourceKeys.Sessions.EditSuccess, l.Name)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        public override async Task<IEnumerable<SpecificationOption>> GetSpecificationOptionsAsync(List<Guid> clientsIds)
        {
            return await _specificationRepository.GetSpecificationsForClientAsync(clientsIds);
        }

        [RelayCommand]
        public async Task ClearFiltersAsync()
        {
            if (!SetEnterFunction(ResourceKeys.Sessions.ClearFiltersError)) return;

            FilterClientName = string.Empty;
            FilterPayerName = string.Empty;
            SelectedPaymentStatusIndex = 0;
            FilterStartDate = null;
            FilterEndDate = null;

            SetExitFunction();

            await LoadAsync();
        }
    }
}
