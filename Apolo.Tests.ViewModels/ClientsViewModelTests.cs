using Apolo.ViewModels;
using Microsoft.EntityFrameworkCore;
using Models;
using Moq;
using Repository;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class ClientsViewModelTests
    {
        private Mock<IClientRepository> _mockClientRepo = null!;
        private Mock<IPayerRepository> _mockPayerRepo = null!;
        private ClientsViewModel _viewModel = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;
        private Mock<IUserProfileService> _userProfileMock = null!;

        [TestInitialize]
        public void TestInit()
        {
            _mockClientRepo = new Mock<IClientRepository>();
            _mockPayerRepo = new Mock<IPayerRepository>();
            _localizerMock = new Mock<IStringLocalizer>();
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>()))
                .Returns((string key) => key);
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>(), It.IsAny<object[]>()))
                .Returns((string key, object[] args) => args.Length > 0 ? $"{key}:{string.Join("|", args)}" : key);

            _userProfileMock = new Mock<IUserProfileService>();
            _userProfileMock.Setup(u => u.LoadProfileAsync()).ReturnsAsync(Models.DummyData.Profile());
            _viewModel = new ClientsViewModel(_mockClientRepo.Object, _mockPayerRepo.Object, _localizerMock.Object, _userProfileMock.Object);
        }

        void VerifyAction(InfoBarType severity, bool isOpen, int clientsCount, int payersCount, bool isBusy = false)
        {
            Assert.HasCount(clientsCount, _viewModel.Clients);
            Assert.HasCount(payersCount, _viewModel.Payers);
            Assert.AreEqual(isBusy, _viewModel.IsBusy);
            Assert.AreEqual(isOpen, _viewModel.OpenInfoBar);
            Assert.AreEqual(severity, _viewModel.InfoBarType);
        }

        private static ClientViewModel CreateClientVm(
            Guid? id = null,
            string? firstName = "New",
            string? lastName = "Client",
            Guid? payerId = null,
            string? payerName = "")
            => new(new ClientSummary(id ?? Guid.Empty, firstName ?? string.Empty, lastName ?? string.Empty, payerId ?? Guid.Empty, payerName ?? string.Empty));

        // Get Client

        [TestMethod]
        public void GetClient_InvalidId()
        {
            var exception = Assert.Throws<InvalidDataException>(() => _viewModel.GetClient(Guid.NewGuid()));
            Assert.AreEqual("Client not loaded.", exception.Message);
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsNull(_viewModel.InfoMessage);
            Assert.IsFalse(_viewModel.OpenInfoBar);
        }

        [TestMethod]
        public void GetClient()
        {
            var client = CreateClientVm(Guid.NewGuid(), "First", "Last", Guid.NewGuid(), "Payer");
            _viewModel.Clients.Add(client);
            var (_, index) = _viewModel.GetClient(client.Id);
            Assert.AreEqual("First Last", client.Name);
            Assert.AreEqual(0, index);
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsNull(_viewModel.InfoMessage);
        }

        // --- LoadAsync Tests ---

        [TestMethod]
        public async Task LoadAsync_WhenAlreadyBusy()
        {
            _viewModel.IsBusy = true;

            await _viewModel.LoadAsync();

            VerifyAction(InfoBarType.Warning, isOpen: true, clientsCount: 0, payersCount: 0, isBusy: true);
            _mockPayerRepo.Verify(r => r.GetPayerOptionsAsync(), Times.Never);
            _mockClientRepo.Verify(r => r.GetSudentsAsync(), Times.Never);
        }

        [TestMethod]
        public async Task LoadAsync_ValidInput_PopulatesClientAndPayerCollection()
        {
            var firstPayerLoad = new List<PayerOption>
            {
                new(Guid.NewGuid(), "Old Man"),
                new(Guid.NewGuid(), "Old Kid")
            };
            var secondPayerLoad = new List<PayerOption>
            {
                new(Guid.NewGuid(), "New Man"),
                new(Guid.NewGuid(), "New Kid")
            };
            var firstClientLoad = new List<ClientSummary>
            {
                new(Guid.NewGuid(), "Old", "Human", firstPayerLoad[0].Id, firstPayerLoad[0].FullName),
                new(Guid.NewGuid(), "Old", "Child", firstPayerLoad[1].Id, firstPayerLoad[1].FullName)
            };
            var secondClientLoad = new List<ClientSummary>
            {
                new(Guid.NewGuid(), "New", "Human", secondPayerLoad[0].Id, secondPayerLoad[0].FullName),
                new(Guid.NewGuid(), "New", "Child", secondPayerLoad[1].Id, secondPayerLoad[1].FullName)
            };

            _mockPayerRepo.SetupSequence(r => r.GetPayerOptionsAsync())
             .ReturnsAsync(firstPayerLoad)
             .ReturnsAsync(secondPayerLoad);

            _mockClientRepo.SetupSequence(r => r.GetSudentsAsync())
             .ReturnsAsync(firstClientLoad)
             .ReturnsAsync(secondClientLoad);

            await _viewModel.LoadAsync(); // test that Clients.Clear() is working
            await _viewModel.LoadAsync(); // If LoadAsync is called twice, you should not have duplicate items in your list

            _mockPayerRepo.Verify(r => r.GetPayerOptionsAsync(), Times.Exactly(2));
            _mockClientRepo.Verify(r => r.GetSudentsAsync(), Times.Exactly(2));

            VerifyAction(InfoBarType.Success, isOpen: false, payersCount: 2, clientsCount: 2);
            var addedClient = _viewModel.Clients.First();
            var addedPayer = _viewModel.Payers.First();
            Assert.AreEqual("New Human", addedClient.Name);
            Assert.AreEqual("New Man", addedPayer.FullName);
        }

        [TestMethod]
        public async Task LoadAsync_EmptyRepository_ResultingCollectionIsEmpty()
        {
            _mockPayerRepo.SetupSequence(r => r.GetPayerOptionsAsync())
                .ReturnsAsync([]);
            _mockClientRepo.SetupSequence(r => r.GetSudentsAsync())
                .ReturnsAsync([]);

            await _viewModel.LoadAsync();

            _mockPayerRepo.Verify(r => r.GetPayerOptionsAsync(), Times.Once);
            _mockClientRepo.Verify(r => r.GetSudentsAsync(), Times.Once);
            VerifyAction(InfoBarType.Success, isOpen: false, clientsCount: 0, payersCount: 0);
        }

        // --- AddClientAsync Tests ---

        [TestMethod]
        public async Task AddClientAsync_WhenAlreadyBusy()
        {
            _viewModel.IsBusy = true;

            await _viewModel.AddClientAsync(CreateClientVm());

            VerifyAction(InfoBarType.Warning, isOpen: true, payersCount: 0, clientsCount: 0, isBusy: true);
            _mockClientRepo.Verify(r => r.AddAsync(It.IsAny<Client>()), Times.Never);
            _mockPayerRepo.Verify(r => r.AddAsync(It.IsAny<Payer>()), Times.Never);
        }

        [TestMethod]
        public async Task AddClientAsync_InvalidInput()
        {
            await _viewModel.AddClientAsync(CreateClientVm(firstName: "", lastName: ""));

            VerifyAction(InfoBarType.Warning, isOpen: true, payersCount: 0, clientsCount: 0);
            _mockClientRepo.Verify(r => r.AddAsync(It.IsAny<Client>()), Times.Never);
            _mockPayerRepo.Verify(r => r.AddAsync(It.IsAny<Payer>()), Times.Never);
        }

        [TestMethod]
        public async Task AddClientAsync_WhenPayerRepositoryThrows()
        {
            _mockPayerRepo.Setup(r => r.AddAsync(It.IsAny<Payer>()))
                     .ThrowsAsync(new DbUpdateException("Database connection lost."));

            await _viewModel.AddClientAsync(CreateClientVm());

            VerifyAction(InfoBarType.Error, isOpen: true, payersCount: 0, clientsCount: 0);
            _mockPayerRepo.Verify(r => r.AddAsync(It.IsAny<Payer>()), Times.Once);
            _mockClientRepo.Verify(r => r.AddAsync(It.IsAny<Client>()), Times.Never);
        }

        [TestMethod]
        public async Task AddClientAsync_WhenClientRepositoryThrows()
        {
            var existingPayerId = Guid.NewGuid();
            _viewModel.Payers.Add(new PayerOption(existingPayerId, "Existing Payer"));

            _mockClientRepo.Setup(r => r.AddAsync(It.IsAny<Client>()))
                     .ThrowsAsync(new DbUpdateException("Database connection lost."));

            await _viewModel.AddClientAsync(CreateClientVm(payerId: existingPayerId));

            VerifyAction(InfoBarType.Error, isOpen: true, payersCount: 1, clientsCount: 0);
            _mockPayerRepo.Verify(r => r.AddAsync(It.IsAny<Payer>()), Times.Never);
            _mockClientRepo.Verify(r => r.AddAsync(It.IsAny<Client>()), Times.Once);
        }

        [TestMethod]
        public async Task AddClientAsync_ValidInput_SavesEmptyPayerTrimsAndUpdatesCollection()
        {
            // Act
            await _viewModel.AddClientAsync(CreateClientVm(firstName: " New ", lastName: " Client "));

            // Assert
            _mockPayerRepo.Verify(r => r.AddAsync(It.Is<Payer>(p =>
                p.FirstName == "New" &&
                p.LastName == "Client")), Times.Once);
            _mockClientRepo.Verify(r => r.AddAsync(It.Is<Client>(s =>
                s.FirstName == "New" &&
                s.LastName == "Client")), Times.Once);

            VerifyAction(InfoBarType.Success, isOpen: true, payersCount: 1, clientsCount: 1);
            var addedClient = _viewModel.Clients.First();
            Assert.AreEqual("New", addedClient.FirstName);
            Assert.AreEqual("Client", addedClient.LastName);
            Assert.AreNotEqual(Guid.Empty, addedClient.Id);
            var addedOption = _viewModel.Payers.First();
            Assert.AreEqual("New Client", addedOption.FullName);
            Assert.AreEqual("New Client", addedClient.PayerName);
        }

        [TestMethod]
        public async Task AddClientAsync_ValidInput_SavesExistingPayerAndUpdatesCollection()
        {
            var existingPayerId = Guid.NewGuid();
            _viewModel.Payers.Add(new PayerOption(existingPayerId, "Existing Payer"));

            // Act
            await _viewModel.AddClientAsync(CreateClientVm(firstName: "New", lastName: "Client", payerId: existingPayerId));

            // Assert
            _mockPayerRepo.Verify(r => r.AddAsync(It.IsAny<Payer>()), Times.Never);
            _mockClientRepo.Verify(r => r.AddAsync(It.Is<Client>(s =>
                s.FirstName == "New" &&
                s.LastName == "Client" &&
                s.PayerId == existingPayerId)), Times.Once);

            VerifyAction(InfoBarType.Success, isOpen: true, payersCount: 1, clientsCount: 1);
            var addedClient = _viewModel.Clients.First();
            Assert.AreEqual("New", addedClient.FirstName);
            Assert.AreEqual("Client", addedClient.LastName);
            Assert.AreEqual("Existing Payer", addedClient.PayerName);
        }

        // --- DeleteClientAsync Tests ---

        [TestMethod]
        public async Task DeleteClientAsync_WhenAlreadyBusy_AbortsAndSetsMessage()
        {
            // Arrange
            _viewModel.IsBusy = true;
            var itemToDelete = CreateClientVm(Guid.NewGuid(), "Client", "Name", Guid.NewGuid(), "Payer Name");

            // Act
            await _viewModel.DeleteClientAsync(itemToDelete.Id);

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, clientsCount: 0, payersCount: 0, isBusy: true);
            _mockClientRepo.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
        }

        [TestMethod]
        public async Task DeleteClientAsync_WhenDatabaseFails_CatchesExceptionAndLeavesListIntact()
        {
            // Arrange
            var targetId = Guid.NewGuid();
            var itemToDelete = CreateClientVm(targetId, "Client", "Name", Guid.NewGuid(), "Payer Name");
            _viewModel.Clients.Add(itemToDelete);

            _mockClientRepo.Setup(r => r.DeleteAsync(targetId))
                     .ThrowsAsync(new DbUpdateException("Constraint failed"));

            // Act
            await _viewModel.DeleteClientAsync(targetId);

            // Assert
            VerifyAction(InfoBarType.Error, isOpen: true, payersCount: 0, clientsCount: 1);
            _mockClientRepo.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Once);
        }

        [TestMethod]
        public async Task DeleteClientAsync_Valid_DeletesFromDatabaseAndRemovesFromUI()
        {
            // Arrange
            var payer = new PayerOption(Guid.NewGuid(), "Payer Name");
            var targetId = Guid.NewGuid();
            var itemToDelete = CreateClientVm(targetId, "Client", "Name", payer.Id, payer.FullName);
            var itemToKeep = CreateClientVm(Guid.NewGuid(), "Keep", "Client", payer.Id, payer.FullName);

            _viewModel.Clients.Add(itemToDelete);
            _viewModel.Clients.Add(itemToKeep);
            _viewModel.Payers.Add(payer);

            // Act
            await _viewModel.DeleteClientAsync(targetId);

            // Assert
            _mockClientRepo.Verify(r => r.DeleteAsync(targetId), Times.Once);
            VerifyAction(InfoBarType.Success, isOpen: true, clientsCount: 1, payersCount: 1);
            Assert.AreEqual("Keep Client", _viewModel.Clients[0].Name);
        }

        // --- UpdateClientAsync Tests ---

        [TestMethod]
        public async Task UpdateClientAsync_WhenAlreadyBusy_AbortsAndSetsMessage()
        {
            // Arrange
            _viewModel.IsBusy = true;

            // Act
            await _viewModel.UpdateClientAsync(CreateClientVm(Guid.NewGuid(), "Client", "Name", Guid.NewGuid()));

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, payersCount: 0, clientsCount: 0, isBusy: true);
            _mockClientRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(),
                It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task UpdateClientAsync_InvalidInput()
        {
            // Arrange
            _viewModel.IsBusy = false;

            // Act
            await _viewModel.UpdateClientAsync(CreateClientVm(Guid.NewGuid(), "", "", Guid.NewGuid()));

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, payersCount: 0, clientsCount: 0);
            _mockClientRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(),
                It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task UpdateClientAsync_MissingPayer_SetsWarningAndAborts()
        {
            await _viewModel.UpdateClientAsync(CreateClientVm(Guid.NewGuid(), "First", "Last", Guid.Empty));

            VerifyAction(InfoBarType.Warning, isOpen: true, payersCount: 0, clientsCount: 0);
            _mockClientRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(),
                It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task UpdateClientAsync_WhenDatabaseFails_CatchesException()
        {
            // Arrange
            var p1 = new PayerOption(Guid.NewGuid(), "Payer Name");
            var p2 = new PayerOption(Guid.NewGuid(), "Other Payer");
            var targetId = Guid.NewGuid();
            var originalItem = CreateClientVm(targetId, "Update", "Client", p1.Id, p1.FullName);
            var unrelatedItem = CreateClientVm(Guid.NewGuid(), "Keep", "Client", p1.Id, p1.FullName);

            _viewModel.Clients.Add(originalItem);
            _viewModel.Clients.Add(unrelatedItem);
            _viewModel.Payers.Add(p1);
            _viewModel.Payers.Add(p2);

            _mockClientRepo.Setup(r => r.UpdateAsync(targetId, p2.Id, "Client", "Name"))
                     .ThrowsAsync(new DbUpdateException("Update failed due to lock."));

            // Act
            await _viewModel.UpdateClientAsync(CreateClientVm(targetId, "Client", "Name", p2.Id));

            // Assert
            VerifyAction(InfoBarType.Error, isOpen: true, payersCount: 2, clientsCount: 2);
            _mockClientRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(),
                It.IsAny<string>()), Times.Once);
        }

        [TestMethod]
        public async Task UpdateClientAsync_HappyPath_UpdatesDatabaseAndUIItem()
        {
            // Arrange
            var p1 = new PayerOption(Guid.NewGuid(), "Payer Name");
            var p2 = new PayerOption(Guid.NewGuid(), "Other Payer");
            var targetId = Guid.NewGuid();
            var originalItem = CreateClientVm(targetId, "Update", "Client", p1.Id, p1.FullName);
            var unrelatedItem = CreateClientVm(Guid.NewGuid(), "Keep", "Client", p1.Id, p1.FullName);

            _viewModel.Clients.Add(originalItem);
            _viewModel.Clients.Add(unrelatedItem);
            _viewModel.Payers.Add(p1);
            _viewModel.Payers.Add(p2);

            // Act
            await _viewModel.UpdateClientAsync(CreateClientVm(targetId, " New ", " Name ", p2.Id));

            // Assert
            _mockClientRepo.Verify(r => r.UpdateAsync(targetId, p2.Id, "New", "Name"), Times.Once);
            VerifyAction(InfoBarType.Success, isOpen: true, clientsCount: 2, payersCount: 2);

            var updatedItem = _viewModel.Clients[0];
            Assert.AreEqual("New Name", updatedItem.Name);
            Assert.AreEqual(p2.Id, updatedItem.PayerId);
            Assert.AreEqual(p2.FullName, updatedItem.PayerName);

            // Unrelated item should be untouched
            Assert.AreEqual("Keep Client", _viewModel.Clients[1].Name);
        }
    }
}
