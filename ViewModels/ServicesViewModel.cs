using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Models;
using Repository;
using System.Collections.ObjectModel;
using ViewModels;

namespace Apolo.ViewModels
{
    public partial class ServicesViewModel : BaseViewModel
    {
        readonly IServiceRepository _repository;

        public ObservableCollection<ServiceViewModel> Services { get; } = [];
        public int ItemCount => Services.Count;

        public ServicesViewModel(IServiceRepository serviceRepository, IStringLocalizer stringLocalizer, IUserProfileService userProfileService)
            : base(stringLocalizer, userProfileService)
        {
            _repository = serviceRepository;
            Services.CollectionChanged += (_, _) => OnPropertyChanged(nameof(ItemCount));
        }

        public (ServiceViewModel service, int index) GetService(Guid id)
        {
            var service = Services.FirstOrDefault(s => s.Id == id);
            if (service is null)
            {
                SetExitFunction();
                throw new InvalidDataException(_loc.Get(ResourceKeys.Common.ServiceNotLoaded, id.ToString()));
            }
            return (service, Services.IndexOf(service));
        }

        [RelayCommand]
        public async Task LoadAsync()
        {
            if (!SetEnterFunction(ResourceKeys.Services.LoadError)) return;

            var items = await _repository.GetServicesAsync();
            Services.Clear();
            foreach (var item in items) Services.Add(new ServiceViewModel(item));
            SetExitFunction();
        }

        public async Task AddServiceAsync(ServiceViewModel s)
        {
            if (!SetEnterFunction(ResourceKeys.Services.AddError)) return;

            var errors = s.Validate(_loc);
            if (errors.Count > 0)
            {
                SetExitFunction(string.Join(Environment.NewLine, errors), InfoBarType.Warning);
                return;
            }

            s.TrimFields();

            try
            {
                var entity = s.ToEntity();
                await _repository.AddAsync(entity);

                s.Id = entity.Id;
                Services.Add(s);
                SetExitFunction($"{_loc.Get(ResourceKeys.Services.AddSuccess, s.Name)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction($"{_loc.Get(ResourceKeys.Services.AddError)}: {_loc.Get(ResourceKeys.Services.RepeatedServiceReason, s.Name, ex.Message)}.",
                    InfoBarType.Error);
            }
        }

        [RelayCommand]
        public async Task DeleteServiceAsync(Guid id)
        {
            if (!SetEnterFunction(ResourceKeys.Services.DeleteError)) return;
            var (oldItem, _) = GetService(id);

            try
            {
                await _repository.DeleteAsync(id);

                Services.Remove(oldItem);
                SetExitFunction($"{_loc.Get(ResourceKeys.Services.DeleteSuccess, oldItem.Name)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        public async Task UpdateServiceAsync(ServiceViewModel s)
        {
            if (!SetEnterFunction(ResourceKeys.Services.EditError)) return;

            var errors = s.Validate(_loc);
            if (errors.Count > 0)
            {
                SetExitFunction(string.Join(Environment.NewLine, errors), InfoBarType.Warning);
                return;
            }

            s.TrimFields();
            var (oldItem, _) = GetService(s.Id);

            // Only check uniqueness if the name is DIFFERENT from the current one
            if (oldItem.Name.ToLower().Trim() != s.Name.ToLower().Trim())
            {
                if (Services.Any(other => other.Id != s.Id && other.Name.ToLower().Trim() == s.Name.ToLower().Trim()))
                {
                    SetExitFunction($"{_loc.Get(ResourceKeys.Services.EditError)}: {_loc.Get(ResourceKeys.Services.RepeatedServiceReason, s.Name, string.Empty)}.",
                        InfoBarType.Error);
                    return;
                }
            }

            try
            {
                await _repository.UpdateAsync(s.Id, s.Name, s.IsPricePerHour, s.Price);

                oldItem.UpdateFrom(s);
                SetExitFunction($"{_loc.Get(ResourceKeys.Services.EditSuccess, s.Name)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }
    }
}
