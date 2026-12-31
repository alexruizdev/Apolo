using Apolo.ViewModels;
using Microsoft.EntityFrameworkCore;
using Models;
using Moq;
using Repository;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    public class SpecificationsViewModelBaseTests
    {
        protected Mock<ISpecificationRepository> _mockSpecificationRepo = null!;
        protected Mock<IClientRepository> _mockClientRepo = null!;
        protected Mock<IServiceRepository> _mockServiceRepo = null!;
        protected Mock<ISessionRepository> _mockSessionRepo = null!;
        protected Mock<IUserProfileService> _mockUserProfileService = null!;
        protected SpecificationsViewModel _viewModel = null!;
        protected Mock<IStringLocalizer> _localizerMock = null!;
        protected UserSetting TestProfile => new(DummyData.Profile());


        [TestInitialize]
        public virtual void TestInit()
        {
            _mockSpecificationRepo = new Mock<ISpecificationRepository>();
            _mockClientRepo = new Mock<IClientRepository>();
            _mockServiceRepo = new Mock<IServiceRepository>();
            _mockSessionRepo = new Mock<ISessionRepository>();
            _mockUserProfileService = new Mock<IUserProfileService>();
            _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(Models.DummyData.Profile());
            _localizerMock = new Mock<IStringLocalizer>();

            _viewModel = new SpecificationsViewModel(
                _mockSpecificationRepo.Object,
                _mockClientRepo.Object,
                _mockServiceRepo.Object,
                _mockSessionRepo.Object,
                _mockUserProfileService.Object,
                _localizerMock.Object);
        }
    }

    [TestClass]
    public class SpecificationsViewModelTests : SpecificationsViewModelBaseTests
    {
        void VerifyAction(InfoBarType severity, bool isOpen, int specCount, int clientsCount, int servicesCount, bool isBusy = false)
        {
            Assert.HasCount(specCount, _viewModel.Specifications);
            Assert.HasCount(clientsCount, _viewModel.Clients);
            Assert.HasCount(servicesCount, _viewModel.Services);
            Assert.AreEqual(isBusy, _viewModel.IsBusy);
            Assert.AreEqual(isOpen, _viewModel.OpenInfoBar);
            Assert.AreEqual(severity, _viewModel.InfoBarType);
        }

        // Get Service

        [TestMethod]
        public void GetService_InvalidId()
        {
            var exception = Assert.Throws<InvalidDataException>(() => _viewModel.GetService(Guid.NewGuid()));
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsNull(_viewModel.InfoMessage);
            Assert.IsFalse(_viewModel.OpenInfoBar);
        }

        [TestMethod]
        public void GetService()
        {
            var service = new ServiceSummary(Guid.NewGuid(), "Old Service", false, 30m);
            _viewModel.Services.Add(service);
            var (value, index) = _viewModel.GetService(service.Id);
            Assert.AreEqual(service.Name, value.Name);
            Assert.AreEqual(0, index);
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsNull(_viewModel.InfoMessage);
        }

        // Get specification

        [TestMethod]
        public void GetSpecification_InvalidId()
        {
            var exception = Assert.Throws<InvalidDataException>(() => _viewModel.GetSpecification(Guid.NewGuid()));
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsNull(_viewModel.InfoMessage);
            Assert.IsFalse(_viewModel.OpenInfoBar);
        }

        [TestMethod]
        public void GetSpecification()
        {
            var spec = new SpecificationSummary(Guid.NewGuid(), "Old Default", Guid.NewGuid(), 
                "Client", Guid.NewGuid(), "Service", 60, null, false, false, 0, 30m);
            _viewModel.Specifications.Add(new SpecificationViewModel(spec, TestProfile));
            var value = _viewModel.GetSpecification(spec.Id);
            Assert.AreEqual(spec.Name, value.Name);
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsNull(_viewModel.InfoMessage);
        }

        // Validate specification

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        public void ValidateSpecification_InvalidName(string? invalidName)
        {
            var spec = new SpecificationSummary(Guid.NewGuid(), "Old Default", Guid.NewGuid(), 
                "Client", Guid.NewGuid(), "Service", 60, null, false, false, 0, 30m);
            var vm = new SpecificationViewModel(spec, TestProfile) { Name = invalidName! };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.IsTrue(errors.Count > 0);
        }

        [TestMethod]
        public void ValidateSpecification_InvalidDuration()
        {
            var spec = new SpecificationSummary(Guid.NewGuid(), "Old Default", Guid.NewGuid(), 
                "Client", Guid.NewGuid(), "Service", 60, null, false, false, 0, 30m);
            var vm = new SpecificationViewModel(spec, TestProfile) { IsPricePerHour = true, DurationMinutes = -5 };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.IsTrue(errors.Count > 0);
        }

        [TestMethod]
        public void ValidateSpecification_InvalidPrice()
        {
            var spec = new SpecificationSummary(Guid.NewGuid(), "Old Default", Guid.NewGuid(), 
                "Client", Guid.NewGuid(), "Service", 60, null, false, false, 0, 30m);
            var vm = new SpecificationViewModel(spec, TestProfile) { Price = -10m };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.IsTrue(errors.Count > 0);
        }

        [TestMethod]
        public void ValidateSpecification_Valid()
        {
            var spec = new SpecificationSummary(Guid.NewGuid(), "Old Default", Guid.NewGuid(), 
                "Client", Guid.NewGuid(), "Service", 60, null, false, false, 0, 30m);
            var vm = new SpecificationViewModel(spec, TestProfile);
            var errors = vm.Validate(_localizerMock.Object);
            Assert.AreEqual(0, errors.Count);
        }

        [TestMethod]
        public void SpecificationViewModel_Initialization_WhenDurationZero_SplitsIntoNotPricePerHourAndZeroDuration()
        {
            var spec = new SpecificationSummary(Guid.NewGuid(), "Flat Rate Spec", Guid.NewGuid(),
                "Client", Guid.NewGuid(), "Service", 0, 50m, false, false, 0, 50m);
            var vm = new SpecificationViewModel(spec, TestProfile);
            Assert.IsFalse(vm.IsPricePerHour);
            Assert.AreEqual(0, vm.DurationMinutes);
        }

        [TestMethod]
        public void SpecificationViewModel_Initialization_WhenDurationNotNull_SplitsIntoPricePerHourAndDuration()
        {
            var spec = new SpecificationSummary(Guid.NewGuid(), "Hourly Spec", Guid.NewGuid(),
                "Client", Guid.NewGuid(), "Service", 45, 50m, false, false, 0, 50m);
            var vm = new SpecificationViewModel(spec, TestProfile);
            Assert.IsTrue(vm.IsPricePerHour);
            Assert.AreEqual(45, vm.DurationMinutes);
        }

        [TestMethod]
        public void SpecificationViewModel_GetSession_WhenIsPricePerHour_ReturnsDuration()
        {
            var spec = new SpecificationSummary(Guid.NewGuid(), "Hourly Spec", Guid.NewGuid(),
                "Client", Guid.NewGuid(), "Service", 60, 50m, false, false, 0, 50m);
            var vm = new SpecificationViewModel(spec, TestProfile) { IsPricePerHour = true, DurationMinutes = 60 };
            var session = vm.GetSession(DateOnly.FromDateTime(DateTime.Today), null);
            Assert.AreEqual(60, session.DurationMinutes);
        }

        [TestMethod]
        public void SpecificationViewModel_GetSession_WhenNotPricePerHour_ReturnsNullDuration()
        {
            var spec = new SpecificationSummary(Guid.NewGuid(), "Flat Spec", Guid.NewGuid(),
                "Client", Guid.NewGuid(), "Service", 0, 50m, false, false, 0, 50m);
            var vm = new SpecificationViewModel(spec, TestProfile) { IsPricePerHour = false, DurationMinutes = 60 };
            var session = vm.GetSession(DateOnly.FromDateTime(DateTime.Today), null);
            Assert.IsNull(session.DurationMinutes);
        }

        [TestMethod]
        public void SpecificationViewModel_GetSpec_WhenNotPricePerHour_ReturnsNullDuration()
        {
            var spec = new SpecificationSummary(Guid.NewGuid(), "Flat Spec", Guid.NewGuid(),
                "Client", Guid.NewGuid(), "Service", 60, 50m, false, false, 0, 50m);
            var vm = new SpecificationViewModel(spec, TestProfile) { IsPricePerHour = false, DurationMinutes = 60 };
            var result = vm.GetSpec();
            Assert.IsNull(result.DurationMinutes);
        }

        [TestMethod]
        public void SpecificationViewModel_ToSummary_WhenNotPricePerHour_ReturnsZeroDuration()
        {
            var spec = new SpecificationSummary(Guid.NewGuid(), "Flat Spec", Guid.NewGuid(),
                "Client", Guid.NewGuid(), "Service", 60, 50m, false, false, 0, 50m);
            var vm = new SpecificationViewModel(spec, TestProfile) { IsPricePerHour = false, DurationMinutes = 60 };
            var summary = vm.ToSummary();
            Assert.AreEqual(0, summary.DurationMinutes);
        }

        [TestMethod]
        public void ValidateSpecification_FlatRateWithZeroDuration_IsValid()
        {
            var spec = new SpecificationSummary(Guid.NewGuid(), "Flat Spec", Guid.NewGuid(),
                "Client", Guid.NewGuid(), "Service", 0, 50m, false, false, 0, 50m);
            var vm = new SpecificationViewModel(spec, TestProfile) { IsPricePerHour = false, DurationMinutes = 0 };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.AreEqual(0, errors.Count);
        }

        [TestMethod]
        public void ValidateSpecification_PricePerHourWithZeroDuration_IsInvalid()
        {
            var spec = new SpecificationSummary(Guid.NewGuid(), "Hourly Spec", Guid.NewGuid(),
                "Client", Guid.NewGuid(), "Service", 60, 50m, false, false, 0, 50m);
            var vm = new SpecificationViewModel(spec, TestProfile) { IsPricePerHour = true, DurationMinutes = 0 };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.IsTrue(errors.Count > 0);
        }

        [TestMethod]
        public void SpecificationViewModel_Initialization_CalculatesFinalPrice_WhenPriceIsNull_UsesServicePrice()
        {
            // When Price is null: BasePrice = ServicePrice (50). Not online -> TravelAllowance (+10). Not weekend -> 0. Duration null (flat) -> 60.
            var spec = new SpecificationSummary(Guid.NewGuid(), "Spec", Guid.NewGuid(),
                "Client", Guid.NewGuid(), "Service", 0, null, false, false, 0, 50m);
            var vm = new SpecificationViewModel(spec, TestProfile);

            Assert.IsNull(vm.Price);
            Assert.AreEqual(60m, vm.FinalPrice);
        }

        [TestMethod]
        public void SpecificationViewModel_Initialization_CalculatesFinalPrice_WhenPriceIsNotNull_UsesSpecificationPrice()
        {
            // When Price is 40: BasePrice = Price (40). Online -> TravelAllowance (0). Weekend -> WeekendFee (+20). Flat -> 60.
            var spec = new SpecificationSummary(Guid.NewGuid(), "Spec", Guid.NewGuid(),
                "Client", Guid.NewGuid(), "Service", 0, 40m, true, true, 0, 50m);
            var vm = new SpecificationViewModel(spec, TestProfile);

            Assert.AreEqual(40m, vm.Price);
            Assert.AreEqual(60m, vm.FinalPrice);
        }

        [TestMethod]
        public void SpecificationViewModel_RecalculatePrice_WhenPropertiesChange()
        {
            var spec = new SpecificationSummary(Guid.NewGuid(), "Spec", Guid.NewGuid(),
                "Client", Guid.NewGuid(), "Service", 60, null, true, false, 0, 60m);
            var vm = new SpecificationViewModel(spec, TestProfile);
            // 60m hourly, 60 min, online, not weekend -> 60m
            Assert.AreEqual(60m, vm.FinalPrice);

            // Change price
            vm.Price = 80m;
            Assert.AreEqual(80m, vm.FinalPrice);

            // Change duration to 30 min (0.5 hour) -> 40m
            vm.DurationMinutes = 30;
            Assert.AreEqual(40m, vm.FinalPrice);

            // Set to in-person (IsOnline = false) -> +10 TravelAllowance -> 50m
            vm.IsOnline = false;
            Assert.AreEqual(50m, vm.FinalPrice);

            // Set to weekend -> +20 WeekendFee to hourly rate before duration
            // (80 + 20) * 30/60 + 10 travel = 50 + 10 = 60m
            vm.IsWeekendOrHoliday = true;
            Assert.AreEqual(60m, vm.FinalPrice);

            // Reset Price to null -> falls back to ServicePrice (60m)
            // (60 + 20) * 30/60 + 10 travel = 40 + 10 = 50m
            vm.Price = null;
            Assert.AreEqual(50m, vm.FinalPrice);
        }

        // --- LoadAsync Tests ---

        [TestMethod]
        public async Task LoadAsync_WhenAlreadyBusy()
        {
            _viewModel.IsBusy = true;

            await _viewModel.LoadAsync();

            VerifyAction(InfoBarType.Warning, isOpen: true, specCount: 0, clientsCount: 0, servicesCount: 0, isBusy: true);
            _mockClientRepo.Verify(r => r.GetClientOptionsAsync(), Times.Never);
            _mockServiceRepo.Verify(r => r.GetServicesAsync(), Times.Never);
            _mockSpecificationRepo.Verify(r => r.GetSpecificationsAsync(), Times.Never);
        }

        [TestMethod]
        public async Task LoadAsync_ValidInput_PopulatesCollection()
        {
            var firstClientLoad = new List<ClientOption>
            {
                new(Guid.NewGuid(), "Old Man"),
                new(Guid.NewGuid(), "Old Kid")
            };
            var secondClientLoad = new List<ClientOption>
            {
                new(Guid.NewGuid(), "New Man"),
                new(Guid.NewGuid(), "New Kid")
            };
            var firstServiceLoad = new List<ServiceSummary>
            {
                new(Guid.NewGuid(), "Old Service", false, 30m),
                new(Guid.NewGuid(), "Old Contract", false, 30m)
            };
            var secondServiceLoad = new List<ServiceSummary>
            {
                new(Guid.NewGuid(), "New Service", true, 50m),
                new(Guid.NewGuid(), "New Contract", true, 50m)
            };
            var firstSpecificationLoad = new List<SpecificationSummary>
            {
                new(Guid.NewGuid(), "Old Default", firstClientLoad[0].Id, firstClientLoad[0].FullName, firstServiceLoad[0].Id, firstServiceLoad[0].Name, 60, null, false, false, 0, 30m),
                new(Guid.NewGuid(), "Old Spec", firstClientLoad[1].Id, firstClientLoad[1].FullName, firstServiceLoad[1].Id, firstServiceLoad[1].Name, 60, null, false, false, 0, 30m)
            };
            var secondSpecificationLoad = new List<SpecificationSummary>
            {
                new(Guid.NewGuid(), "New Default", secondClientLoad[0].Id, secondClientLoad[0].FullName, secondServiceLoad[0].Id, secondServiceLoad[0].Name, 90, 50m, true, true, 0, 50m),
                new(Guid.NewGuid(), "New Spec", secondClientLoad[1].Id, secondClientLoad[1].FullName, secondServiceLoad[1].Id, secondServiceLoad[1].Name, 90, 50m, true, true, 0, 50m)
            };

            _mockClientRepo.SetupSequence(r => r.GetClientOptionsAsync())
             .ReturnsAsync(firstClientLoad)
             .ReturnsAsync(secondClientLoad);

            _mockServiceRepo.SetupSequence(r => r.GetServicesAsync())
             .ReturnsAsync(firstServiceLoad)
             .ReturnsAsync(secondServiceLoad);

            _mockSpecificationRepo.SetupSequence(r => r.GetSpecificationsAsync())
             .ReturnsAsync(firstSpecificationLoad)
             .ReturnsAsync(secondSpecificationLoad);

            await _viewModel.LoadAsync();
            await _viewModel.LoadAsync();

            // 1. Verify repository was called with correct data
            _mockClientRepo.Verify(r => r.GetClientOptionsAsync(), Times.Exactly(2));
            _mockServiceRepo.Verify(r => r.GetServicesAsync(), Times.Exactly(2));
            _mockSpecificationRepo.Verify(r => r.GetSpecificationsAsync(), Times.Exactly(2));

            // 2. Verify the UI collection was updated correctly
            VerifyAction(InfoBarType.Success, isOpen: false, specCount: 2, clientsCount: 2, servicesCount: 2);
            var addedClient = _viewModel.Clients.First();
            var addedService = _viewModel.Services.First();
            var addedSpecification = _viewModel.Specifications.First();
            Assert.AreEqual("New Man", addedClient.FullName);
            Assert.AreEqual("New Service", addedService.Name);
            Assert.AreEqual("New Default", addedSpecification.Name);
        }

        [TestMethod]
        public async Task LoadAsync_EmptyRepository_ResultingCollectionIsEmpty()
        {
            _mockClientRepo.SetupSequence(r => r.GetClientOptionsAsync())
                .ReturnsAsync([]);
            _mockServiceRepo.SetupSequence(r => r.GetServicesAsync())
                .ReturnsAsync([]);
            _mockSpecificationRepo.SetupSequence(r => r.GetSpecificationsAsync())
                .ReturnsAsync([]);

            await _viewModel.LoadAsync();

            _mockClientRepo.Verify(r => r.GetClientOptionsAsync(), Times.Once);
            _mockServiceRepo.Verify(r => r.GetServicesAsync(), Times.Once);
            _mockSpecificationRepo.Verify(r => r.GetSpecificationsAsync(), Times.Once);

            VerifyAction(InfoBarType.Success, isOpen: false, specCount: 0, clientsCount: 0, servicesCount: 0);
        }

        // --- Refresh specifications Tests ---

        [TestMethod]
        public async Task RefreshSpecificationsAsync_WhenAlreadyBusy()
        {
            _viewModel.IsBusy = true;

            await _viewModel.RefreshSpecifications();

            VerifyAction(InfoBarType.Warning, isOpen: true, specCount: 0, clientsCount: 0, servicesCount: 0, isBusy: true);
            _mockSpecificationRepo.Verify(r => r.GetSpecificationsAsync(), Times.Never);
        }

        [TestMethod]
        public async Task RefreshSpecificationsAsync()
        {
            var firstSpecificationLoad = new List<SpecificationSummary>
            {
                new(Guid.NewGuid(), "Spec 1", Guid.NewGuid(), "Client 1", Guid.NewGuid(), "Service 1", 60, null, false, false, 1, 30m),
                new(Guid.NewGuid(), "Spec 2", Guid.NewGuid(), "Client 2", Guid.NewGuid(), "Service 2", 60, null, false, false, 3, 30m)
            };

            _mockSpecificationRepo.SetupSequence(r => r.GetSpecificationsAsync())
             .ReturnsAsync(firstSpecificationLoad);

            await _viewModel.RefreshSpecifications();

            VerifyAction(InfoBarType.Success, isOpen: false, specCount: 2, clientsCount: 0, servicesCount: 0);
            _mockSpecificationRepo.Verify(r => r.GetSpecificationsAsync(), Times.Once);
        }

        // --- AddSpecificationAsync Tests ---

        private SpecificationViewModel CreateTestSpecVm(Guid clientId, Guid serviceId, string name = "Specification", int duration = 60, decimal? price = null)
        {
            var summary = new SpecificationSummary(Guid.NewGuid(), name, clientId, "Old Man", serviceId, "New Service", duration, price, false, false, 0, 50m);
            return new SpecificationViewModel(summary, TestProfile);
        }

        [TestMethod]
        public async Task AddSpecificationAsync_WhenAlreadyBusy()
        {
            _viewModel.IsBusy = true;
            var specVm = CreateTestSpecVm(Guid.NewGuid(), Guid.NewGuid());

            await _viewModel.AddSpecificationAsync(specVm);

            VerifyAction(InfoBarType.Warning, isOpen: true, specCount: 0, clientsCount: 0, servicesCount: 0, isBusy: true);
            _mockSpecificationRepo.Verify(r => r.AddSpecificationAsync(It.IsAny<Specification>()), Times.Never);
        }

        [TestMethod]
        public async Task AddSpecificationAsync_WhenSpecificationRepositoryThrows()
        {
            var service = new ServiceSummary(Guid.NewGuid(), "New Service", true, 50m);
            var client = new ClientOption(Guid.NewGuid(), "Old Man");
            _viewModel.Services.Add(service);
            _viewModel.Clients.Add(client);
            var specVm = CreateTestSpecVm(client.Id, service.Id);

            _mockSpecificationRepo.Setup(r => r.AddSpecificationAsync(It.IsAny<Specification>()))
                     .ThrowsAsync(new DbUpdateException("Database connection lost."));

            await _viewModel.AddSpecificationAsync(specVm);

            VerifyAction(InfoBarType.Error, isOpen: true, specCount: 0, clientsCount: 1, servicesCount: 1);
            _mockSpecificationRepo.Verify(r => r.AddSpecificationAsync(It.IsAny<Specification>()), Times.Once);
        }

        [TestMethod]
        public async Task AddSpecificationAsync_ValidInput()
        {
            var service = new ServiceSummary(Guid.NewGuid(), "New Service", true, 50m);
            var client = new ClientOption(Guid.NewGuid(), "Old Man");
            _viewModel.Services.Add(service);
            _viewModel.Clients.Add(client);
            var specVm = CreateTestSpecVm(client.Id, service.Id);

            await _viewModel.AddSpecificationAsync(specVm);

            VerifyAction(InfoBarType.Success, isOpen: true, specCount: 1, clientsCount: 1, servicesCount: 1);
            _mockSpecificationRepo.Verify(r => r.AddSpecificationAsync(It.IsAny<Specification>()), Times.Once);

            var addedSpecification = _viewModel.Specifications.First();
            Assert.AreEqual("Specification", addedSpecification.Name);
            Assert.AreEqual(client.Id, addedSpecification.ClientId);
            Assert.AreEqual(client.FullName, addedSpecification.ClientName);
            Assert.AreEqual(service.Id, addedSpecification.ServiceId);
            Assert.AreEqual(service.Name, addedSpecification.ServiceName);
            Assert.AreEqual(60, addedSpecification.DurationMinutes);
            Assert.IsNull(addedSpecification.Price);
            Assert.IsFalse(addedSpecification.IsOnline);
            Assert.IsFalse(addedSpecification.IsWeekendOrHoliday);
        }

        // --- DeleteSpecificationAsync Tests ---

        [TestMethod]
        public async Task DeleteSpecificationAsync_WhenAlreadyBusy_AbortsAndSetsMessage()
        {
            // Arrange
            var service = new ServiceSummary(Guid.NewGuid(), "Service", true, 50m);
            var client = new ClientOption(Guid.NewGuid(), "Client");
            var itemToDelete = new SpecificationSummary(Guid.NewGuid(), "Spec", client.Id,
                client.FullName, service.Id, service.Name, 60, null, false, false, 0, 50m);
            _viewModel.IsBusy = true;
            _viewModel.Services.Add(service);
            _viewModel.Clients.Add(client);
            _viewModel.Specifications.Add(new SpecificationViewModel(itemToDelete, TestProfile));

            // Act
            await _viewModel.DeleteSpecificationAsync(itemToDelete.Id);

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, clientsCount: 1, servicesCount: 1, specCount: 1, isBusy: true);
            _mockSpecificationRepo.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
        }

        [TestMethod]
        public async Task DeleteSpecificationAsync_WhenDatabaseFails_CatchesExceptionAndLeavesListIntact()
        {
            // Arrange
            var service = new ServiceSummary(Guid.NewGuid(), "Service", true, 50m);
            var client = new ClientOption(Guid.NewGuid(), "Client");
            var itemToDelete = new SpecificationSummary(Guid.NewGuid(), "Spec", client.Id,
                client.FullName, service.Id, service.Name, 60, null, false, false, 0, 50m);

            _viewModel.Services.Add(service);
            _viewModel.Clients.Add(client);
            _viewModel.Specifications.Add(new SpecificationViewModel(itemToDelete, TestProfile));

            _mockSpecificationRepo.Setup(r => r.DeleteAsync(itemToDelete.Id))
                     .ThrowsAsync(new DbUpdateException("Constraint failed."));

            // Act
            await _viewModel.DeleteSpecificationAsync(itemToDelete.Id);

            // Assert
            VerifyAction(InfoBarType.Error, isOpen: true, clientsCount: 1, servicesCount: 1, specCount: 1);
            _mockSpecificationRepo.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Once);
        }

        [TestMethod]
        public async Task DeleteSpecificationAsync_Valid_DeletesFromDatabaseAndRemovesFromUI()
        {
            // Arrange
            var service = new ServiceSummary(Guid.NewGuid(), "Service", true, 50m);
            var client = new ClientOption(Guid.NewGuid(), "Client");
            var itemToDelete = new SpecificationSummary(Guid.NewGuid(), "Spec", client.Id,
                client.FullName, service.Id, service.Name, 60, null, false, false, 0, 50m);
            var itemToKeep = new SpecificationSummary(Guid.NewGuid(), "Spec to keep", client.Id,
                client.FullName, service.Id, service.Name, 90, 35m, true, true, 0, 50m);

            _viewModel.Services.Add(service);
            _viewModel.Clients.Add(client);
            _viewModel.Specifications.Add(new SpecificationViewModel(itemToDelete, TestProfile));
            _viewModel.Specifications.Add(new SpecificationViewModel(itemToKeep, TestProfile));

            // Act
            await _viewModel.DeleteSpecificationAsync(itemToDelete.Id);

            // Assert
            VerifyAction(InfoBarType.Success, isOpen: true, clientsCount: 1, servicesCount: 1, specCount: 1);
            _mockSpecificationRepo.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Once);
            Assert.AreEqual("Spec to keep", _viewModel.Specifications[0].Name);
        }

        // --- UpdateSpecificationAsync Tests ---

        private void ArrangeForUpdateTests(Guid targetId, Guid service2Id)
        {
            var service1 = new ServiceSummary(Guid.NewGuid(), "Service1", true, 50m);
            var service2 = new ServiceSummary(service2Id, "Service2", false, 90m);
            var client = new ClientOption(Guid.NewGuid(), "Client");
            var originalItem = new SpecificationSummary(targetId, "Spec", client.Id,
                client.FullName, service1.Id, service1.Name, 60, null, false, false, 0, 50m);
            var unrelatedItem = new SpecificationSummary(Guid.NewGuid(), "Keep Specification", client.Id,
                client.FullName, service1.Id, service1.Name, 60, null, false, false, 0, 50m);

            _viewModel.Clients.Add(client);
            _viewModel.Services.Add(service1);
            _viewModel.Services.Add(service2);
            _viewModel.Specifications.Add(new SpecificationViewModel(originalItem, TestProfile));
            _viewModel.Specifications.Add(new SpecificationViewModel(unrelatedItem, TestProfile));
        }

        [TestMethod]
        public async Task UpdateSpecificationAsync_WhenAlreadyBusy_AbortsAndSetsMessage()
        {
            var targetId = Guid.NewGuid();
            var service2Id = Guid.NewGuid();
            ArrangeForUpdateTests(targetId, service2Id);
            _viewModel.IsBusy = true;
            var spec = _viewModel.Specifications[0];

            await _viewModel.UpdateSpecificationAsync(spec);

            VerifyAction(InfoBarType.Warning, isOpen: true, clientsCount: 1, servicesCount: 2, specCount: 2, isBusy: true);
            _mockSpecificationRepo.Verify(r => r.UpdateAsync(It.IsAny<Specification>()), Times.Never);
        }

        [TestMethod]
        public async Task UpdateSpecificationAsync_WhenDatabaseFails()
        {
            var targetId = Guid.NewGuid();
            var service2Id = Guid.NewGuid();
            ArrangeForUpdateTests(targetId, service2Id);
            var spec = _viewModel.Specifications[0];
            spec.Name = "Updated Name";

            _mockSpecificationRepo.Setup(r => r.UpdateAsync(It.IsAny<Specification>()))
                .ThrowsAsync(new DbUpdateException("DB error"));

            await _viewModel.UpdateSpecificationAsync(spec);

            VerifyAction(InfoBarType.Error, isOpen: true, clientsCount: 1, servicesCount: 2, specCount: 2);
            _mockSpecificationRepo.Verify(r => r.UpdateAsync(It.IsAny<Specification>()), Times.Once);
        }

        [TestMethod]
        public async Task UpdateSpecificationAsync_HappyPath_UpdatesDatabaseAndReplacesUIItem()
        {
            var targetId = Guid.NewGuid();
            var service2Id = Guid.NewGuid();
            ArrangeForUpdateTests(targetId, service2Id);
            var spec = _viewModel.Specifications[0];
            spec.Name = "Updated Name";

            await _viewModel.UpdateSpecificationAsync(spec);

            VerifyAction(InfoBarType.Success, isOpen: true, clientsCount: 1, servicesCount: 2, specCount: 2);
            _mockSpecificationRepo.Verify(r => r.UpdateAsync(It.Is<Specification>(s => s.Id == targetId && s.Name == "Updated Name")), Times.Once);
            Assert.AreEqual("Updated Name", _viewModel.Specifications[0].Name);
            Assert.AreEqual("Keep Specification", _viewModel.Specifications[1].Name);
        }

        // --- AddSessionsAsync Tests ---

        [TestMethod]
        public async Task AddSessionsAsync_WhenAlreadyBusy()
        {
            var session = new SessionViewModel(Helper.NewSession());
            _viewModel.IsBusy = true;

            await _viewModel.AddSessionsAsync([session]);

            VerifyAction(InfoBarType.Warning, isOpen: true, specCount: 0, clientsCount: 0, servicesCount: 0, isBusy: true);
            _mockSessionRepo.Verify(r => r.AddSessionsAsync(It.IsAny<IEnumerable<Session>>()), Times.Never);
            _mockSpecificationRepo.Verify(r => r.GetSpecificationsAsync(), Times.Never);
        }

        [TestMethod]
        public async Task AddSessionsAsync_WhenDatabaseFails_SetsErrorInfoBar()
        {
            var session = new SessionViewModel(Helper.NewSession());
            _mockSessionRepo.Setup(r => r.AddSessionsAsync(It.IsAny<IEnumerable<Session>>()))
                .ThrowsAsync(new DbUpdateException("Constraint failed."));

            await _viewModel.AddSessionsAsync([session]);

            VerifyAction(InfoBarType.Error, isOpen: true, specCount: 0, clientsCount: 0, servicesCount: 0);
            _mockSessionRepo.Verify(r => r.AddSessionsAsync(It.IsAny<IEnumerable<Session>>()), Times.Once);
            _mockSpecificationRepo.Verify(r => r.GetSpecificationsAsync(), Times.Never);
        }

        [TestMethod]
        public async Task AddSessionsAsync_ValidInput_RefreshesSpecificationsAndShowsSuccessInfoBar()
        {
            var session = new SessionViewModel(Helper.NewSession()) { Name = "Tutoring" };
            var refreshedSpecs = new List<SpecificationSummary>
            {
                new(Guid.NewGuid(), "Spec 1", Guid.NewGuid(), "Client 1", Guid.NewGuid(), "Service 1", 60, null, false, false, 2, 30m)
            };
            _mockSpecificationRepo.Setup(r => r.GetSpecificationsAsync())
                .ReturnsAsync(refreshedSpecs);

            await _viewModel.AddSessionsAsync([session]);

            VerifyAction(InfoBarType.Success, isOpen: true, specCount: 1, clientsCount: 0, servicesCount: 0);
            Assert.IsFalse(string.IsNullOrEmpty(_viewModel.InfoMessage));
            Assert.AreEqual(2, _viewModel.Specifications[0].UsageCount);
            _mockSessionRepo.Verify(r => r.AddSessionsAsync(It.Is<IEnumerable<Session>>(list => list.Count() == 1)), Times.Once);
            _mockSpecificationRepo.Verify(r => r.GetSpecificationsAsync(), Times.Once);
        }

        [TestMethod]
        public async Task AddSessionsAsync_ValidInput_AddsAllAndRefreshesSpecifications()
        {
            var sessions = new[]
            {
                new SessionViewModel(Helper.NewSession()) { Name = "Tutoring", Date = new DateOnly(2026, 3, 1) },
                new SessionViewModel(Helper.NewSession()) { Name = "Tutoring", Date = new DateOnly(2026, 3, 8) }
            };
            var refreshedSpecs = new List<SpecificationSummary>
            {
                new(Guid.NewGuid(), "Spec 1", Guid.NewGuid(), "Client 1", Guid.NewGuid(), "Service 1", 60, null, false, false, 3, 30m)
            };
            _mockSpecificationRepo.Setup(r => r.GetSpecificationsAsync())
                .ReturnsAsync(refreshedSpecs);

            await _viewModel.AddSessionsAsync(sessions);

            VerifyAction(InfoBarType.Success, isOpen: true, specCount: 1, clientsCount: 0, servicesCount: 0);
            _mockSessionRepo.Verify(r => r.AddSessionsAsync(It.Is<IEnumerable<Session>>(list => list.Count() == 2)), Times.Once);
            _mockSpecificationRepo.Verify(r => r.GetSpecificationsAsync(), Times.Once);
        }

        // --- CreateSessionFromSpecificationAsync Tests ---

        private void ArrangeForCreateSessionTests(Guid targetId, Guid clientId, bool hasPrice = false)
        {
            var service = new ServiceSummary(Guid.NewGuid(), "Service", true, 50m);
            var client = new ClientOption(clientId, "Client");
            var spec = new SpecificationSummary(targetId, "Spec", client.Id,
                client.FullName, service.Id, service.Name,
                60, hasPrice ? 60m : null, false, false, 0, 50m);

            _viewModel.Clients.Add(client);
            _viewModel.Services.Add(service);
            _viewModel.Specifications.Add(new SpecificationViewModel(spec, TestProfile));
        }

        [TestMethod]
        public async Task CreateSessionFromSpecificationAsync_WhenAlreadyBusy()
        {
            var targetId = Guid.NewGuid();
            var clientId = Guid.NewGuid();
            ArrangeForCreateSessionTests(targetId, clientId);
            var spec = _viewModel.Specifications[0];

            _viewModel.IsBusy = true;

            await _viewModel.CreateSessionFromSpecificationAsync(spec, DateOnly.FromDateTime(DateTime.Today), "notes");

            VerifyAction(InfoBarType.Warning, isOpen: true, clientsCount: 1, servicesCount: 1, specCount: 1, isBusy: true);
            _mockSessionRepo.Verify(r => r.AddSessionsAsync(It.IsAny<IEnumerable<Session>>()), Times.Never);
            _mockSpecificationRepo.Verify(r => r.IncrementUsageAsync(It.IsAny<Guid>()), Times.Never);
        }

        [TestMethod]
        public async Task CreateSessionFromSpecificationAsync_WhenDatabaseFails_CatchesExceptionAndLeavesListIntact()
        {
            var targetId = Guid.NewGuid();
            var clientId = Guid.NewGuid();
            ArrangeForCreateSessionTests(targetId, clientId);
            var spec = _viewModel.Specifications[0];

            _mockSessionRepo.Setup(r => r.AddSessionsAsync(It.IsAny<IEnumerable<Session>>()))
                .ThrowsAsync(new DbUpdateException("Constraint failed."));

            await _viewModel.CreateSessionFromSpecificationAsync(spec, DateOnly.FromDateTime(DateTime.Today), "notes");

            VerifyAction(InfoBarType.Error, isOpen: true, clientsCount: 1, servicesCount: 1, specCount: 1);
            _mockSessionRepo.Verify(r => r.AddSessionsAsync(It.IsAny<IEnumerable<Session>>()), Times.Once);
            _mockSpecificationRepo.Verify(r => r.IncrementUsageAsync(It.IsAny<Guid>()), Times.Never);
        }

        [TestMethod]
        public async Task CreateSessionFromSpecificationAsync_ValidPath_NoSpecPrice()
        {
            var targetId = Guid.NewGuid();
            var clientId = Guid.NewGuid();
            ArrangeForCreateSessionTests(targetId, clientId, hasPrice: false);
            var spec = _viewModel.Specifications[0];
            var date = DateOnly.FromDateTime(new DateTime(1993, 8, 17));

            await _viewModel.CreateSessionFromSpecificationAsync(spec, date, "notes");

            VerifyAction(InfoBarType.Success, isOpen: true, clientsCount: 1, servicesCount: 1, specCount: 1);
            _mockSessionRepo.Verify(r => r.AddSessionsAsync(It.Is<IEnumerable<Session>>(list => list.Single().Name == "Spec" && list.Single().ClientId == clientId && list.Single().Date == date && list.Single().BasePrice == 50m)), Times.Once);
            _mockSpecificationRepo.Verify(r => r.IncrementUsageAsync(targetId), Times.Once);
        }

        [TestMethod]
        public async Task CreateSessionFromSpecificationAsync_ValidPath_SpecPrice()
        {
            var targetId = Guid.NewGuid();
            var clientId = Guid.NewGuid();
            ArrangeForCreateSessionTests(targetId, clientId, hasPrice: true);
            var spec = _viewModel.Specifications[0];
            var date = DateOnly.FromDateTime(new DateTime(1993, 8, 17));

            await _viewModel.CreateSessionFromSpecificationAsync(spec, date, "notes");

            VerifyAction(InfoBarType.Success, isOpen: true, clientsCount: 1, servicesCount: 1, specCount: 1);
            _mockSessionRepo.Verify(r => r.AddSessionsAsync(It.Is<IEnumerable<Session>>(list => list.Single().Name == "Spec" && list.Single().ClientId == clientId && list.Single().Date == date && list.Single().BasePrice == 60m)), Times.Once);
            _mockSpecificationRepo.Verify(r => r.IncrementUsageAsync(targetId), Times.Once);
        }
    }
}
