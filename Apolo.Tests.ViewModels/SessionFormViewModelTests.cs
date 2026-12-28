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
        private List<StudentOption> _students = null!;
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
            _students = data.StudentOptions;
            _services = data.ServiceSummaries;
            _specificationsToReturn = [];

            _formViewModel = new SessionFormViewModel(
                _localizerMock.Object,
                _mockUserProfileService.Object,
                _students,
                _services,
                _ => Task.FromResult(_specificationsToReturn));
        }

        [TestMethod]
        public void FillForm()
        {
            // Mode
            Assert.IsFalse(_formViewModel.IsEditMode);

            // Default student - empty (validation runs on construction)
            Assert.IsTrue(_formViewModel.OpenInfoBar);
            Assert.AreEqual(InfoBarType.Error, _formViewModel.InfoBarType);
            Assert.AreEqual(ResourceKeys.Common.SelectStudentValidation, _formViewModel.InfoMessage);
            Assert.IsNull(_formViewModel.SelectedStudent);
            Assert.IsNull(_formViewModel.SelectedSpecification);
            Assert.HasCount(11, _formViewModel.FilteredStudents);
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

            // Search student
            _formViewModel.StudentSearchText = "doe";
            Assert.HasCount(2, _formViewModel.FilteredStudents);
            _formViewModel.SelectedStudent = _formViewModel.FilteredStudents[0];
            Assert.IsNull(_formViewModel.InfoMessage);
            Assert.AreEqual(InfoBarType.Success, _formViewModel.InfoBarType);
            Assert.IsFalse(_formViewModel.OpenInfoBar);
            Assert.HasCount(1, _formViewModel.Specifications);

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
            var students = data.StudentOptions;
            var services = data.ServiceSummaries;

            var session = new SessionSummary(Guid.NewGuid(), new DateOnly(2024, 6, 10), "Math Tutoring - Alice", 45m, false, students[0].Id,
                "Alice Doe", null, string.Empty, true, 90, 30m, true, 5m, false, 10m, 0.5m, "Small note.");

            _formViewModel = new SessionFormViewModel(
                _localizerMock.Object,
                _mockUserProfileService.Object,
                students,
                services,
                session);
        }

        [TestMethod]
        public void FillForm()
        {
            // Mode
            Assert.IsTrue(_formViewModel.IsEditMode);

            // Default student - empty
            Assert.IsNull(_formViewModel.InfoMessage);
            Assert.AreEqual(InfoBarType.Success, _formViewModel.InfoBarType);
            Assert.IsFalse(_formViewModel.OpenInfoBar);
            Assert.IsNull(_formViewModel.SelectedStudent);
            Assert.IsNull(_formViewModel.SelectedSpecification);
            Assert.HasCount(0, _formViewModel.FilteredStudents);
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
