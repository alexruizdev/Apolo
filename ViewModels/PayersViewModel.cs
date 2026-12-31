using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Models;
using Repository;
using System.Collections.ObjectModel;
using ViewModels;

namespace Apolo.ViewModels
{
    public partial class PayersViewModel : BaseViewModel
    {
        readonly IPayerRepository _payerRepository;

        public ObservableCollection<PayerViewModel> Payers { get; } = [];
        public int ItemCount => Payers.Count;

        public PayersViewModel(IPayerRepository payerRepository, IStringLocalizer stringLocalizer, IUserProfileService userProfileService)
            : base(stringLocalizer, userProfileService)
        {
            _payerRepository = payerRepository;
            Payers.CollectionChanged += (_, _) => OnPropertyChanged(nameof(ItemCount));
        }

        public (PayerViewModel payer, int index) GetPayer(Guid id)
        {
            var payer = Payers.FirstOrDefault(s => s.Id == id);
            if (payer is null)
            {
                SetExitFunction();
                throw new InvalidDataException($"{_loc.Get(ResourceKeys.Common.PayerNotLoaded, id.ToString())}.");
            }
            return (payer, Payers.IndexOf(payer));
        }

        [RelayCommand]
        public async Task LoadAsync()
        {
            if (!SetEnterFunction(ResourceKeys.Payers.LoadError)) return;

            var items = await _payerRepository.GetPayersAsync();
            Payers.Clear();
            foreach (var item in items) Payers.Add(new PayerViewModel(item));
            SetExitFunction();
        }

        public async Task AddPayerAsync(PayerViewModel p)
        {
            if (!SetEnterFunction(ResourceKeys.Payers.AddError)) return;

            var errors = p.Validate(_loc);
            if (errors.Count > 0)
            {
                SetExitFunction(string.Join(Environment.NewLine, errors), InfoBarType.Warning);
                return;
            }

            p.TrimFields();
            var payer = p.ToEntity();

            try
            {
                await _payerRepository.AddAsync(payer);

                // Append to UI (no unpaid items yet)
                p.Id = payer.Id;
                Payers.Add(p);
                SetExitFunction($"{_loc.Get(ResourceKeys.Payers.AddSuccess, payer.FullName)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        [RelayCommand]
        public async Task DeletePayerAsync(Guid id)
        {
            if (!SetEnterFunction(ResourceKeys.Payers.DeleteError)) return;
            var (oldPayer, _) = GetPayer(id);

            try
            {
                await _payerRepository.DeleteAsync(id);

                Payers.Remove(oldPayer);
                SetExitFunction($"{_loc.Get(ResourceKeys.Payers.DeleteSuccess, oldPayer.Name)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
            catch (InvalidOperationException ex)
            {
                SetExitFunction($"{_loc.Get(ResourceKeys.Payers.DeleteError)}: {_loc.Get(ResourceKeys.Payers.AssociatedClientReason, ex.Message)}",
                    InfoBarType.Error);
            }
        }

        public async Task UpdatePayerAsync(PayerViewModel p)
        {
            if (!SetEnterFunction(ResourceKeys.Payers.EditError)) return;

            var errors = p.Validate(_loc);
            if (errors.Count > 0)
            {
                SetExitFunction(string.Join(Environment.NewLine, errors), InfoBarType.Warning);
                return;
            }

            p.TrimFields();
            var (oldPayer, _) = GetPayer(p.Id);
            var oldName = oldPayer.Name;

            try
            {
                await _payerRepository.UpdateAsync(p.Id, p.FirstName, p.LastName, p.Address, p.Zip, p.City, p.TaxId);

                oldPayer.UpdateFrom(p);
                SetExitFunction($"{_loc.Get(ResourceKeys.Payers.EditSuccess, oldName)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }
    }
}
