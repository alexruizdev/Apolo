using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Models;
using Repository;
using System.Collections.ObjectModel;
using ViewModels;

namespace Apolo.ViewModels
{
    public partial class ClientsViewModel : BaseViewModel
    {
        readonly IClientRepository _clientRepository;
        readonly IPayerRepository _payerRepository;

        public ObservableCollection<ClientViewModel> Clients { get; } = [];
        public ObservableCollection<PayerOption> Payers { get; } = [];
        public int ItemCount => Clients.Count;

        public ClientsViewModel(IClientRepository clientRepository, IPayerRepository payerRepository, IStringLocalizer stringLocalizer, IUserProfileService userProfileService)
            : base(stringLocalizer, userProfileService)
        {
            _clientRepository = clientRepository;
            _payerRepository = payerRepository;
            Clients.CollectionChanged += (_, _) => OnPropertyChanged(nameof(ItemCount));
        }

        public (ClientViewModel value, int index) GetClient(Guid id)
        {
            var client = Clients.FirstOrDefault(s => s.Id == id);
            if (client is null)
            {
                SetExitFunction();
                throw new InvalidDataException("Client not loaded.");
            }
            return (client, Clients.IndexOf(client));
        }

        [RelayCommand]
        public async Task LoadAsync()
        {
            if (!SetEnterFunction(ResourceKeys.Clients.LoadError)) return;

            // Payer options
            var payerItems = await _payerRepository.GetPayerOptionsAsync();

            Payers.Clear();
            foreach (var p in payerItems) Payers.Add(p);

            // Clients
            var clientItems = await _clientRepository.GetSudentsAsync();
            Clients.Clear();
            foreach (var s in clientItems) Clients.Add(new ClientViewModel(s));

            SetExitFunction();
        }

        public async Task AddClientAsync(ClientViewModel s)
        {
            if (!SetEnterFunction(ResourceKeys.Clients.AddError)) return;

            var errors = s.Validate(_loc);
            if (errors.Count > 0)
            {
                SetExitFunction(string.Join(Environment.NewLine, errors), InfoBarType.Warning);
                return;
            }

            s.TrimFields();

            try
            {
                string additionalMessage = string.Empty;
                // Create a payer if not selected
                if (s.PayerId == Guid.Empty)
                {
                    var payer = new Payer
                    {
                        FirstName = s.FirstName,
                        LastName = s.LastName
                    };

                    await _payerRepository.AddAsync(payer);
                    Payers.Add(Helper.ConvertToPayerOption(payer));
                    s.PayerId = payer.Id;
                    additionalMessage = $" {_loc.Get(ResourceKeys.Clients.AddExtra)}.";
                }

                // Create client
                var entity = s.ToEntity();
                await _clientRepository.AddAsync(entity);

                s.Id = entity.Id;
                s.PayerName = Payers.First(p => p.Id == s.PayerId).FullName;
                Clients.Add(s);
                SetExitFunction($"{_loc.Get(ResourceKeys.Clients.AddSuccess, entity.FullName)}.{additionalMessage}", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        [RelayCommand]
        public async Task DeleteClientAsync(Guid id)
        {
            if (!SetEnterFunction(ResourceKeys.Clients.DeleteError)) return;

            var (oldClient, _) = GetClient(id);

            try
            {
                await _clientRepository.DeleteAsync(id);

                Clients.Remove(oldClient);
                SetExitFunction($"{_loc.Get(ResourceKeys.Clients.DeleteSuccess, oldClient.Name)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        public async Task UpdateClientAsync(ClientViewModel s)
        {
            if (!SetEnterFunction(ResourceKeys.Clients.EditError)) return;

            var errors = s.Validate(_loc, isEditMode: true);
            if (errors.Count > 0)
            {
                SetExitFunction(string.Join(Environment.NewLine, errors), InfoBarType.Warning);
                return;
            }

            s.TrimFields();
            var (oldClient, _) = GetClient(s.Id);
            var oldName = oldClient.Name;

            try
            {
                await _clientRepository.UpdateAsync(s.Id, s.PayerId, s.FirstName, s.LastName);

                s.PayerName = Payers.First(p => p.Id == s.PayerId).FullName;
                oldClient.UpdateFrom(s);
                SetExitFunction($"{_loc.Get(ResourceKeys.Clients.EditSuccess, oldName)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }
    }
}
