using Models;
using Moq;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class LessonNewFormViewModelTests
    {
        private Mock<IUserProfileService> _mockUserProfileService = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;
        private List<StudentOption> _students = null!;
        private List<ServiceSummary> _services = null!;
        private IEnumerable<SpecificationOption> _specificationsToReturn = [];
        private LessonFormViewModel _formViewModel = null!;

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

            _formViewModel = new LessonFormViewModel(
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
            Assert.AreEqual("Math Tutoring", _formViewModel.Lesson.Name);
            Assert.AreEqual(40m, _formViewModel.Lesson.BasePrice);
            Assert.AreEqual(60, _formViewModel.Lesson.DurationMinutes);
            Assert.IsFalse(_formViewModel.Lesson.IsOnline);
            Assert.IsFalse(_formViewModel.Lesson.IsWeekendOrHoliday);
            Assert.IsNull(_formViewModel.Lesson.Notes);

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
            Assert.AreEqual("Exam Preparation Package", _formViewModel.Lesson.Name);
            Assert.AreEqual(150m, _formViewModel.Lesson.BasePrice);
            Assert.IsFalse(_formViewModel.Lesson.IsPricePerHour);
            Assert.AreEqual(0, _formViewModel.Lesson.DurationMinutes);
            Assert.IsTrue(_formViewModel.Lesson.IsOnline);
            Assert.IsTrue(_formViewModel.Lesson.IsWeekendOrHoliday);
            Assert.IsNull(_formViewModel.Lesson.Notes);

            Assert.IsTrue(_formViewModel.IsPrimaryButtonEnabled);

            // Error
            _formViewModel.SelectedService = null;
            Assert.IsNotNull(_formViewModel.InfoMessage); 
            Assert.AreEqual(InfoBarType.Error, _formViewModel.InfoBarType);
            Assert.IsTrue(_formViewModel.OpenInfoBar);

        }
    }

    [TestClass]
    public class LessonEditFormViewModelTests
    {
        private Mock<IUserProfileService> _mockUserProfileService = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;
        private LessonFormViewModel _formViewModel = null!;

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

            var lesson = new LessonSummary(Guid.NewGuid(), new DateOnly(2024, 6, 10), "Math Tutoring - Alice", 45m, false, students[0].Id,
                "Alice Doe", null, string.Empty, true, 90, 30m, true, 5m, false, 10m, 0.5m, "Small note.");

            _formViewModel = new LessonFormViewModel(
                _localizerMock.Object,
                _mockUserProfileService.Object,
                students,
                services,
                lesson);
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
            Assert.AreEqual("Math Tutoring - Alice", _formViewModel.Lesson.Name);
            Assert.AreEqual(30m, _formViewModel.Lesson.BasePrice);
            Assert.AreEqual(90, _formViewModel.Lesson.DurationMinutes);
            Assert.IsTrue(_formViewModel.Lesson.IsOnline);
            Assert.IsFalse(_formViewModel.Lesson.IsWeekendOrHoliday);
            Assert.AreEqual("Small note.", _formViewModel.Lesson.Notes);
            Assert.AreEqual(5m, _formViewModel.Lesson.TravelAllowance);
            Assert.AreEqual(10m, _formViewModel.Lesson.WeekendFee);
            Assert.AreEqual(new DateOnly(2024, 6, 10), _formViewModel.Lesson.Date);

            // Errors
            _formViewModel.Lesson.DurationMinutes = 0;
            Assert.AreEqual(InfoBarType.Error, _formViewModel.InfoBarType);
            Assert.IsTrue(_formViewModel.OpenInfoBar);
            _formViewModel.Lesson.DurationMinutes = 60;
            _formViewModel.Lesson.BasePrice = 0;
            Assert.AreEqual(InfoBarType.Error, _formViewModel.InfoBarType);
            _formViewModel.Lesson.BasePrice = 60;
            _formViewModel.Lesson.Name = "";
            Assert.AreEqual(InfoBarType.Error, _formViewModel.InfoBarType);
        }
    }
}
