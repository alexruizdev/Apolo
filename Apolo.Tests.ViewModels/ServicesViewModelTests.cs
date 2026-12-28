using Apolo.ViewModels;
using Microsoft.EntityFrameworkCore;
using Models;
using Moq;
using Repository;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class ServicesViewModelTests
    {
        private Mock<IServiceRepository> _mockRepo = null!;
        private ServicesViewModel _viewModel = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;
        private Mock<IUserProfileService> _userProfileMock = null!;

        [TestInitialize]
        public void TestInit()
        {
            _mockRepo = new Mock<IServiceRepository>();
            _localizerMock = new Mock<IStringLocalizer>();
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>()))
                .Returns((string key) => key);
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>(), It.IsAny<object[]>()))
                .Returns((string key, object[] args) => args.Length > 0 ? $"{key}:{string.Join("|", args)}" : key);

            _userProfileMock = new Mock<IUserProfileService>();
            _userProfileMock.Setup(u => u.LoadProfileAsync()).ReturnsAsync(Models.DummyData.Profile());
            _viewModel = new ServicesViewModel(_mockRepo.Object, _localizerMock.Object, _userProfileMock.Object);
        }

        void VerifyAction(InfoBarType severity, bool isOpen, int count, bool isBusy = false)
        {
            Assert.HasCount(count, _viewModel.Services);
            Assert.AreEqual(isBusy, _viewModel.IsBusy);
            Assert.AreEqual(isOpen, _viewModel.OpenInfoBar);
            Assert.AreEqual(severity, _viewModel.InfoBarType);
        }

        private static ServiceViewModel CreateServiceVm(
            Guid? id = null,
            string? name = "Guitar Session",
            bool isPricePerHour = true,
            decimal price = 45m)
            => new(new ServiceSummary(id ?? Guid.Empty, name ?? string.Empty, isPricePerHour, price));

        // Get Service

        [TestMethod]
        public void GetService_InvalidId()
        {
            var exception = Assert.Throws<InvalidDataException>(() => _viewModel.GetService(Guid.NewGuid()));
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsNull(_viewModel.InfoMessage);
            Assert.IsFalse(_viewModel.OpenInfoBar);
            Assert.IsNotNull(exception);
        }

        [TestMethod]
        public void GetService()
        {
            var services = new DummyData().ServiceSummaries;
            foreach (var service in services)
                _viewModel.Services.Add(new ServiceViewModel(service));
            var result = _viewModel.GetService(services[2].Id);
            Assert.AreEqual("Language Sessions", result.service.Name);
            Assert.AreEqual(2, result.index);
            VerifyAction(InfoBarType.Success, isOpen: false, count: 6);
        }

        // --- LoadAsync Tests ---

        [TestMethod]
        public async Task LoadAsync_WhenAlreadyBusy()
        {
            _viewModel.IsBusy = true;

            await _viewModel.LoadAsync();

            VerifyAction(InfoBarType.Warning, isOpen: true, count: 0, isBusy: true);
            _mockRepo.Verify(r => r.GetServicesAsync(), Times.Never);
        }

        [TestMethod]
        public async Task LoadAsync_ValidInput_PopulatesServicesCollection()
        {
            var services = new DummyData().ServiceSummaries;
            var firstLoad = services.Take(3).ToList();
            var secondLoad = services.Skip(3).ToList();

            _mockRepo.SetupSequence(r => r.GetServicesAsync())
             .ReturnsAsync(firstLoad)
             .ReturnsAsync(secondLoad);

            await _viewModel.LoadAsync();
            await _viewModel.LoadAsync();

            _mockRepo.Verify(r => r.GetServicesAsync(), Times.Exactly(2));
            VerifyAction(InfoBarType.Success, isOpen: false, count: 3);
            var addedItem = _viewModel.Services.First();
            Assert.AreEqual("Personal Coaching", addedItem.Name);
            Assert.AreEqual(50.0m, addedItem.Price);
            Assert.IsTrue(addedItem.IsPricePerHour);
        }

        [TestMethod]
        public async Task LoadAsync_EmptyRepository_ResultingCollectionIsEmpty()
        {
            // Arrange
            _mockRepo.Setup(r => r.GetServicesAsync())
                .ReturnsAsync([]);

            // Act
            await _viewModel.LoadAsync();

            // Assert
            _mockRepo.Verify(r => r.GetServicesAsync(), Times.Once);
            VerifyAction(InfoBarType.Success, isOpen: false, count: 0);
        }

        // --- AddServiceAsync Tests ---

        [TestMethod]
        public async Task AddServiceAsync_WhenAlreadyBusy()
        {
            _viewModel.IsBusy = true;

            await _viewModel.AddServiceAsync(CreateServiceVm(name: "Valid Name", isPricePerHour: false, price: 10m));

            VerifyAction(InfoBarType.Warning, isOpen: true, count: 0, isBusy: true);
            _mockRepo.Verify(r => r.AddAsync(It.IsAny<Service>()), Times.Never);
        }

        [TestMethod]
        public async Task AddServiceAsync_InvalidInput()
        {
            // Act
            await _viewModel.AddServiceAsync(CreateServiceVm(name: "Math Tutoring", isPricePerHour: false, price: -5m));

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, count: 0);
            _mockRepo.Verify(r => r.AddAsync(It.IsAny<Service>()), Times.Never);
        }

        [TestMethod]
        public async Task AddServiceAsync_WhenRepositoryThrows()
        {
            // Arrange
            _mockRepo.Setup(r => r.AddAsync(It.IsAny<Service>()))
                     .ThrowsAsync(new DbUpdateException("Database connection lost."));

            // Act
            await _viewModel.AddServiceAsync(CreateServiceVm(name: "Guitar Session", isPricePerHour: true, price: 20m));

            // Assert
            VerifyAction(InfoBarType.Error, isOpen: true, count: 0);
            _mockRepo.Verify(r => r.AddAsync(It.IsAny<Service>()), Times.Once);
        }

        [TestMethod]
        public async Task AddServiceAsync_ValidInput_SavesToRepoTrimsAndUpdatesCollection()
        {
            var serviceVm = CreateServiceVm(name: " Guitar Session ", isPricePerHour: true, price: 45.00m);

            // Act
            await _viewModel.AddServiceAsync(serviceVm);

            // Assert
            _mockRepo.Verify(r => r.AddAsync(It.Is<Service>(s =>
                s.Name == "Guitar Session" &&
                s.IsPricePerHour == true &&
                s.Price == 45.00m)), Times.Once);

            VerifyAction(InfoBarType.Success, isOpen: true, count: 1);
            var added = _viewModel.Services.First();
            Assert.AreEqual("Guitar Session", added.Name);
            Assert.AreEqual(45.0m, added.Price);
            Assert.IsTrue(added.IsPricePerHour);
            Assert.AreNotEqual(Guid.Empty, added.Id);
        }

        // --- DeleteServiceAsync Tests ---

        [TestMethod]
        public async Task DeleteServiceAsync_WhenAlreadyBusy_AbortsAndSetsMessage()
        {
            // Arrange
            _viewModel.IsBusy = true;
            var itemToDelete = CreateServiceVm(Guid.NewGuid(), "Test", true, 10.0m);

            // Act
            await _viewModel.DeleteServiceAsync(itemToDelete.Id);

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, count: 0, isBusy: true);
            _mockRepo.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
        }

        [TestMethod]
        public async Task DeleteServiceAsync_WhenDatabaseFails_CatchesExceptionAndLeavesListIntact()
        {
            // Arrange
            var targetId = Guid.NewGuid();
            var itemToDelete = CreateServiceVm(targetId, "Math", true, 50.0m);
            _viewModel.Services.Add(itemToDelete);

            _mockRepo.Setup(r => r.DeleteAsync(targetId))
                     .ThrowsAsync(new DbUpdateException("Constraint failed"));

            // Act
            await _viewModel.DeleteServiceAsync(targetId);

            // Assert
            VerifyAction(InfoBarType.Error, isOpen: true, count: 1);
            _mockRepo.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Once);
        }

        [TestMethod]
        public async Task DeleteServiceAsync_Valid_DeletesFromDatabaseAndRemovesFromUI()
        {
            // Arrange
            var targetId = Guid.NewGuid();
            var itemToDelete = CreateServiceVm(targetId, "Science", true, 40.0m);
            var itemToKeep = CreateServiceVm(Guid.NewGuid(), "History", false, 30.0m);

            _viewModel.Services.Add(itemToDelete);
            _viewModel.Services.Add(itemToKeep);

            // Act
            await _viewModel.DeleteServiceAsync(targetId);

            // Assert
            _mockRepo.Verify(r => r.DeleteAsync(targetId), Times.Once);
            VerifyAction(InfoBarType.Success, isOpen: true, count: 1);
            Assert.AreEqual("History", _viewModel.Services[0].Name);
            Assert.IsFalse(_viewModel.Services[0].IsPricePerHour);
            Assert.AreEqual(30.0m, _viewModel.Services[0].Price);
        }

        // --- UpdateServiceAsync Tests ---

        [TestMethod]
        public async Task UpdateServiceAsync_WhenAlreadyBusy_AbortsAndSetsMessage()
        {
            // Arrange
            _viewModel.IsBusy = true;

            // Act
            await _viewModel.UpdateServiceAsync(CreateServiceVm(Guid.NewGuid(), "Test", true, 10.0m));

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, count: 0, isBusy: true);
            _mockRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<decimal>()), Times.Never);
        }

        [TestMethod]
        public async Task UpdateServiceAsync_InvalidInput()
        {
            // Act
            await _viewModel.UpdateServiceAsync(CreateServiceVm(Guid.NewGuid(), "Math", true, -5.0m));

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, count: 0);
            _mockRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<decimal>()), Times.Never);
        }

        [TestMethod]
        public async Task UpdateServiceAsync_DuplicateName_SetsErrorAndAborts()
        {
            var targetId = Guid.NewGuid();
            _viewModel.Services.Add(CreateServiceVm(targetId, "Math", true, 40m));
            _viewModel.Services.Add(CreateServiceVm(Guid.NewGuid(), "Science", false, 30m));

            await _viewModel.UpdateServiceAsync(CreateServiceVm(targetId, " science ", true, 40m));

            VerifyAction(InfoBarType.Error, isOpen: true, count: 2);
            _mockRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<decimal>()), Times.Never);
        }

        [TestMethod]
        public async Task UpdateServiceAsync_WhenDatabaseFails_CatchesException()
        {
            // Arrange
            var targetId = Guid.NewGuid();
            var originalItem = CreateServiceVm(targetId, "Math", true, 40.0m);
            var unrelatedItem = CreateServiceVm(Guid.NewGuid(), "Science", false, 30.0m);

            _viewModel.Services.Add(originalItem);
            _viewModel.Services.Add(unrelatedItem);

            _mockRepo.Setup(r => r.UpdateAsync(targetId, "Math", true, 50m))
                     .ThrowsAsync(new DbUpdateException("Update failed due to lock."));

            // Act
            await _viewModel.UpdateServiceAsync(CreateServiceVm(targetId, "Math", true, 50m));

            // Assert
            VerifyAction(InfoBarType.Error, isOpen: true, count: 2);
            _mockRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<decimal>()), Times.Once);
        }

        [TestMethod]
        public async Task UpdateServiceAsync_HappyPath_UpdatesDatabaseAndUIItem()
        {
            // Arrange
            var targetId = Guid.NewGuid();
            var originalItem = CreateServiceVm(targetId, "Math", true, 40.0m);
            var unrelatedItem = CreateServiceVm(Guid.NewGuid(), "Science", false, 30.0m);

            _viewModel.Services.Add(originalItem);
            _viewModel.Services.Add(unrelatedItem);

            // Act
            await _viewModel.UpdateServiceAsync(CreateServiceVm(targetId, " Advanced Math ", true, 55.0m));

            // Assert
            _mockRepo.Verify(r => r.UpdateAsync(targetId, "Advanced Math", true, 55.0m), Times.Once);
            VerifyAction(InfoBarType.Success, isOpen: true, count: 2);

            var updatedItem = _viewModel.Services[0];
            Assert.AreEqual("Advanced Math", updatedItem.Name);
            Assert.AreEqual(55.0m, updatedItem.Price);
            Assert.IsTrue(updatedItem.IsPricePerHour);

            // Unrelated item should be untouched
            Assert.AreEqual("Science", _viewModel.Services[1].Name);
        }
    }
}
