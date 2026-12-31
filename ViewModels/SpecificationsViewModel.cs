using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Models;
using Repository;
using System.Collections.ObjectModel;
using ViewModels;

namespace Apolo.ViewModels
{
    public partial class SpecificationsViewModel : SessionsBaseViewModel
    {
        readonly ISpecificationRepository _specificationRepository;

        public ObservableCollection<SpecificationViewModel> Specifications { get; } = [];
        public int ItemCount => Specifications.Count;

        public SpecificationsViewModel(
            ISpecificationRepository specificationRepository,
            IClientRepository clientRepository,
            IServiceRepository serviceRepository,
            ISessionRepository sessionRepository,
            IUserProfileService userProfileService,
            IStringLocalizer stringLocalizer)
            : base(sessionRepository, clientRepository, serviceRepository, stringLocalizer, userProfileService)
        {
            _specificationRepository = specificationRepository;
            Specifications.CollectionChanged += (_, _) => OnPropertyChanged(nameof(ItemCount));
        }


        public SpecificationViewModel GetSpecification(Guid id)
        {
            var spec = Specifications.FirstOrDefault(s => s.Id == id);
            if (spec is null)
            {
                SetExitFunction();
                throw new InvalidDataException($"{_loc.Get(ResourceKeys.Common.SpecificationNotLoaded, id.ToString())}.");
            }
            return spec;
        }

        public override async Task LoadAsync()
        {
            if (!SetEnterFunction(ResourceKeys.Specifications.LoadError)) return;

            await base.LoadAsync();

            var items = await _specificationRepository.GetSpecificationsAsync();

            Specifications.Clear();
            foreach (var item in items) Specifications.Add(new SpecificationViewModel(item, Profile));

            SetExitFunction();
        }

        public async Task RefreshSpecifications()
        {
            if (!SetEnterFunction(ResourceKeys.Specifications.RefreshError)) return;

            var items = await _specificationRepository.GetSpecificationsAsync();

            Specifications.Clear();
            foreach (var item in items) Specifications.Add(new SpecificationViewModel(item, Profile));

            SetExitFunction();
        }


        override public async Task AddSpecificationAsync(SpecificationViewModel s)
        {
            if (!SetEnterFunction(ResourceKeys.Specifications.AddSpecError)) return;

            try
            {
                await _specificationRepository.AddSpecificationAsync(s.GetSpec());

                Specifications.Insert(0, s);

                SetExitFunction($"{_loc.Get(ResourceKeys.Specifications.AddSpecSuccess, s.Name, s.ClientName)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        [RelayCommand]
        public async Task DeleteSpecificationAsync(Guid id)
        {
            if (!SetEnterFunction(ResourceKeys.Specifications.DeleteError)) return;

            var value = GetSpecification(id);

            try
            {
                await _specificationRepository.DeleteAsync(id);

                Specifications.Remove(value);
                SetExitFunction($"{_loc.Get(ResourceKeys.Specifications.DeleteSuccess, value.Name, value.ClientName)}.",
                    InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }


        override public async Task UpdateSpecificationAsync(SpecificationViewModel s)
        {
            if (!SetEnterFunction(ResourceKeys.Specifications.EditError)) return;

            var spec = GetSpecification(s.Id);

            try
            {
                await _specificationRepository.UpdateAsync(s.GetSpec());

                if (!ReferenceEquals(spec, s))
                    spec.UpdateFrom(s);

                SetExitFunction($"{_loc.Get(ResourceKeys.Specifications.EditSuccess, s.Name, s.ClientName)}.",
                    InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        public override async Task AddSessionsAsync(IEnumerable<SessionViewModel> sessions)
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

                var items = await _specificationRepository.GetSpecificationsAsync();
                Specifications.Clear();
                foreach (var item in items) Specifications.Add(new SpecificationViewModel(item, Profile));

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

        public async Task CreateSessionFromSpecificationAsync(SpecificationViewModel s, DateOnly date, string? notes)
        {
            if (!SetEnterFunction(ResourceKeys.Specifications.CreateSessionError)) return;

            try
            {
                await _sessionRepository.AddSessionsAsync([s.GetSession(date, notes)]);

                await _specificationRepository.IncrementUsageAsync(s.Id);

                SetExitFunction($"{_loc.Get(ResourceKeys.Specifications.CreateSessionSuccess, s.ServiceName, s.ClientName)}.",
                    InfoBarType.Success); 
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }
    }
}
