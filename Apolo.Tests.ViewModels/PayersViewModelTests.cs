using Apolo.ViewModels;
using Microsoft.EntityFrameworkCore;
using Models;
using Moq;
using Repository;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class PayersViewModelTests
    {
        private Mock<IPayerRepository> _mockRepo = null!;
        private PayersViewModel _viewModel = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;
        private Mock<IUserProfileService> _userProfileMock = null!;

        [TestInitialize]
        public void TestInit()
        {
            _mockRepo = new Mock<IPayerRepository>();
            _localizerMock = new Mock<IStringLocalizer>();
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>()))
                .Returns((string key) => key);
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>(), It.IsAny<object[]>()))
                .Returns((string key, object[] args) => args.Length > 0 ? $"{key}:{string.Join("|", args)}" : key);

            _userProfileMock = new Mock<IUserProfileService>();
            _userProfileMock.Setup(u => u.LoadProfileAsync()).ReturnsAsync(Models.DummyData.Profile());
            _viewModel = new PayersViewModel(_mockRepo.Object, _localizerMock.Object, _userProfileMock.Object);
        }

        void VerifyAction(InfoBarType severity, bool isOpen, int count, bool isBusy = false)
        {
            Assert.HasCount(count, _viewModel.Payers);
            Assert.AreEqual(isBusy, _viewModel.IsBusy);
            Assert.AreEqual(isOpen, _viewModel.OpenInfoBar);
            Assert.AreEqual(severity, _viewModel.InfoBarType);
        }

        private static PayerViewModel CreatePayerVm(
            Guid? id = null,
            string? firstName = "New",
            string? lastName = "Payer",
            decimal outstanding = 0m,
            string? address = "",
            string? zip = "",
            string? city = "",
            string? taxId = "")
            => new(new PayerSummary(id ?? Guid.Empty, firstName ?? string.Empty, lastName ?? string.Empty, outstanding, address, zip, city, taxId));

        // Get Payer

        [TestMethod]
        public void GetPayer_InvalidId()
        {
            var exception = Assert.Throws<InvalidDataException>(() => _viewModel.GetPayer(Guid.NewGuid()));
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsNull(_viewModel.InfoMessage);
            Assert.IsFalse(_viewModel.OpenInfoBar);
            Assert.IsNotNull(exception);
        }

        [TestMethod]
        public void GetPayer()
        {
            var payer = CreatePayerVm(Guid.NewGuid(), "First", "Last");
            _viewModel.Payers.Add(payer);
            var result = _viewModel.GetPayer(payer.Id);
            Assert.AreEqual("First Last", payer.Name);
            Assert.AreEqual(0, result.index);
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsNull(_viewModel.InfoMessage);
        }

        // --- LoadAsync Tests ---

        [TestMethod]
        public async Task LoadAsync_WhenAlreadyBusy()
        {
            _viewModel.IsBusy = true;

            await _viewModel.LoadAsync();

            VerifyAction(InfoBarType.Warning, isOpen: true, count: 0, isBusy: true);
            _mockRepo.Verify(r => r.GetPayersAsync(), Times.Never);
        }

        [TestMethod]
        public async Task LoadAsync_ValidInput_PopulatesPayersCollection()
        {
            var firstLoad = new List<PayerSummary>
            {
                new(Guid.NewGuid(), "Old", "Man", 0, null, null, null, null),
                new(Guid.NewGuid(), "Old", "Kid", 0, null, null, null, null)
            };
            var secondLoad = new List<PayerSummary>
            {
                new(Guid.NewGuid(), "New", "Man", 0, null, null, null, null),
                new(Guid.NewGuid(), "New", "Kid", 0, null, null, null, null)
            };

            _mockRepo.SetupSequence(r => r.GetPayersAsync())
             .ReturnsAsync(firstLoad)
             .ReturnsAsync(secondLoad);

            // Act
            await _viewModel.LoadAsync(); // test that Payers.Clear() is working
            await _viewModel.LoadAsync(); // If LoadAsync is called twice, you should not have duplicate items in your list

            // Assert
            _mockRepo.Verify(r => r.GetPayersAsync(), Times.Exactly(2));
            VerifyAction(InfoBarType.Success, isOpen: false, count: 2);
            var addedItem = _viewModel.Payers.First();
            Assert.AreEqual("New", addedItem.FirstName);
            Assert.AreEqual("Man", addedItem.LastName);
        }

        [TestMethod]
        public async Task LoadAsync_EmptyRepository_ResultingCollectionIsEmpty()
        {
            // Arrange
            _mockRepo.Setup(r => r.GetPayersAsync())
                .ReturnsAsync([]);

            // Act
            await _viewModel.LoadAsync();

            // Assert
            _mockRepo.Verify(r => r.GetPayersAsync(), Times.Once);
            VerifyAction(InfoBarType.Success, isOpen: false, count: 0);
        }

        // --- AddPayerAsync Tests ---

        [TestMethod]
        public async Task AddPayerAsync_WhenAlreadyBusy()
        {
            _viewModel.IsBusy = true;

            await _viewModel.AddPayerAsync(CreatePayerVm());

            VerifyAction(InfoBarType.Warning, isOpen: true, count: 0, isBusy: true);
            _mockRepo.Verify(r => r.AddAsync(It.IsAny<Payer>()), Times.Never);
        }

        [TestMethod]
        public async Task AddPayerAsync_InvalidInput()
        {
            // Act
            await _viewModel.AddPayerAsync(CreatePayerVm(firstName: "", lastName: ""));

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, count: 0);
            _mockRepo.Verify(r => r.AddAsync(It.IsAny<Payer>()), Times.Never);
        }

        [TestMethod]
        public async Task AddPayerAsync_WhenRepositoryThrows()
        {
            // Arrange
            _mockRepo.Setup(r => r.AddAsync(It.IsAny<Payer>()))
                     .ThrowsAsync(new DbUpdateException("Database connection lost."));

            // Act
            await _viewModel.AddPayerAsync(CreatePayerVm());

            // Assert
            VerifyAction(InfoBarType.Error, isOpen: true, count: 0);
            _mockRepo.Verify(r => r.AddAsync(It.IsAny<Payer>()), Times.Once);
        }

        [TestMethod]
        public async Task AddPayerAsync_ValidInput_SavesToRepoTrimsAndUpdatesCollection()
        {
            var payerVm = CreatePayerVm(
                firstName: " New ",
                lastName: " Payer ",
                address: " Address ",
                zip: " ZipCode ",
                city: " City ",
                taxId: " TaxId ");

            // Act
            await _viewModel.AddPayerAsync(payerVm);

            // Assert
            _mockRepo.Verify(r => r.AddAsync(It.Is<Payer>(p =>
                p.FirstName == "New" &&
                p.LastName == "Payer" &&
                p.Address == "Address" &&
                p.ZipCode == "ZipCode" &&
                p.City == "City" &&
                p.TaxId == "TaxId")), Times.Once);

            VerifyAction(InfoBarType.Success, isOpen: true, count: 1);
            var added = _viewModel.Payers.First();
            Assert.AreEqual("New", added.FirstName);
            Assert.AreEqual("Payer", added.LastName);
            Assert.AreEqual("Address", added.Address);
            Assert.AreEqual("ZipCode", added.Zip);
            Assert.AreEqual("City", added.City);
            Assert.AreEqual("TaxId", added.TaxId);
            Assert.AreNotEqual(Guid.Empty, added.Id);
        }

        // --- DeletePayerAsync Tests ---

        [TestMethod]
        public async Task DeletePayerAsync_WhenAlreadyBusy_AbortsAndSetsMessage()
        {
            // Arrange
            _viewModel.IsBusy = true;
            var itemToDelete = CreatePayerVm(Guid.NewGuid(), "Old", "Man");

            // Act
            await _viewModel.DeletePayerAsync(itemToDelete.Id);

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, count: 0, isBusy: true);
            _mockRepo.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
        }

        [TestMethod]
        public async Task DeletePayerAsync_WhenDatabaseFails_CatchesExceptionAndLeavesListIntact()
        {
            // Arrange
            var targetId = Guid.NewGuid();
            var itemToDelete = CreatePayerVm(targetId, "Old", "Man");
            _viewModel.Payers.Add(itemToDelete);

            _mockRepo.Setup(r => r.DeleteAsync(targetId))
                     .ThrowsAsync(new DbUpdateException("Constraint failed"));

            // Act
            await _viewModel.DeletePayerAsync(targetId);

            // Assert
            VerifyAction(InfoBarType.Error, isOpen: true, count: 1);
            _mockRepo.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Once);
        }

        [TestMethod]
        public async Task DeletePayerAsync_Valid_DeletesFromDatabaseAndRemovesFromUI()
        {
            // Arrange
            var targetId = Guid.NewGuid();
            var itemToDelete = CreatePayerVm(targetId, "Old", "Man");
            var itemToKeep = CreatePayerVm(Guid.NewGuid(), "New", "Man");

            _viewModel.Payers.Add(itemToDelete);
            _viewModel.Payers.Add(itemToKeep);

            // Act
            await _viewModel.DeletePayerAsync(targetId);

            // Assert
            _mockRepo.Verify(r => r.DeleteAsync(targetId), Times.Once);
            VerifyAction(InfoBarType.Success, isOpen: true, count: 1);
            Assert.AreEqual("New Man", _viewModel.Payers[0].Name);
        }

        // --- UpdatePayerAsync Tests ---

        [TestMethod]
        public async Task UpdatePayerAsync_WhenAlreadyBusy_AbortsAndSetsMessage()
        {
            // Arrange
            _viewModel.IsBusy = true;

            // Act
            await _viewModel.UpdatePayerAsync(CreatePayerVm(Guid.NewGuid(), "Payer", "Name", 0m, "Address", "ZipCode", "City", "TaxId"));

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, count: 0, isBusy: true);
            _mockRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task UpdatePayerAsync_InvalidInput()
        {
            // Arrange
            _viewModel.IsBusy = false;

            // Act
            await _viewModel.UpdatePayerAsync(CreatePayerVm(Guid.NewGuid(), "", "", 0m, "Address", "ZipCode", "City", "TaxId"));

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, count: 0);
            _mockRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task UpdatePayerAsync_WhenDatabaseFails_CatchesException()
        {
            // Arrange
            var targetId = Guid.NewGuid();
            var originalItem = CreatePayerVm(targetId, "Old", "Name", 55.0m);
            var unrelatedItem = CreatePayerVm(Guid.NewGuid(), "Payer", "Name");

            _viewModel.Payers.Add(originalItem);
            _viewModel.Payers.Add(unrelatedItem);

            _mockRepo.Setup(r => r.UpdateAsync(targetId, "Payer", "Name", "Address", "ZipCode", "City", "TaxId"))
                     .ThrowsAsync(new DbUpdateException("Update failed due to lock."));

            // Act
            await _viewModel.UpdatePayerAsync(CreatePayerVm(targetId, "Payer", "Name", 55.0m, "Address", "ZipCode", "City", "TaxId"));

            // Assert
            VerifyAction(InfoBarType.Error, isOpen: true, count: 2);
            _mockRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        }

        [TestMethod]
        public async Task UpdatePayerAsync_HappyPath_UpdatesDatabaseAndUIItem()
        {
            // Arrange
            var targetId = Guid.NewGuid();
            var originalItem = CreatePayerVm(targetId, "Old", "Name", 55.0m);
            var unrelatedItem = CreatePayerVm(Guid.NewGuid(), "Payer", "Name");

            _viewModel.Payers.Add(originalItem);
            _viewModel.Payers.Add(unrelatedItem);

            // Act
            await _viewModel.UpdatePayerAsync(CreatePayerVm(targetId, " New ", " Name ", 55.0m, " Address ", " ZipCode ", " City ", " TaxId "));

            // Assert
            _mockRepo.Verify(r => r.UpdateAsync(targetId, "New", "Name", "Address", "ZipCode", "City", "TaxId"), Times.Once);
            VerifyAction(InfoBarType.Success, isOpen: true, count: 2);

            var updatedItem = _viewModel.Payers[0];
            Assert.AreEqual("New Name", updatedItem.Name);
            Assert.AreEqual(55.0m, updatedItem.Outstanding);
            Assert.AreEqual("Address", updatedItem.Address);
            Assert.AreEqual("ZipCode", updatedItem.Zip);
            Assert.AreEqual("City", updatedItem.City);
            Assert.AreEqual("TaxId", updatedItem.TaxId);

            // Unrelated item should be untouched
            Assert.AreEqual("Payer Name", _viewModel.Payers[1].Name);
        }
    }
}
