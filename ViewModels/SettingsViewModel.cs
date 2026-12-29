using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Models;
using Repository;
using Serilog;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text;
using ViewModels;

namespace Apolo.ViewModels
{
    

    public partial class SettingsViewModel : BaseViewModel
    {
        readonly IGeneralRepository _repository;
        readonly CSV.IReader _CSVReader;
        readonly CSV.IWriter _CSVWriter;
        readonly ILanguageService _languageService;

        public ObservableCollection<LanguageOption> Languages { get; } =
        [
            new LanguageOption { DisplayName = "System Default / Idioma del Sistema", Code = "" },
            new LanguageOption { DisplayName = "English", Code = "en-US" },
            new LanguageOption { DisplayName = "Español", Code = "es-ES" }
        ];

        [ObservableProperty] private LanguageOption _selectedLenguage;

        public ObservableCollection<PriceRoundingOption> PriceRoundings { get; } = [];

        [ObservableProperty] private PriceRoundingOption _selectedPriceRounding;
        [ObservableProperty] private string _priceRoundingExample = string.Empty;

        public ObservableCollection<CurrencyOption> Currencies { get; } = [.. CurrencyHelper.SupportedCurrencies];

        [ObservableProperty] private CurrencyOption _selectedCurrency;


        public SettingsViewModel(IGeneralRepository repository, IUserProfileService userProfile,
            CSV.IReader CSVReader, CSV.IWriter CSVWriter, ILanguageService languageService, 
            IStringLocalizer stringLocalizer)
            : base(stringLocalizer, userProfile)
        {
            _repository = repository;
            _CSVReader = CSVReader;
            _CSVWriter = CSVWriter;
            _languageService = languageService;

            // Match the stored profile language string to our dropdown items
            SelectedLenguage = Languages.FirstOrDefault(l => l.Code == Profile.Language) ?? Languages.First();

            PopulatePriceRoundings();
            SelectedPriceRounding = PriceRoundings.FirstOrDefault(r => Math.Abs(r.Value - Profile.PriceRounding) < 0.001m)
                ?? PriceRoundings.FirstOrDefault(r => Math.Abs(r.Value - 0.50m) < 0.001m)
                ?? PriceRoundings.First();
            SelectedCurrency = Currencies.FirstOrDefault(c => c.Code == CurrencyHelper.NormalizeCode(Profile.Currency))
                ?? Currencies.First();
            UpdatePriceRoundingExample();
        }

        partial void OnSelectedPriceRoundingChanged(PriceRoundingOption value)
        {
            UpdatePriceRoundingExample();
        }

        partial void OnSelectedCurrencyChanged(CurrencyOption value)
        {
            UpdatePriceRoundingExample();
        }

        private void UpdatePriceRoundingExample()
        {
            const decimal sample = 23.37m;
            decimal step = SelectedPriceRounding?.Value ?? 0.5m;
            decimal rounded = Session.RoundPrice(sample, step);
            string currencyCode = SelectedCurrency?.Code ?? Profile.Currency;
            string sampleFormatted = CurrencyHelper.Format(sample, currencyCode);
            string roundedFormatted = CurrencyHelper.Format(rounded, currencyCode);
            PriceRoundingExample = _loc.Get(ResourceKeys.Settings.PriceRoundingExample, sampleFormatted, roundedFormatted);
        }

        private void PopulatePriceRoundings()
        {
            PriceRoundings.Clear();
            PriceRoundings.Add(new PriceRoundingOption { DisplayName = _loc.Get(ResourceKeys.Settings.PriceRoundingDisabled), Value = 0 });
            PriceRoundings.Add(new PriceRoundingOption { DisplayName = "0.05", Value = 0.05m });
            PriceRoundings.Add(new PriceRoundingOption { DisplayName = "0.10", Value = 0.10m });
            PriceRoundings.Add(new PriceRoundingOption { DisplayName = "0.25", Value = 0.25m });
            PriceRoundings.Add(new PriceRoundingOption { DisplayName = "0.50", Value = 0.50m });
            PriceRoundings.Add(new PriceRoundingOption { DisplayName = "1.00", Value = 1.00m });
        }

        [RelayCommand]
        public void AddPolicyItem()
        {
            Profile.ProposalCancellationPolicyItems.Add(new SectionItem());
        }

        [RelayCommand]
        public void RemovePolicyItem(SectionItem item)
        {
            if (item != null)
            {
                Profile.ProposalCancellationPolicyItems.Remove(item);
            }
        }

        public bool DeveloperMode => Profile.DeveloperMode;

        [RelayCommand]
        public async Task SaveProfileAsync()
        {
            if (!SetEnterFunction(ResourceKeys.Settings.SaveSettingsError)) return;

            Profile.Language = SelectedLenguage.Code;
            Profile.PriceRounding = SelectedPriceRounding?.Value ?? 0.5m;
            Profile.Currency = SelectedCurrency?.Code ?? CurrencyHelper.DefaultCurrencyCode;
            Profile.UnpaidNotificationMonths = Math.Max(0, Profile.UnpaidNotificationMonths);

            await _userProfileService.SaveAsync(Profile.Export());

            _languageService.ApplyLanguage(Profile.Language);

            var currentValue = SelectedPriceRounding?.Value ?? Profile.PriceRounding;
            PopulatePriceRoundings();
            SelectedPriceRounding = PriceRoundings.FirstOrDefault(r => Math.Abs(r.Value - currentValue) < 0.001m)
                ?? PriceRoundings.First();
            UpdatePriceRoundingExample();

            SetExitFunction($"{_loc.Get(ResourceKeys.Settings.SaveSettingsSuccess)}.", InfoBarType.Success);
        }

        [RelayCommand]
        public async Task DeleteProfileAsync()
        {
            if (!SetEnterFunction(ResourceKeys.Settings.DeleteSettingsError)) return;

            Profile = new UserSetting();
            SelectedLenguage = Languages.FirstOrDefault(l => l.Code == Profile.Language) ?? Languages.First();
            SelectedPriceRounding = PriceRoundings.FirstOrDefault(r => Math.Abs(r.Value - Profile.PriceRounding) < 0.001m)
                ?? PriceRoundings.FirstOrDefault(r => Math.Abs(r.Value - 0.50m) < 0.001m)
                ?? PriceRoundings.First();
            SelectedCurrency = Currencies.FirstOrDefault(c => c.Code == CurrencyHelper.NormalizeCode(Profile.Currency))
                ?? Currencies.First();
            UpdatePriceRoundingExample();

            await _userProfileService.SaveAsync(Profile.Export());

            SetExitFunction($"{_loc.Get(ResourceKeys.Settings.DeleteSettingsSuccess)}.", InfoBarType.Success);
        }

        public override async Task RefreshProfileAsync()
        {
            await base.RefreshProfileAsync();
            SelectedLenguage = Languages.FirstOrDefault(l => l.Code == Profile.Language) ?? Languages.First();
            SelectedPriceRounding = PriceRoundings.FirstOrDefault(r => Math.Abs(r.Value - Profile.PriceRounding) < 0.001m)
                ?? PriceRoundings.FirstOrDefault(r => Math.Abs(r.Value - 0.50m) < 0.001m)
                ?? PriceRoundings.First();
            SelectedCurrency = Currencies.FirstOrDefault(c => c.Code == CurrencyHelper.NormalizeCode(Profile.Currency))
                ?? Currencies.First();
            UpdatePriceRoundingExample();
        }

        public async Task AddDummyData()
        {
            if (!SetEnterFunction(ResourceKeys.Settings.DeleteDatabaseError)) return;

            DummyData data = new();

            await _repository.ImportAllDataAsync(data.Services, data.Payers, data.Clients, data.Specifications, data.Sessions, data.Bills);
            await _repository.ImportArchiveAsync(data.ArchivePayers, data.ArchiveClients, data.ArchiveSessions, data.ArchiveBills);

            SetExitFunction($"{_loc.Get(ResourceKeys.Settings.AddDummyDataSuccess)}.", InfoBarType.Success);
        }

        public async Task ClearDatabaseAsync()
        {
            if (!SetEnterFunction(ResourceKeys.Settings.DeleteDatabaseError)) return;

            await _repository.ClearDatabaseAsync();

            SetExitFunction($"{_loc.Get(ResourceKeys.Settings.DeleteDatabaseSuccess)}.", InfoBarType.Success);
        }

        public async Task ClearArchiveAsync()
        {
            if (!SetEnterFunction(ResourceKeys.Settings.DeleteArchiveError)) return;

            await _repository.ClearArchiveAsync();

            SetExitFunction($"{_loc.Get(ResourceKeys.Settings.DeleteArchiveSuccess)}.", InfoBarType.Success);
        }

        public async Task<string> GenerateExportSummary(string folderPath,
            int serviceCount, int payerCount,
            int clientCount, int specificationCount,
            int sessionCount, int invoiceCount)
        {
            // 1. Create a descriptive filename with a timestamp
            string fileName = $"Summary_{DateTime.Now:yyyyMMdd_HHmm}.txt";
            string fullPath = Path.Combine(folderPath, fileName);

            // 2. Build the content using a StringBuilder
            StringBuilder sb = new();
            sb.AppendLine("===========================================");
            sb.AppendLine($"       APOLO APP - {_loc.Get(ResourceKeys.Settings.ExportHeader)}          ");
            sb.AppendLine("===========================================");
            sb.AppendLine($"{_loc.Get(ResourceKeys.Settings.ExportDate)}: {DateTime.Now:f}");
            sb.AppendLine();
            sb.AppendLine($"{_loc.Get(ResourceKeys.Settings.ExportResults)}:");
            sb.AppendLine($"- {_loc.Get(ResourceKeys.Settings.ExportServices)}: {serviceCount}");
            sb.AppendLine($"- {_loc.Get(ResourceKeys.Settings.ExportPayers)}: {payerCount}");
            sb.AppendLine($"- {_loc.Get(ResourceKeys.Settings.ExportClients)}: {clientCount}");
            sb.AppendLine($"- {_loc.Get(ResourceKeys.Settings.ExportSpecifications)}: {specificationCount}");
            sb.AppendLine($"- {_loc.Get(ResourceKeys.Settings.ExportSessions)}: {sessionCount}");
            sb.AppendLine($"- {_loc.Get(ResourceKeys.Settings.ExportInvoices)}: {invoiceCount}");
            sb.AppendLine();
            sb.AppendLine("===========================================");

            // 3. Write the file
            await File.WriteAllTextAsync(fullPath, sb.ToString());

            return fullPath;
        }

        public async Task ImportDatabaseFromCSV(string file)
        {
            if (!SetEnterFunction(ResourceKeys.Settings.ImportDatabaseError)) return;

            if (string.IsNullOrWhiteSpace(file))
            {
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ImportDatabaseError)}: {_loc.Get(ResourceKeys.Settings.NoFileReason)}.", InfoBarType.Warning);
                return;
            }

            var root = Path.GetDirectoryName(file);
            if (!Directory.Exists(root))
            {
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ImportDatabaseError)}: {_loc.Get(ResourceKeys.Settings.NoDirectoryReason, root ?? string.Empty)}.", InfoBarType.Error);
                return;
            }

            try
            {
                var watch = Stopwatch.StartNew();

                await Task.Run(async () => await _CSVReader.ReadCSV(file, isArchive: false));

                // Insert data into database
                await _repository.ImportAllDataAsync(
                    _CSVReader.Services,
                    _CSVReader.Payers,
                    _CSVReader.Clients,
                    _CSVReader.Specifications,
                    _CSVReader.Sessions,
                    _CSVReader.Bills);

                string path = await GenerateExportSummary(root,
                    _CSVReader.Services.Count,
                    _CSVReader.Payers.Count,
                    _CSVReader.Clients.Count,
                    _CSVReader.Specifications.Count,
                    _CSVReader.Sessions.Count,
                    _CSVReader.Bills.Count);

                watch.Stop();
                TimeSpan ts = watch.Elapsed;
                string elapsedTime = string.Format("{0:00}:{1:00}:{2:00}",
                    ts.Hours, ts.Minutes, ts.Seconds);

                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ImportDatabaseSuccess, elapsedTime, path)}.", InfoBarType.Success);
            }
            catch (IOException ex)
            {
                Log.Warning(ex, "Failed to import from CSV due to file lock.");
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ImportDatabaseError)}:{_loc.Get(ResourceKeys.Settings.CSVUsedReason)}.", InfoBarType.Error);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "An unexpected error occurred during CSV import.");
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ImportDatabaseError)}: {ex.Message}", InfoBarType.Error);
            }

        }

        public async Task ImportArchiveFromCSV(string file)
        {
            if (!SetEnterFunction(ResourceKeys.Settings.ImportArchiveError)) return;

            if (string.IsNullOrWhiteSpace(file))
            {
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ImportArchiveError)}: {_loc.Get(ResourceKeys.Settings.NoFileReason)}.", InfoBarType.Warning);
                return;
            }

            var root = Path.GetDirectoryName(file);
            if (!Directory.Exists(root))
            {
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ImportArchiveError)}: {_loc.Get(ResourceKeys.Settings.NoDirectoryReason, root ?? string.Empty)}.", InfoBarType.Error);
                return;
            }

            try
            {

                var watch = Stopwatch.StartNew();

                await Task.Run(async () => await _CSVReader.ReadCSV(file, isArchive: true));

                // Insert data into database
                await _repository.ImportArchiveAsync(
                    _CSVReader.Payers,
                    _CSVReader.Clients,
                    _CSVReader.Sessions,
                    _CSVReader.Bills);

                string path = await GenerateExportSummary(root,
                    _CSVReader.Services.Count,
                    _CSVReader.Payers.Count,
                    _CSVReader.Clients.Count,
                    _CSVReader.Specifications.Count,
                    _CSVReader.Sessions.Count,
                    _CSVReader.Bills.Count);

                watch.Stop();
                TimeSpan ts = watch.Elapsed;
                string elapsedTime = String.Format("{0:00}:{1:00}:{2:00}",
                    ts.Hours, ts.Minutes, ts.Seconds);

                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ImportArchiveSuccess, elapsedTime, path)}.", InfoBarType.Success);
            }
            catch (IOException ex)
            {
                Log.Warning(ex, "Failed to import from CSV due to file lock.");
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ImportArchiveError)}:{_loc.Get(ResourceKeys.Settings.CSVUsedReason)}.", InfoBarType.Error);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "An unexpected error occurred during CSV import.");
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ImportArchiveError)}: {ex.Message}", InfoBarType.Error);
            }
        }

        public async Task ExportArchiveToCSV(string installedPath)
        {
            if (!SetEnterFunction(ResourceKeys.Settings.ExportDatabaseError)) return;

            if (!Directory.Exists(Profile.BackupFolder))
            {
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ExportDatabaseError)}: {_loc.Get(ResourceKeys.Settings.BackupFolderReason)}.", InfoBarType.Warning);
                return;
            }

            try
            {
                var watch = Stopwatch.StartNew();

                string templatePath = Path.Combine(installedPath, "Assets", "CSV", "Template.xlsx");

                var data = await _repository.ExportArchiveAsync();
                _CSVWriter.WriteCSV(Profile.BackupFolder, in data, archive: true);

                watch.Stop();
                TimeSpan ts = watch.Elapsed;
                string elapsedTime = string.Format("{0:00}:{1:00}:{2:00}",
                    ts.Hours, ts.Minutes, ts.Seconds);

                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ExportDatabaseSuccess, elapsedTime, Profile.BackupFolder)}.", InfoBarType.Success);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "An unexpected error occurred during CSV export.");
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ExportDatabaseError)}: {ex.Message}", InfoBarType.Error);
            }
        }

        public async Task ExportDatabaseToCSV()
        {
            if (!SetEnterFunction(ResourceKeys.Settings.ExportArchiveError)) return;

            if (!Directory.Exists(Profile.BackupFolder))
            {
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ExportArchiveError)}: {_loc.Get(ResourceKeys.Settings.BackupFolderReason)}.", InfoBarType.Warning);
                return;
            }

            try
            {
                var watch = Stopwatch.StartNew();

                var data = await _repository.GetAllDataAsync();
                _CSVWriter.WriteCSV(Profile.BackupFolder, in data);

                watch.Stop();
                TimeSpan ts = watch.Elapsed;
                string elapsedTime = string.Format("{0:00}:{1:00}:{2:00}",
                    ts.Hours, ts.Minutes, ts.Seconds);

                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ExportArchiveSuccess, elapsedTime, Profile.BackupFolder)}.", InfoBarType.Success);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "An unexpected error occurred during CSV export.");
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ExportArchiveError)}: {ex.Message}", InfoBarType.Error);
            }

        }

        public async Task<List<PayerActivityInfo>> GetPayersActivity() => await _repository.GetPayersWithActivityAsync();

        public async Task<List<PayerOption>> GetPayersFromArchive() => await _repository.GetPayersFromArchiveAsync();

        public async Task ArchiveOldData(List<Guid> payersIds)
        {
            if (!SetEnterFunction(ResourceKeys.Settings.ArchiveError)) return;

            if (payersIds.Count == 0)
            {
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ArchiveError)}: {_loc.Get(ResourceKeys.Settings.PayerSelectionReason)}.", InfoBarType.Info);
                return;
            }

            try
            {
                await _repository.ArchiveOldDataAsync(payersIds);
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.ArchiveSuccess)}.", InfoBarType.Success);
            }
            catch (Exception ex) 
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        public async Task RetrieveDataFromArchive(List<Guid> payersIds)
        {
            if (!SetEnterFunction(ResourceKeys.Settings.RetrieveArchiveError)) return;

            if (payersIds.Count == 0)
            {
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.RetrieveArchiveError)}: {_loc.Get(ResourceKeys.Settings.PayerSelectionReason)}.", InfoBarType.Info);
                return;
            }

            try
            {
                await _repository.RetrieveDataFromArchiveAsync(payersIds);
                SetExitFunction($"{_loc.Get(ResourceKeys.Settings.RetrieveArchiveSuccess)}.", InfoBarType.Success);
            }
            catch (Exception ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }
    }
}
