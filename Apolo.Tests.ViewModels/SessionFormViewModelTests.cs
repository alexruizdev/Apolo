using Models;
using Moq;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class SessionNewFormViewModelTests
    {
        private Mock<IUserProfileService> _mockUserProfileService = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;
        private List<ClientOption> _clients = null!;
        private List<ServiceSummary> _services = null!;
        private IEnumerable<SpecificationOption> _specificationsToReturn = [];
        private SessionFormViewModel _formViewModel = null!;

        [TestInitialize]
        public void TestInit()
        {
            _mockUserProfileService = new Mock<IUserProfileService>();
            _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(DummyData.Profile());

            _localizerMock = new Mock<IStringLocalizer>();
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>()))
                .Returns((string key) => key);
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>(), It.IsAny<object[]>()))
                .Returns((string key, object[] args) => args.Length > 0 ? $"{key}:{string.Join("|", args)}" : key);

            var data = new DummyData();
            _clients = data.ClientOptions;
            _services = data.ServiceSummaries;
            _specificationsToReturn = [];

            _formViewModel = new SessionFormViewModel(
                _localizerMock.Object,
                _mockUserProfileService.Object,
                _clients,
                _services,
                _ => Task.FromResult(_specificationsToReturn));
        }

        [TestMethod]
        public void FillForm()
        {
            // Mode
            Assert.IsFalse(_formViewModel.IsEditMode);

            // Default client & dates - empty (validation runs on construction)
            Assert.IsTrue(_formViewModel.OpenInfoBar);
            Assert.AreEqual(InfoBarType.Error, _formViewModel.InfoBarType);
            Assert.AreEqual(
                $"{ResourceKeys.Common.SelectClientValidation}{Environment.NewLine}{ResourceKeys.Sessions.SelectDateValidation}",
                _formViewModel.InfoMessage);
            Assert.IsNull(_formViewModel.SelectedClient);
            Assert.IsNull(_formViewModel.SelectedSpecification);
            Assert.HasCount(0, _formViewModel.SelectedDates);
            Assert.HasCount(11, _formViewModel.FilteredClients);
            Assert.IsFalse(_formViewModel.IsSpecificationEnabled);
            Assert.IsFalse(_formViewModel.IsPrimaryButtonEnabled);

            // Default service - first in the list
            Assert.IsNotNull(_formViewModel.SelectedService);
            Assert.AreEqual("Math Tutoring", _formViewModel.SelectedService.Name);
            Assert.AreEqual("Math Tutoring", _formViewModel.Session.Name);
            Assert.AreEqual(40m, _formViewModel.Session.BasePrice);
            Assert.AreEqual(60, _formViewModel.Session.DurationMinutes);
            Assert.IsFalse(_formViewModel.Session.IsOnline);
            Assert.IsFalse(_formViewModel.Session.IsWeekendOrHoliday);
            Assert.IsNull(_formViewModel.Session.Notes);

            // Get specifications
            var specification = new SpecificationOption(Guid.NewGuid(), "Exam Preparation Package - Alice",
                _formViewModel.Services[5].Id, 150m, 90, true, true);
            _specificationsToReturn = [specification];

            // Search client (date still unselected)
            _formViewModel.ClientSearchText = "doe";
            Assert.HasCount(2, _formViewModel.FilteredClients);
            _formViewModel.SelectedClient = _formViewModel.FilteredClients[0];
            Assert.AreEqual(ResourceKeys.Sessions.SelectDateValidation, _formViewModel.InfoMessage);
            Assert.AreEqual(InfoBarType.Error, _formViewModel.InfoBarType);
            Assert.IsTrue(_formViewModel.OpenInfoBar);
            Assert.HasCount(1, _formViewModel.Specifications);

            // Select date
            _formViewModel.SetSelectedDates([new DateOnly(2026, 1, 10)]);
            Assert.IsNull(_formViewModel.InfoMessage);
            Assert.AreEqual(InfoBarType.Success, _formViewModel.InfoBarType);
            Assert.IsFalse(_formViewModel.OpenInfoBar);

            // Select specification
            _formViewModel.SelectedSpecification = _formViewModel.Specifications[0];
            Assert.IsNotNull(_formViewModel.SelectedService);
            Assert.AreEqual("Exam Preparation Package", _formViewModel.SelectedService.Name);
            Assert.AreEqual("Exam Preparation Package", _formViewModel.Session.Name);
            Assert.AreEqual(150m, _formViewModel.Session.BasePrice);
            Assert.IsFalse(_formViewModel.Session.IsPricePerHour);
            Assert.AreEqual(0, _formViewModel.Session.DurationMinutes);
            Assert.IsTrue(_formViewModel.Session.IsOnline);
            Assert.IsTrue(_formViewModel.Session.IsWeekendOrHoliday);
            Assert.IsNull(_formViewModel.Session.Notes);

            Assert.IsTrue(_formViewModel.IsPrimaryButtonEnabled);

            // Error
            _formViewModel.SelectedService = null;
            Assert.IsNotNull(_formViewModel.InfoMessage); 
            Assert.AreEqual(InfoBarType.Error, _formViewModel.InfoBarType);
            Assert.IsTrue(_formViewModel.OpenInfoBar);

        }

        [TestMethod]
        public void SelectedDates_DefaultsToEmpty_AndSupportsMultiple()
        {
            Assert.HasCount(0, _formViewModel.SelectedDates);
            Assert.AreEqual($"{ResourceKeys.Sessions.SelectedDatesHeader}:0", _formViewModel.DatesHeader);

            _formViewModel.SelectedClient = _clients[0];
            _formViewModel.Session.Notes = "Shared note";

            var d1 = new DateOnly(2026, 1, 15);
            var d2 = new DateOnly(2026, 1, 8);
            var d3 = new DateOnly(2026, 1, 22);
            _formViewModel.SetSelectedDates([d1, d2, d3, d2]);

            Assert.HasCount(3, _formViewModel.SelectedDates);
            Assert.AreEqual(d2, _formViewModel.SelectedDates[0]);
            Assert.AreEqual(d1, _formViewModel.SelectedDates[1]);
            Assert.AreEqual(d3, _formViewModel.SelectedDates[2]);
            Assert.AreEqual($"{ResourceKeys.Sessions.SelectedDatesHeader}:3", _formViewModel.DatesHeader);
            Assert.IsTrue(_formViewModel.IsPrimaryButtonEnabled);

            var sessions = _formViewModel.GetSessionsToCreate();
            Assert.HasCount(3, sessions);
            Assert.AreEqual(3, sessions.Select(s => s.Id).Distinct().Count());
            CollectionAssert.AreEqual(new[] { d2, d1, d3 }, sessions.Select(s => s.Date).ToArray());
            foreach (var session in sessions)
            {
                Assert.AreEqual(_formViewModel.Session.Name, session.Name);
                Assert.AreEqual(_formViewModel.Session.ClientId, session.ClientId);
                Assert.AreEqual(_formViewModel.Session.BasePrice, session.BasePrice);
                Assert.AreEqual("Shared note", session.Notes);
            }
        }

        [TestMethod]
        public void SelectedDates_WhenEmpty_ShowsValidationError()
        {
            _formViewModel.SelectedClient = _clients[0];
            _formViewModel.SetSelectedDates([new DateOnly(2026, 1, 10)]);
            Assert.IsTrue(_formViewModel.IsPrimaryButtonEnabled);

            _formViewModel.SetSelectedDates([]);

            Assert.IsFalse(_formViewModel.IsPrimaryButtonEnabled);
            Assert.IsTrue(_formViewModel.OpenInfoBar);
            Assert.AreEqual(InfoBarType.Error, _formViewModel.InfoBarType);
            Assert.AreEqual(ResourceKeys.Sessions.SelectDateValidation, _formViewModel.InfoMessage);
        }
    }

    [TestClass]
    public class SessionEditFormViewModelTests
    {
        private Mock<IUserProfileService> _mockUserProfileService = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;
        private SessionFormViewModel _formViewModel = null!;

        [TestInitialize]
        public void TestInit()
        {
            _mockUserProfileService = new Mock<IUserProfileService>();
            _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(DummyData.Profile());

            _localizerMock = new Mock<IStringLocalizer>();
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>()))
                .Returns((string key) => key);
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>(), It.IsAny<object[]>()))
                .Returns((string key, object[] args) => args.Length > 0 ? $"{key}:{string.Join("|", args)}" : key);

            var data = new DummyData();
            var clients = data.ClientOptions;
            var services = data.ServiceSummaries;

            var session = new SessionSummary(Guid.NewGuid(), new DateOnly(2024, 6, 10), "Math Tutoring - Alice", 45m, false, clients[0].Id,
                "Alice Doe", null, string.Empty, true, 90, 30m, true, 5m, false, 10m, 0.5m, "Small note.");

            _formViewModel = new SessionFormViewModel(
                _localizerMock.Object,
                _mockUserProfileService.Object,
                clients,
                services,
                session);
        }

        [TestMethod]
        public void FillForm()
        {
            // Mode
            Assert.IsTrue(_formViewModel.IsEditMode);

            // Default client - empty
            Assert.IsNull(_formViewModel.InfoMessage);
            Assert.AreEqual(InfoBarType.Success, _formViewModel.InfoBarType);
            Assert.IsFalse(_formViewModel.OpenInfoBar);
            Assert.IsNull(_formViewModel.SelectedClient);
            Assert.IsNull(_formViewModel.SelectedSpecification);
            Assert.HasCount(0, _formViewModel.FilteredClients);
            Assert.HasCount(0, _formViewModel.Specifications);
            Assert.IsFalse(_formViewModel.IsSpecificationEnabled);
            Assert.IsTrue(_formViewModel.IsPrimaryButtonEnabled);

            // Default service - first in the list
            Assert.IsNull(_formViewModel.SelectedService);
            Assert.AreEqual("Math Tutoring - Alice", _formViewModel.Session.Name);
            Assert.AreEqual(30m, _formViewModel.Session.BasePrice);
            Assert.AreEqual(90, _formViewModel.Session.DurationMinutes);
            Assert.IsTrue(_formViewModel.Session.IsOnline);
            Assert.IsFalse(_formViewModel.Session.IsWeekendOrHoliday);
            Assert.AreEqual("Small note.", _formViewModel.Session.Notes);
            Assert.AreEqual(5m, _formViewModel.Session.TravelAllowance);
            Assert.AreEqual(10m, _formViewModel.Session.WeekendFee);
            Assert.AreEqual(new DateOnly(2024, 6, 10), _formViewModel.Session.Date);

            // Errors
            _formViewModel.Session.DurationMinutes = 0;
            Assert.AreEqual(InfoBarType.Error, _formViewModel.InfoBarType);
            Assert.IsTrue(_formViewModel.OpenInfoBar);
            _formViewModel.Session.DurationMinutes = 60;
            _formViewModel.Session.BasePrice = 0;
            Assert.AreEqual(InfoBarType.Error, _formViewModel.InfoBarType);
            _formViewModel.Session.BasePrice = 60;
            _formViewModel.Session.Name = "";
            Assert.AreEqual(InfoBarType.Error, _formViewModel.InfoBarType);
        }
    }
}
