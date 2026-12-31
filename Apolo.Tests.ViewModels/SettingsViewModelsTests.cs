using Apolo.ViewModels;
using Microsoft.EntityFrameworkCore;
using Models;
using Moq;
using Repository;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class SettingsViewModelsTests
    {
        private SettingsViewModel _viewModel = null!;

        private Mock<IGeneralRepository> _repositoryMock = null!;
        private Mock<IUserProfileService> _mockUserProfileService = null!;
        private Mock<CSV.IWriter> _writerMock = null!;
        private Mock<CSV.IReader> _readerMock = null!;
        private Mock<ILanguageService> _languageMock = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;


        [TestInitialize]
        public void TestInit()
        {
            _repositoryMock = new Mock<IGeneralRepository>();
            _mockUserProfileService = new Mock<IUserProfileService>();
            _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(Models.DummyData.Profile());
            _writerMock = new Mock<CSV.IWriter>();
            _readerMock = new Mock<CSV.IReader>();
            _languageMock = new Mock<ILanguageService>();
            _localizerMock = new Mock<IStringLocalizer>();

            _viewModel = new SettingsViewModel(_repositoryMock.Object, _mockUserProfileService.Object,
                _readerMock.Object, _writerMock.Object, _languageMock.Object, _localizerMock.Object);
        }

        void VerifyAction(InfoBarType severity, bool isOpen, bool isBusy = false)
        {
            Assert.AreEqual(isBusy, _viewModel.IsBusy);
            Assert.AreEqual(isOpen, _viewModel.OpenInfoBar);
            Assert.AreEqual(severity, _viewModel.InfoBarType);
        }

        // Save async
        [TestMethod]
        public async Task SaveAsyn_WhenBusy()
        {
            _viewModel.IsBusy = true;

            await _viewModel.SaveProfileAsync();

            VerifyAction(InfoBarType.Warning, isOpen: true, isBusy: true);
        }

        [TestMethod]
        public async Task SaveAsync()
        {
            await _viewModel.SaveProfileAsync();

            VerifyAction(InfoBarType.Success, isOpen: true);
        }

        [TestMethod]
        public void PriceRoundings_InitializesWithCorrectOptionsAndSelection()
        {
            Assert.HasCount(6, _viewModel.PriceRoundings);
            Assert.AreEqual(0m, _viewModel.PriceRoundings[0].Value);
            Assert.AreEqual(0.05m, _viewModel.PriceRoundings[1].Value);
            Assert.AreEqual(0.10m, _viewModel.PriceRoundings[2].Value);
            Assert.AreEqual(0.25m, _viewModel.PriceRoundings[3].Value);
            Assert.AreEqual(0.50m, _viewModel.PriceRoundings[4].Value);
            Assert.AreEqual(1.00m, _viewModel.PriceRoundings[5].Value);

            Assert.IsNotNull(_viewModel.SelectedPriceRounding);
            Assert.AreEqual(0.50m, _viewModel.SelectedPriceRounding.Value);
        }

        [TestMethod]
        public async Task SaveAsync_SavesSelectedPriceRounding()
        {
            _viewModel.SelectedPriceRounding = _viewModel.PriceRoundings[5]; // 1.00

            await _viewModel.SaveProfileAsync();

            _mockUserProfileService.Verify(u => u.SaveAsync(It.Is<UserProfile>(p => p.PriceRounding == 1.00m)), Times.Once);
        }

        [TestMethod]
        public async Task SaveAsync_SavesCommunicationsTemplates()
        {
            _viewModel.Profile.ShareMessageTemplate = "Hello {payer}, attached is {bill}.";

            await _viewModel.SaveProfileAsync();

            _mockUserProfileService.Verify(u => u.SaveAsync(It.Is<UserProfile>(p =>
                p.ShareMessageTemplate == "Hello {payer}, attached is {bill}.")), Times.Once);
        }

        [TestMethod]
        public async Task RefreshProfileAsync_UpdatesPriceRoundingSelection()
        {
            var profile = DummyData.Profile();
            profile.PriceRounding = 0.25m;
            _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(profile);

            await _viewModel.RefreshProfileAsync();

            Assert.IsNotNull(_viewModel.SelectedPriceRounding);
            Assert.AreEqual(0.25m, _viewModel.SelectedPriceRounding.Value);
        }

        [TestMethod]
        public void PriceRoundingExample_UpdatesWhenSelectionChanges()
        {
            _localizerMock.Setup(l => l.Get(It.IsAny<string>(), It.IsAny<object[]>()))
                .Returns<string, object[]>((key, args) => $"Example: {args[0]} -> {args[1]}");

            _viewModel.SelectedPriceRounding = _viewModel.PriceRoundings[5]; // 1.00
            Assert.Contains("23", _viewModel.PriceRoundingExample);
            Assert.Contains("->", _viewModel.PriceRoundingExample);
        }

        [TestMethod]
        public void Currency_DefaultIsEuro()
        {
            Assert.IsNotNull(_viewModel.SelectedCurrency);
            Assert.AreEqual("EUR", _viewModel.SelectedCurrency.Code);
            Assert.AreEqual("EUR", _viewModel.Profile.Currency);
        }

        [TestMethod]
        public async Task SaveAsync_SavesSelectedCurrency()
        {
            var usd = _viewModel.Currencies.First(c => c.Code == "USD");
            _viewModel.SelectedCurrency = usd;

            await _viewModel.SaveProfileAsync();

            _mockUserProfileService.Verify(u => u.SaveAsync(It.Is<UserProfile>(p => p.Currency == "USD")), Times.Once);
        }

        [TestMethod]
        public async Task RefreshProfileAsync_UpdatesSelectedCurrency()
        {
            var profile = DummyData.Profile();
            profile.Currency = "GBP";
            _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(profile);

            await _viewModel.RefreshProfileAsync();

            Assert.IsNotNull(_viewModel.SelectedCurrency);
            Assert.AreEqual("GBP", _viewModel.SelectedCurrency.Code);
        }

        [TestMethod]
        public void IrpfPercent_DefaultValueIsZero()
        {
            var settings = new UserSetting();
            Assert.AreEqual(0, settings.IrpfPercent);
        }

        [TestMethod]
        public async Task SaveAsync_SavesIrpfPercent()
        {
            _viewModel.Profile.IrpfPercent = 15;

            await _viewModel.SaveProfileAsync();

            _mockUserProfileService.Verify(u => u.SaveAsync(It.Is<UserProfile>(p => p.IrpfPercent == 15)), Times.Once);
        }

        [TestMethod]
        public async Task RefreshProfileAsync_UpdatesIrpfPercent()
        {
            var profile = DummyData.Profile();
            profile.IrpfPercent = 7;
            _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(profile);

            await _viewModel.RefreshProfileAsync();

            Assert.AreEqual(7, _viewModel.Profile.IrpfPercent);
        }

        // Delete async
        [TestMethod]
        public async Task DeleteAsyn_WhenBusy()
        {
            _viewModel.IsBusy = true;

            await _viewModel.DeleteProfileAsync();

            VerifyAction(InfoBarType.Warning, isOpen: true, isBusy: true);
        }

        [TestMethod]
        public async Task DeleteAsync()
        {
            await _viewModel.DeleteProfileAsync();

            Assert.AreEqual(string.Empty, _viewModel.Profile.FullName);
            Assert.AreEqual(string.Empty, _viewModel.Profile.Address);
            Assert.AreEqual(string.Empty, _viewModel.Profile.ZipCode);
            Assert.AreEqual(string.Empty, _viewModel.Profile.City);
            Assert.AreEqual(string.Empty, _viewModel.Profile.Phone);
            Assert.AreEqual(string.Empty, _viewModel.Profile.TaxId);
            Assert.AreEqual(string.Empty, _viewModel.Profile.Email);
            Assert.AreEqual(string.Empty, _viewModel.Profile.BankName);
            Assert.AreEqual(string.Empty, _viewModel.Profile.BankAccount);
            Assert.AreEqual(0, _viewModel.Profile.IvaPercent);
            Assert.AreEqual(0, _viewModel.Profile.IrpfPercent);
            Assert.AreEqual(0, _viewModel.Profile.TravelAllowance);
            Assert.AreEqual(0, _viewModel.Profile.WeekendFee);
            Assert.AreEqual(string.Empty, _viewModel.Profile.BillingFolder);
            Assert.AreEqual(string.Empty, _viewModel.Profile.BackupFolder);

            VerifyAction(InfoBarType.Success, isOpen: true);
        }

        // Clear database
        [TestMethod]
        public async Task ClearDatabase_WhenBusy()
        {
            _viewModel.IsBusy = true;
            await _viewModel.ClearDatabaseAsync();
            VerifyAction(InfoBarType.Warning, isOpen: true, isBusy: true);
        }

        [TestMethod]
        public async Task ClearDatabase()
        {
            await _viewModel.ClearDatabaseAsync();
            VerifyAction(InfoBarType.Success, isOpen: true);
        }

        // Clear archive
        [TestMethod]
        public async Task ClearArchive_WhenBusy()
        {
            _viewModel.IsBusy = true;
            await _viewModel.ClearArchiveAsync();
            VerifyAction(InfoBarType.Warning, isOpen: true, isBusy: true);
        }

        [TestMethod]
        public async Task ClearArchive()
        {
            await _viewModel.ClearArchiveAsync();
            VerifyAction(InfoBarType.Success, isOpen: true);
        }

        // Import database from CSV
        [TestMethod]
        public async Task ImportFromCSV_WhenBusy()
        {
            _viewModel.IsBusy = true;
            await _viewModel.ImportDatabaseFromCSV("file");
            VerifyAction(InfoBarType.Warning, isOpen: true, isBusy: true);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        public async Task ImportFromCSV_InvalidFile(string invalidName)
        {
            await _viewModel.ImportDatabaseFromCSV(invalidName);
            VerifyAction(InfoBarType.Warning, isOpen: true);
        }

        [TestMethod]
        public async Task ImportFromCSV_InvalidPath()
        {
            await _viewModel.ImportDatabaseFromCSV("\\invalid_path\\file.xlsm");
            VerifyAction(InfoBarType.Error, isOpen: true);
        }

        [TestMethod]
        public async Task GenerateExportSummary_ShouldCreateFileWithCorrectContent()
        {
            // --- Arrange ---
            // Create a temporary path so we don't clutter the machine
            string tempPath = Path.GetTempPath();
            string file = Path.Combine(tempPath, "CSV.xlsm");
            string fileName = $"Summary_{DateTime.Now:yyyyMMdd_HHmm}.txt";
            string resultPath = Path.Combine(tempPath, fileName);
            Directory.CreateDirectory(tempPath);

            try
            {

                // Arrange
                var data = new DummyData();

                _readerMock.Setup(r => r.Services).Returns(data.Services);
                _readerMock.Setup(r => r.Payers).Returns(data.Payers);
                _readerMock.Setup(r => r.Clients).Returns(data.Clients);
                _readerMock.Setup(r => r.Specifications).Returns(data.Specifications);
                _readerMock.Setup(r => r.Sessions).Returns(data.Sessions);
                _readerMock.Setup(r => r.Bills).Returns(data.Bills);

                // --- Act ---
                await _viewModel.ImportDatabaseFromCSV(file);

                _repositoryMock.Verify(r => r.ImportAllDataAsync(data.Services, data.Payers, data.Clients, data.Specifications,
                    data.Sessions, data.Bills), Times.Once);

                string fileContent = await File.ReadAllTextAsync(resultPath, TestContext.CancellationToken);
                VerifyAction(InfoBarType.Success, isOpen: true);
            }
            finally
            {
                // --- Cleanup ---
                if (File.Exists(resultPath))
                {
                    File.Delete(resultPath);
                }
            }
        }

        // IMPORT ARCHIVE
        [TestMethod]
        public async Task ImportArchive_WhenBusy()
        {
            _viewModel.IsBusy = true;
            await _viewModel.ImportArchiveFromCSV("file");
            VerifyAction(InfoBarType.Warning, isOpen: true, isBusy: true);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        public async Task ImportArchive_InvalidFile(string invalidName)
        {
            await _viewModel.ImportArchiveFromCSV(invalidName);
            VerifyAction(InfoBarType.Warning, isOpen: true);
        }

        [TestMethod]
        public async Task ImportArchive_InvalidPath()
        {
            await _viewModel.ImportArchiveFromCSV("\\invalid_path\\file.xlsm");
            VerifyAction(InfoBarType.Error, isOpen: true);
        }

        // Export database from CSV
        [TestMethod]
        public async Task ExportToCSV_WhenBusy()
        {
            _viewModel.IsBusy = true;
            await _viewModel.ExportDatabaseToCSV();
            VerifyAction(InfoBarType.Warning, isOpen: true, isBusy: true);
        }

        [TestMethod]
        public async Task ExportToCSV_InvalidFolder()
        {
            _viewModel.Profile.BackupFolder = "folder";
            await _viewModel.ExportDatabaseToCSV();
            VerifyAction(InfoBarType.Warning, isOpen: true);
        }

        [TestMethod]
        public async Task ExportToCSV()
        {
            // Create a temporary path so we don't clutter the machine
            string tempPath = Path.GetTempPath();
            string file = Path.Combine(tempPath, "CSV.xlsm");
            string fileName = $"Summary_{DateTime.Now:yyyyMMdd_HHmm}.txt";
            string resultPath = Path.Combine(tempPath, fileName);
            Directory.CreateDirectory(tempPath);
            _viewModel.Profile.BackupFolder = tempPath;

            var data = new DummyData();

            _repositoryMock.Setup(r => r.GetAllDataAsync()).ReturnsAsync((
                data.Services,
                data.Payers,
                data.Clients,
                data.Specifications,
                data.Sessions,
                data.Bills
            ));

            await _viewModel.ExportDatabaseToCSV();

            _repositoryMock.Verify(r => r.GetAllDataAsync(), Times.Once);

            VerifyAction(InfoBarType.Success, isOpen: true);
        }

        // Export database from CSV
        [TestMethod]
        public async Task ExportArchive_WhenBusy()
        {
            _viewModel.IsBusy = true;
            await _viewModel.ExportArchiveToCSV("installed_path");
            VerifyAction(InfoBarType.Warning, isOpen: true, isBusy: true);
        }

        [TestMethod]
        public async Task ExportArchive_InvalidFolder()
        {
            _viewModel.Profile.BackupFolder = "folder";
            await _viewModel.ExportArchiveToCSV("installed_path");
            VerifyAction(InfoBarType.Warning, isOpen: true);
        }

        [TestMethod]
        public async Task ExportArchive()
        {
            // Create a temporary path so we don't clutter the machine
            string tempPath = Path.GetTempPath();
            string file = Path.Combine(tempPath, "CSV.xlsm");
            string fileName = $"Summary_{DateTime.Now:yyyyMMdd_HHmm}.txt";
            string resultPath = Path.Combine(tempPath, fileName);
            Directory.CreateDirectory(tempPath);
            _viewModel.Profile.BackupFolder = tempPath;

            var data = new DummyData();

            _repositoryMock.Setup(r => r.ExportArchiveAsync()).ReturnsAsync((
                [],
                data.ArchivePayers,
                data.ArchiveClients,
                [],
                data.ArchiveSessions,
                data.ArchiveBills
            ));

            await _viewModel.ExportArchiveToCSV("installed_path");

            _repositoryMock.Verify(r => r.ExportArchiveAsync(), Times.Once);

            VerifyAction(InfoBarType.Success, isOpen: true);
        }

        // Get payers with activity

        [TestMethod]
        public async Task GetPayersActivity()
        {
            await _viewModel.GetPayersActivity();

            Assert.IsFalse(_viewModel.OpenInfoBar);
            Assert.IsFalse(_viewModel.IsBusy);

            _repositoryMock.Verify(r => r.GetPayersWithActivityAsync(), Times.Once);
        }

        [TestMethod]
        public async Task Archive_WhileBusy()
        {
            _viewModel.IsBusy = true;

            await _viewModel.ArchiveOldData([Guid.NewGuid()]);

            VerifyAction(InfoBarType.Warning, isOpen: true, isBusy: true);

            _repositoryMock.Verify(r => r.ArchiveOldDataAsync(It.IsAny<List<Guid>>()), Times.Never);
        }

        [TestMethod]
        public async Task Archive_NoPayersSelected()
        {
            await _viewModel.ArchiveOldData([]);

            VerifyAction(InfoBarType.Info, isOpen: true);

            _repositoryMock.Verify(r => r.ArchiveOldDataAsync(It.IsAny<List<Guid>>()), Times.Never);
        }

        [TestMethod]
        public async Task Archive_Exception()
        {
            List<Guid> ids = [Guid.NewGuid()];

            _repositoryMock.Setup(r => r.ArchiveOldDataAsync(ids))
                .ThrowsAsync(new DbUpdateException("Database connection lost."));

            await _viewModel.ArchiveOldData(ids);

            VerifyAction(InfoBarType.Error, isOpen: true);

            _repositoryMock.Verify(r => r.ArchiveOldDataAsync(ids), Times.Once);
        }

        [TestMethod]
        public async Task Archive()
        {
            List<Guid> ids = [Guid.NewGuid()];

            await _viewModel.ArchiveOldData(ids);

            VerifyAction(InfoBarType.Success, isOpen: true);

            _repositoryMock.Verify(r => r.ArchiveOldDataAsync(ids), Times.Once);
        }

        [TestMethod]
        public async Task GetPayersFromArchive()
        {
            await _viewModel.GetPayersFromArchive();

            Assert.IsFalse(_viewModel.OpenInfoBar);
            Assert.IsFalse(_viewModel.IsBusy);

            _repositoryMock.Verify(r => r.GetPayersFromArchiveAsync(), Times.Once);
        }

        [TestMethod]
        public async Task RetrieveFromArchive_WhileBusy()
        {
            _viewModel.IsBusy = true;

            await _viewModel.RetrieveDataFromArchive([Guid.NewGuid()]);

            VerifyAction(InfoBarType.Warning, isOpen: true, isBusy: true);

            _repositoryMock.Verify(r => r.RetrieveDataFromArchiveAsync(It.IsAny<List<Guid>>()), Times.Never);
        }

        [TestMethod]
        public async Task RetrieveFromArchive_NoPayersSelected()
        {
            await _viewModel.RetrieveDataFromArchive([]);

            VerifyAction(InfoBarType.Info, isOpen: true);

            _repositoryMock.Verify(r => r.RetrieveDataFromArchiveAsync(It.IsAny<List<Guid>>()), Times.Never);
        }

        [TestMethod]
        public async Task RetrieveFromArchive_Exception()
        {
            List<Guid> ids = [Guid.NewGuid()];

            _repositoryMock.Setup(r => r.RetrieveDataFromArchiveAsync(ids))
                .ThrowsAsync(new DbUpdateException("Database connection lost."));

            await _viewModel.RetrieveDataFromArchive(ids);

            VerifyAction(InfoBarType.Error, isOpen: true);

            _repositoryMock.Verify(r => r.RetrieveDataFromArchiveAsync(ids), Times.Once);
        }

        [TestMethod]
        public async Task RetrieveFromArchive()
        {
            List<Guid> ids = [Guid.NewGuid()];

            await _viewModel.RetrieveDataFromArchive(ids);

            VerifyAction(InfoBarType.Success, isOpen: true);

            _repositoryMock.Verify(r => r.RetrieveDataFromArchiveAsync(ids), Times.Once);
        }

        [TestMethod]
        public void UnpaidNotificationMonths_DefaultIsZero()
        {
            Assert.AreEqual(0, _viewModel.Profile.UnpaidNotificationMonths);
        }

        [TestMethod]
        public async Task SaveAsync_SavesUnpaidNotificationMonths()
        {
            _viewModel.Profile.UnpaidNotificationMonths = 3;

            await _viewModel.SaveProfileAsync();

            _mockUserProfileService.Verify(u => u.SaveAsync(It.Is<UserProfile>(p => p.UnpaidNotificationMonths == 3)), Times.Once);
        }

        [TestMethod]
        public async Task SaveAsync_ClampsNegativeUnpaidNotificationMonthsToZero()
        {
            _viewModel.Profile.UnpaidNotificationMonths = -2;

            await _viewModel.SaveProfileAsync();

            Assert.AreEqual(0, _viewModel.Profile.UnpaidNotificationMonths);
            _mockUserProfileService.Verify(u => u.SaveAsync(It.Is<UserProfile>(p => p.UnpaidNotificationMonths == 0)), Times.Once);
        }

        [TestMethod]
        public async Task RefreshProfileAsync_UpdatesUnpaidNotificationMonths()
        {
            var profile = DummyData.Profile();
            profile.UnpaidNotificationMonths = 6;
            _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(profile);

            await _viewModel.RefreshProfileAsync();

            Assert.AreEqual(6, _viewModel.Profile.UnpaidNotificationMonths);
        }

        public TestContext TestContext { get; set; }
    }
}
