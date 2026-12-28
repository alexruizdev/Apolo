using Models;
using Moq;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class SpecificationNewFormViewModelTests
    {
        private Mock<IUserProfileService> _mockUserProfileService = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;
        private SpecificationFormViewModel _formViewModel = null!;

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

            _formViewModel = new SpecificationFormViewModel(
                _localizerMock.Object,
                _mockUserProfileService.Object,
                data.StudentOptions,
                data.ServiceSummaries);
        }
        
        [TestMethod]
        public void FillForm()
        {
            // Mode
            Assert.IsFalse(_formViewModel.IsEditMode);

            // Default values (validation runs on construction)
            Assert.IsNotNull(_formViewModel.InfoMessage);
            Assert.AreEqual(InfoBarType.Error, _formViewModel.InfoBarType);
            Assert.IsTrue(_formViewModel.OpenInfoBar);

            Assert.IsTrue(string.IsNullOrWhiteSpace(_formViewModel.Specification.Name));
            Assert.IsNull(_formViewModel.SelectedService);
            Assert.IsNull(_formViewModel.SelectedStudent);
            Assert.IsTrue(string.IsNullOrWhiteSpace(_formViewModel.StudentSearchText));
            Assert.HasCount(11, _formViewModel.FilteredStudents);
            Assert.HasCount(11, _formViewModel.Students);
            Assert.HasCount(6, _formViewModel.Services);

            Assert.IsNull(_formViewModel.Specification.Price);
            Assert.IsFalse(_formViewModel.Specification.IsPricePerHour);
            Assert.IsFalse(_formViewModel.Specification.IsOnline);
            Assert.IsFalse(_formViewModel.Specification.IsWeekendOrHoliday);

            // Fill form
            _formViewModel.Specification.Name = "Weekend";
            Assert.DoesNotContain(ResourceKeys.Common.SpecificationNameValidation, _formViewModel.InfoMessage ?? string.Empty);

            _formViewModel.SelectedService = _formViewModel.Services[0];
            Assert.AreEqual("Math Tutoring", _formViewModel.Specification.Name);
            Assert.AreEqual(60, _formViewModel.Specification.DurationMinutes);

            _formViewModel.SelectedStudent = _formViewModel.Students[0];
            Assert.IsNull(_formViewModel.InfoMessage);
            Assert.IsFalse(_formViewModel.OpenInfoBar);

            _formViewModel.Specification.Price = 35.5m;

            _formViewModel.Specification.DurationMinutes = 90;

            _formViewModel.Specification.IsOnline = true;

            _formViewModel.Specification.IsWeekendOrHoliday = true;
        }

    }

    [TestClass]
    public class SpecificationEditFormViewModelTests
    {
        private Mock<IUserProfileService> _mockUserProfileService = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;
        private List<StudentOption> _students = null!;
        private List<ServiceSummary> _services = null!;
        private SpecificationFormViewModel _formViewModel = null!;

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

            var specification = new SpecificationSummary(Guid.NewGuid(), "Test Specification",
                _students[0].Id, _students[0].FullName, _services[0].Id,
                _services[0].Name, 90, null, true, true, 9, _services[0].Price);

            _formViewModel = new SpecificationFormViewModel(
                _localizerMock.Object,
                _mockUserProfileService.Object,
                _students,
                _services,
                specification);
        }

        [TestMethod]
        public void FillForm()
        {
            // Mode
            Assert.IsTrue(_formViewModel.IsEditMode);

            // Default values
            Assert.IsNull(_formViewModel.InfoMessage);
            Assert.AreEqual(InfoBarType.Success, _formViewModel.InfoBarType);
            Assert.IsFalse(_formViewModel.OpenInfoBar);

            Assert.AreEqual("Test Specification", _formViewModel.Specification.Name);
            Assert.IsNotNull(_formViewModel.SelectedService);
            Assert.IsNotNull(_formViewModel.SelectedStudent);
            Assert.AreEqual(_students[0].FullName, _formViewModel.StudentSearchText);
            Assert.HasCount(1, _formViewModel.FilteredStudents);
            Assert.HasCount(11, _formViewModel.Students);
            Assert.HasCount(6, _formViewModel.Services);

            Assert.IsNull(_formViewModel.Specification.Price);
            Assert.IsTrue(_formViewModel.Specification.IsPricePerHour);
            Assert.IsTrue(_formViewModel.Specification.IsOnline);
            Assert.IsTrue(_formViewModel.Specification.IsWeekendOrHoliday);

            Assert.AreEqual(_services[0].Price, _formViewModel.Specification.BasePrice());
            _formViewModel.Specification.Price = 0m;
            Assert.AreEqual(0m, _formViewModel.Specification.Price);
        }
    }
}
