using Apolo.ViewModels;
using Microsoft.EntityFrameworkCore;
using Models;
using Moq;
using Repository;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    public class LessonsViewModelBaseTests
    {
        protected Mock<ILessonRepository> _mockLessonRepo = null!;
        protected Mock<IStudentRepository> _mockStudentRepo = null!;
        protected Mock<IServiceRepository> _mockServiceRepo = null!;
        protected Mock<ISpecificationRepository> _mockSpecificationRepo = null!;
        protected Mock<IUserProfileService> _mockUserProfileService = null!;
        protected LessonsViewModel _viewModel = null!;
        protected Mock<IStringLocalizer> _localizerMock = null!;


        [TestInitialize]
        public virtual void TestInit()
        {
            _mockLessonRepo = new Mock<ILessonRepository>();
            _mockStudentRepo = new Mock<IStudentRepository>();
            _mockServiceRepo = new Mock<IServiceRepository>();
            _mockSpecificationRepo = new Mock<ISpecificationRepository>();
            _mockUserProfileService = new Mock<IUserProfileService>();
            _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(DummyData.Profile());
            _localizerMock = new Mock<IStringLocalizer>();

            _viewModel = new LessonsViewModel(
                _mockLessonRepo.Object,
                _mockStudentRepo.Object,
                _mockServiceRepo.Object,
                _mockSpecificationRepo.Object,
                _mockUserProfileService.Object, _localizerMock.Object);
        }
    }

    [TestClass]
    public class LessonsViewModelTests : LessonsViewModelBaseTests
    {
        void VerifyAction(InfoBarType severity, bool isOpen, int lessonCount, int studentsCount, int servicesCount, bool isBusy = false)
        {
            Assert.HasCount(lessonCount, _viewModel.Lessons);
            Assert.HasCount(studentsCount, _viewModel.Students);
            Assert.HasCount(servicesCount, _viewModel.Services);
            Assert.AreEqual(isBusy, _viewModel.IsBusy);
            Assert.AreEqual(isOpen, _viewModel.OpenInfoBar);
            Assert.AreEqual(severity, _viewModel.InfoBarType);
        }

        // Load Async 

        private void ArrangeForLoadTests()
        {
            _viewModel.FilterStudentName = "alice";
            _viewModel.FilterPayerName = "doe";
            _viewModel.SelectedPaymentStatusIndex = 1;
            _viewModel.FilterStartDate = new DateTimeOffset(new DateTime(2024, 1, 1));
            _viewModel.FilterEndDate = new DateTimeOffset(new DateTime(2024, 12, 1));
        }

        private async Task ActForLoadAsyncTests(bool clear = false)
        {
            var data = new DummyData();
            var services = data.ServiceSummaries;
            var students = data.StudentOptions;
            var lessons = data.LessonSummaries;

            string student = clear ? string.Empty : "alice";
            string payer = clear ? string.Empty : "doe";
            bool? status = clear ? null : true;
            DateOnly? start = clear ? null : new DateOnly(2024, 1, 1);
            DateOnly? end = clear ? null : new DateOnly(2024, 12, 1);

            _mockStudentRepo.Setup(r => r.GetStudentOptionsAsync())
             .ReturnsAsync(students);

            _mockServiceRepo.Setup(r => r.GetServicesAsync())
             .ReturnsAsync(services);

            _mockLessonRepo.Setup(r => r.GetLessonsAsync(student, payer, status, start, end))
             .ReturnsAsync(lessons);

            if (clear)
                await _viewModel.ClearFiltersAsync();
            else
                await _viewModel.LoadAsync();
        }

        private void AssertForLoadAsyncTests(bool success, InfoBarType severity, bool isBusy = false, bool clear = false)
        {
            int lessonCount = success ? 44 : 0;
            int studentsCount = success ? 11 : 0;
            int servicesCount = success ? 6 : 0;

            string student = clear ? string.Empty : "alice";
            string payer = clear ? string.Empty : "doe";
            bool? status = clear ? null : true;
            DateOnly? start = clear ? null : new DateOnly(2024, 1, 1);
            DateOnly? end = clear ? null : new DateOnly(2024, 12, 1);

            if (success)
            {
                _mockStudentRepo.Verify(r => r.GetStudentOptionsAsync(), Times.Once);
                _mockServiceRepo.Verify(r => r.GetServicesAsync(), Times.Once);
                _mockLessonRepo.Verify(r => r.GetLessonsAsync(
                    student, payer, status, start, end), Times.Once);
            }
            else
            {
                _mockStudentRepo.Verify(r => r.GetStudentOptionsAsync(), Times.Never);
                _mockServiceRepo.Verify(r => r.GetServicesAsync(), Times.Never);
                _mockLessonRepo.Verify(r => r.GetLessonsAsync(It.IsAny<string>(), It.IsAny<string>(), 
                    It.IsAny<bool?>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>()), Times.Never);
            }

            VerifyAction(severity, isOpen: true, lessonCount: lessonCount, 
                studentsCount: studentsCount, servicesCount: servicesCount, isBusy: isBusy);

        }

        [TestMethod]
        public async Task LoadAsync_WhenAlreadyBusy()
        {
            _viewModel.IsBusy = true;

            ArrangeForLoadTests();
            await ActForLoadAsyncTests();
            AssertForLoadAsyncTests(success: false, severity: InfoBarType.Warning, isBusy: true);
        }

        [TestMethod]
        public async Task LoadAsync_ValidInput_PopulatesCollection()
        {
            ArrangeForLoadTests();
            await ActForLoadAsyncTests();
            AssertForLoadAsyncTests(success: true, severity: InfoBarType.Success, isBusy: false);
        }


        [TestMethod]
        public async Task LoadAsync_UpdateFilter()
        {
            ArrangeForLoadTests();
            await ActForLoadAsyncTests(clear: true);
            AssertForLoadAsyncTests(success: true, severity: InfoBarType.Success, isBusy: false, clear: true);
        }

        // Validate lesson
        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        public void ValidateLesson_InvalidLessonName(string? invalidName)
        {
            var summary = new LessonSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), invalidName ?? string.Empty, 30m, false, Guid.NewGuid(), "Student", null, string.Empty, true, 60, 30m, false, 0, false, 0, 0.5m, null);
            var vm = new LessonViewModel(summary) { Name = invalidName ?? string.Empty };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.IsNotEmpty(errors);
        }

        [TestMethod]
        public void ValidateLesson_InvalidLessonDurationRequired()
        {
            var summary = new LessonSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Lesson", 30m, false, Guid.NewGuid(), "Student", null, string.Empty, true, 0, 30m, false, 0, false, 0, 0.5m, null);
            var vm = new LessonViewModel(summary) { IsPricePerHour = true, DurationMinutes = 0 };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.IsNotEmpty(errors);
        }

        [TestMethod]
        public void ValidateLesson_InvalidDuration()
        {
            var summary = new LessonSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Lesson", 30m, false, Guid.NewGuid(), "Student", null, string.Empty, true, -30, 30m, false, 0, false, 0, 0.5m, null);
            var vm = new LessonViewModel(summary) { IsPricePerHour = true, DurationMinutes = -30 };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.IsNotEmpty(errors);
        }

        [TestMethod]
        public void ValidateLesson_InvalidPrice()
        {
            var summary = new LessonSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Lesson", 30m, false, Guid.NewGuid(), "Student", null, string.Empty, true, 30, -30m, false, 0, false, 0, 0.5m, null);
            var vm = new LessonViewModel(summary) { BasePrice = -30m };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.IsNotEmpty(errors);
        }

        [TestMethod]
        public void ValidateLesson_FlatRate_Valid()
        {
            var summary = new LessonSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Lesson", 30m, false, Guid.NewGuid(), "Student", null, string.Empty, false, 0, 30m, false, 0, false, 0, 0.5m, null);
            var vm = new LessonViewModel(summary) { IsPricePerHour = false, DurationMinutes = 0, BasePrice = 30m };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.IsEmpty(errors);
        }

        [TestMethod]
        public void LessonViewModel_GetLesson_WhenIsPricePerHour_ReturnsDuration()
        {
            var summary = new LessonSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Lesson", 40m, false, Guid.NewGuid(), "Student", null, string.Empty, true, 60, 40m, true, 0, false, 0, 0.5m, null);
            var vm = new LessonViewModel(summary) { IsPricePerHour = true, DurationMinutes = 60 };
            var lesson = vm.GetLesson();
            Assert.AreEqual(60, lesson.DurationMinutes);
        }

        [TestMethod]
        public void LessonViewModel_GetLesson_WhenNotPricePerHour_ReturnsNullDuration()
        {
            var summary = new LessonSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Lesson", 40m, false, Guid.NewGuid(), "Student", null, string.Empty, false, 60, 40m, true, 0, false, 0, 0.5m, null);
            var vm = new LessonViewModel(summary) { IsPricePerHour = false, DurationMinutes = 60 };
            var lesson = vm.GetLesson();
            Assert.IsNull(lesson.DurationMinutes);
        }

        // Get Lesson

        [TestMethod]
        public void GetLesson_InvalidId_ThrowsException()
        {
            var exception = Assert.Throws<InvalidDataException>(() => _viewModel.GetLesson(Guid.NewGuid()));
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsFalse(_viewModel.OpenInfoBar);
        }

        [TestMethod]
        public void GetLesson()
        {
            var student = new StudentOption(Guid.NewGuid(), "Old Man");
            var summary = new LessonSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Old Lesson 1", 30m, false, student.Id, student.FullName, null, string.Empty, false, 0, 30m, false, 5m, false, 5m, 0.5m, null);
            var lesson = new LessonViewModel(summary);
            _viewModel.Lessons.Add(lesson);
            var result = _viewModel.GetLesson(lesson.Id);
            Assert.AreEqual(lesson.Name, result.Name);
            Assert.IsFalse(_viewModel.IsBusy);
        }

        // Add lesson
        private void ArrangeForAddLessonTests(Guid studentId)
        {
            var student = new StudentOption(studentId, "Old Man");
            var service = new ServiceSummary(Guid.NewGuid(), "Old Service", false, 30m);
            _viewModel.Students.Add(student);
            _viewModel.Services.Add(service);
        }

        private async Task ActForAddLessonTests(Guid studentId, ServiceSummary service, bool dbError = false)
        {
            var date = DateOnly.FromDateTime(new DateTime(1993, 8, 17));
            var name = "Lesson";
            string notes = "Some notes";
            var summary = new LessonSummary(Guid.NewGuid(), date, name, 30m, false, studentId, "Old Man", null, string.Empty, false, 0, 30m, true, 10m, false, 20m, 0.5m, notes);
            var lessonVm = new LessonViewModel(summary);

            //Mock
            if (dbError)
            {
                _mockLessonRepo.Setup(r => r.AddLessonAsync(It.IsAny<Lesson>()))
                    .ThrowsAsync(new DbUpdateException("Constraint failed."));
            }
            else
            {
                _mockLessonRepo.Setup(r => r.AddLessonAsync(It.IsAny<Lesson>()))
                    .Returns(Task.CompletedTask);
            }
            // Act
            await _viewModel.AddLessonAsync(lessonVm);
        }

        private void AssertForAddLessonTests(Guid studentId, bool success, InfoBarType severity, bool isBusy = false, 
            bool dbError = false)
        {
            var date = DateOnly.FromDateTime(new DateTime(1993, 8, 17));
            string notes = "Some notes";
            Guid? lessonID = _viewModel.Lessons.Count > 0 ? _viewModel.Lessons[0].Id : null;

            if (success || dbError)
            {
                _mockLessonRepo.Verify(r => r.AddLessonAsync(It.Is<Lesson>(l => l.Name == "Lesson" && l.StudentId == studentId)), Times.Once);
            }
            else
            {
                _mockLessonRepo.Verify(r => r.AddLessonAsync(It.IsAny<Lesson>()), Times.Never);
            }
            VerifyAction(severity, isOpen: true, studentsCount: 1, servicesCount: 1, 
                lessonCount: success ? 1 : 0, isBusy: isBusy);

            if (success)
            {
                var addedLesson = _viewModel.Lessons.First();
                Assert.AreEqual(lessonID, addedLesson.Id);
                Assert.AreEqual("Lesson", addedLesson.Name);
                Assert.AreEqual(date, addedLesson.Date);
                Assert.IsFalse(addedLesson.IsPricePerHour);
                Assert.AreEqual(0, addedLesson.DurationMinutes);
                Assert.AreEqual(30m, addedLesson.BasePrice);
                Assert.IsTrue(addedLesson.IsOnline);
                Assert.AreEqual(10m, addedLesson.TravelAllowance);
                Assert.IsFalse(addedLesson.IsWeekendOrHoliday);
                Assert.AreEqual(20m, addedLesson.WeekendFee);
                Assert.AreEqual(notes, addedLesson.Notes);
            }
        }

        [TestMethod]
        public async Task AddLesson_WhenAlreadyBusy()
        {
            var studentId = Guid.NewGuid();
            ArrangeForAddLessonTests(studentId);
            _viewModel.IsBusy = true;
            await ActForAddLessonTests(studentId, _viewModel.Services[0]);
            AssertForAddLessonTests(_viewModel.Students[0].Id, success: false, severity: InfoBarType.Warning, isBusy: true);
        }

        [TestMethod]
        public async Task AddLesson_DBException()
        {
            var studentId = Guid.NewGuid();
            ArrangeForAddLessonTests(studentId);
            await ActForAddLessonTests(studentId, _viewModel.Services[0], dbError: true);
            AssertForAddLessonTests(studentId, success: false, dbError: true, severity: InfoBarType.Error);
        }

        [TestMethod]
        public async Task AddLesson()
        {
            var studentId = Guid.NewGuid();
            ArrangeForAddLessonTests(studentId);
            await ActForAddLessonTests(studentId, _viewModel.Services[0]);
            AssertForAddLessonTests(studentId, success: true, severity: InfoBarType.Success);
        }

        // Update lesson

        private void ArrangeForUpdateLessonTests(Guid lessonId, Guid studentId)
        {
            var student = new StudentOption(studentId, "Student");
            var service = new ServiceSummary(Guid.NewGuid(), "Service", false, 30m);
            var date = DateOnly.FromDateTime(new DateTime(1993, 8, 17));
            var originalLesson = new LessonSummary
            (lessonId, date, "Old lesson", 25m, false, studentId, student.FullName, null, string.Empty, false, 60, 25m, false, 5m, false, 10m, 0.5m, null);
            var otherLesson = new LessonSummary
            (Guid.NewGuid(), date, "Other lesson", 25m, false, studentId, student.FullName, null, string.Empty, false, 60, 25m, false, 5m, false, 10m, 0.5m, null);
            _viewModel.Lessons.Add(new LessonViewModel(otherLesson));
            _viewModel.Lessons.Add(new LessonViewModel(originalLesson));
            _viewModel.Students.Add(student);
            _viewModel.Services.Add(service);
        }

        private async Task ActForUpdateLessonTests(Guid lessonId, Guid studentId, bool dbError = false)
        {
            var lessonVm = _viewModel.Lessons.First(l => l.Id == lessonId);
            lessonVm.Date = DateOnly.FromDateTime(new DateTime(1999, 8, 17));
            lessonVm.Name = "Lesson";
            lessonVm.IsPricePerHour = false;
            lessonVm.DurationMinutes = 0;
            lessonVm.BasePrice = 30m;
            lessonVm.IsOnline = true;
            lessonVm.TravelAllowance = 10m;
            lessonVm.IsWeekendOrHoliday = true;
            lessonVm.WeekendFee = 20m;
            lessonVm.Notes = "Some notes";

            //Mock
            if (dbError)
            {
                _mockLessonRepo.Setup(r => r.UpdateLesson(It.IsAny<Lesson>()))
                    .ThrowsAsync(new DbUpdateException("Constraint failed."));
            }
            else
            {
                _mockLessonRepo.Setup(r => r.UpdateLesson(It.IsAny<Lesson>()))
                    .Returns(Task.CompletedTask);
            }
            // Act
            await _viewModel.UpdateLessonAsync(lessonVm);
        }

        private void AssertForUpdateLessonTests(Guid lessonId, bool success, InfoBarType severity, bool isBusy = false, 
            bool dbError = false)
        {
            var date = DateOnly.FromDateTime(new DateTime(1999, 8, 17));
            string notes = "Some notes";

            if (success || dbError)
            {
                _mockLessonRepo.Verify(r => r.UpdateLesson(It.Is<Lesson>(l => l.Id == lessonId)), Times.Once);
            }
            else
            {
                _mockLessonRepo.Verify(r => r.UpdateLesson(It.IsAny<Lesson>()), Times.Never);
            }
            VerifyAction(severity, isOpen: true, studentsCount: 1, servicesCount: 1, lessonCount: 2, isBusy: isBusy);

            if (success)
            {
                var addedLesson = _viewModel.Lessons.First(l => l.Id == lessonId);
                Assert.AreEqual("Lesson", addedLesson.Name);
                Assert.AreEqual(date, addedLesson.Date);
                Assert.IsFalse(addedLesson.IsPricePerHour);
                Assert.AreEqual(0, addedLesson.DurationMinutes);
                Assert.AreEqual(30m, addedLesson.BasePrice);
                Assert.IsTrue(addedLesson.IsOnline);
                Assert.AreEqual(10m, addedLesson.TravelAllowance);
                Assert.IsTrue(addedLesson.IsWeekendOrHoliday);
                Assert.AreEqual(20m, addedLesson.WeekendFee);
                Assert.AreEqual(notes, addedLesson.Notes);
                Assert.AreEqual(50m, addedLesson.FinalPrice);
            }
        }

        [TestMethod]
        public async Task UpdateLessonAsync_WhenAlreadyBusy()
        {
            var lessonId = Guid.NewGuid();
            var studentId = Guid.NewGuid();

            ArrangeForUpdateLessonTests(lessonId, studentId);
            _viewModel.IsBusy = true;
            await ActForUpdateLessonTests(lessonId, studentId);
            AssertForUpdateLessonTests(lessonId, success: false, severity: InfoBarType.Warning, isBusy: true);
        }

        [TestMethod]
        public async Task UpdateLessonAsync_DBError()
        {
            var lessonId = Guid.NewGuid();
            var studentId = Guid.NewGuid();

            ArrangeForUpdateLessonTests(lessonId, studentId);
            await ActForUpdateLessonTests(lessonId, studentId, dbError: true);
            AssertForUpdateLessonTests(lessonId, success: false, dbError: true, severity: InfoBarType.Error);
        }

        [TestMethod]
        public async Task UpdateLessonAsync()
        {
            var lessonId = Guid.NewGuid();
            var studentId = Guid.NewGuid();

            ArrangeForUpdateLessonTests(lessonId, studentId);
            await ActForUpdateLessonTests(lessonId, studentId);
            AssertForUpdateLessonTests(lessonId, success: true, severity: InfoBarType.Success);
        }

        // Get specification options
        [TestMethod]
        public async Task GetSpecificationOptionsAsync()
        {
            var serviceId = Guid.NewGuid();
            List<Guid> ids = [Guid.NewGuid()];
            var spec1 = new SpecificationOption(Guid.NewGuid(), "Spec1", serviceId, 30, 60, false, false);
            var spec2 = new SpecificationOption(Guid.NewGuid(), "Spec2", serviceId, 30, 60, false, false);
            var spec3 = new SpecificationOption(Guid.NewGuid(), "Spec3", serviceId, 30, 60, false, false);

            _mockSpecificationRepo.Setup(r => r.GetSpecificationsForStudentAsync(ids))
                .ReturnsAsync([spec1, spec2, spec3]);

            var result = await _viewModel.GetSpecificationOptionsAsync(ids);

            Assert.HasCount(3, result);
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsFalse(_viewModel.OpenInfoBar);
        }

        // Delete 

        private void ArrangeForDeleteLessonTests(Guid lessonIdWithBill, Guid lessonIdWithoutBill)
        {
            var student = new StudentOption(Guid.NewGuid(), "Student");
            var service = new ServiceSummary(Guid.NewGuid(), "Service", false, 30);
            var date = DateOnly.FromDateTime(new DateTime(1993, 8, 17));
            var lessonWithBill = new LessonSummary
            (lessonIdWithBill, date, "Lesson with bill", 25, false, student.Id, student.FullName, Guid.NewGuid(), "Invoice_Name", false, 60, 25, false, 5, false, 10, 0.5m, null);
            var lessonWithoutBill = new LessonSummary
            (lessonIdWithoutBill, date, "Lesson without bill", 25, false, student.Id, student.FullName, null, string.Empty, false, 60, 25, false, 5, false, 10, 0.5m, null);
            _viewModel.Lessons.Add(new LessonViewModel(lessonWithBill));
            _viewModel.Lessons.Add(new LessonViewModel(lessonWithoutBill));
            _viewModel.Students.Add(student);
            _viewModel.Services.Add(service);
        }

        private async Task ActForDeleteLessonTests(Guid lessonId, bool dbError = false)
        {
            //Mock
            if (dbError)
            {
                _mockLessonRepo.Setup(r => r.DeleteAsync(lessonId))
                    .ThrowsAsync(new DbUpdateException("Constraint failed."));
            }
            // Act
            await _viewModel.DeleteLessonAsync(lessonId);
        }

        private void AssertForDeleteLessonTests(Guid lessonId, bool success, InfoBarType severity, bool isBusy = false, 
            bool dbError = false)
        {
            if (success || dbError)
            {
                _mockLessonRepo.Verify(r => r.DeleteAsync(lessonId), Times.Once);
            }
            else
            {
                _mockLessonRepo.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
            }
            VerifyAction(severity, isOpen: true, studentsCount: 1, servicesCount: 1, lessonCount: success ? 1 : 2, 
                isBusy: isBusy);

            if (success)
            {
                var addedLesson = _viewModel.Lessons[0];
                Assert.AreEqual("Lesson with bill", addedLesson.Name);
            }
        }

        [TestMethod]
        public async Task DeleteLesson_IsBusy()
        {
            _viewModel.IsBusy = true;
            var lessonIdWithBill = Guid.NewGuid();
            var lessonIdWithoutBill = Guid.NewGuid();
            ArrangeForDeleteLessonTests(lessonIdWithBill, lessonIdWithoutBill);
            await ActForDeleteLessonTests(lessonIdWithoutBill);
            AssertForDeleteLessonTests(lessonIdWithoutBill, success: false, severity: InfoBarType.Warning, isBusy: true);
        }

        [TestMethod]
        public async Task DeleteLesson_InvalidLesson()
        {
            var lessonIdWithBill = Guid.NewGuid();
            var lessonIdWithoutBill = Guid.NewGuid();
            ArrangeForDeleteLessonTests(lessonIdWithBill, lessonIdWithoutBill);
            await ActForDeleteLessonTests(lessonIdWithBill);
            AssertForDeleteLessonTests(lessonIdWithBill, success: false, severity: InfoBarType.Error);
        }

        [TestMethod]
        public async Task DeleteLesson_DbError()
        {
            var lessonIdWithBill = Guid.NewGuid();
            var lessonIdWithoutBill = Guid.NewGuid();
            ArrangeForDeleteLessonTests(lessonIdWithBill, lessonIdWithoutBill);
            await ActForDeleteLessonTests(lessonIdWithoutBill, dbError: true);
            AssertForDeleteLessonTests(lessonIdWithoutBill, success: false, dbError: true, severity: InfoBarType.Error);
        }

        [TestMethod]
        public async Task DeleteLesson()
        {
            var lessonIdWithBill = Guid.NewGuid();
            var lessonIdWithoutBill = Guid.NewGuid();
            ArrangeForDeleteLessonTests(lessonIdWithBill, lessonIdWithoutBill);
            await ActForDeleteLessonTests(lessonIdWithoutBill);
            AssertForDeleteLessonTests(lessonIdWithoutBill, success: true, severity: InfoBarType.Success);
        }

        // Update Payment status

        private void ArrangeForUpdatePaymentStatusTests(Guid lessonIdWithBill, Guid lessonIdWithoutBill)
        {
            var student = new StudentOption(Guid.NewGuid(), "Student");
            var service = new ServiceSummary(Guid.NewGuid(), "Service", false, 30);
            var date = DateOnly.FromDateTime(new DateTime(1993, 8, 17));
            var lessonWithBill = new LessonSummary
            (lessonIdWithBill, date, "Lesson with bill", 25, true, student.Id, student.FullName, Guid.NewGuid(), "Invoice_Name", false, 60, 25, false, 5, false, 10, 0.5m, null);
            var lessonWithoutBill = new LessonSummary
            (lessonIdWithoutBill, date, "Lesson without bill", 25, false, student.Id, student.FullName, null, string.Empty, false, 60, 25, false, 5, false, 10, 0.5m, null);
            _viewModel.Lessons.Add(new LessonViewModel(lessonWithBill));
            _viewModel.Lessons.Add(new LessonViewModel(lessonWithoutBill));
            _viewModel.Students.Add(student);
            _viewModel.Services.Add(service);
        }

        private async Task ActForUpdatePaymentStatusTests(Guid lessonId, bool dbError = false, bool markAsPaid = true)
        {
            //Mock
            if (dbError)
            {
                _mockLessonRepo.Setup(r => r.UpdateLessonsPayment(new List<Guid> { lessonId }, markAsPaid))
                    .ThrowsAsync(new DbUpdateException("Constraint failed."));
            }
            // Act
            await _viewModel.ChangePayment(lessonId);
        }

        private void AssertForUpdatePaymentStatusTests(Guid lessonId, bool success, InfoBarType severity, 
            bool isBusy = false, bool dbError = false, bool markAsPaid = true)
        {
            if (success || dbError)
            {
                _mockLessonRepo.Verify(r => r.UpdateLessonsPayment(new List<Guid> { lessonId }, markAsPaid), Times.Once);
            }
            else
            {
                _mockLessonRepo.Verify(r => r.UpdateLessonsPayment(It.IsAny<List<Guid>>(), It.IsAny<bool>()), Times.Never);
            }
            VerifyAction(severity, isOpen: true, studentsCount: 1, servicesCount: 1, lessonCount: 2,
                isBusy: isBusy);

            if (success)
            {
                var updatedLesson = _viewModel.Lessons[1];
                Assert.AreEqual(markAsPaid, updatedLesson.IsPaid);
            }
        }

        [TestMethod]
        public async Task UpdatePaymentStatus_IsBusy()
        {
            _viewModel.IsBusy = true;
            var lessonIdWithBill = Guid.NewGuid();
            var lessonIdWithoutBill = Guid.NewGuid();
            ArrangeForUpdatePaymentStatusTests(lessonIdWithBill, lessonIdWithoutBill);
            await ActForUpdatePaymentStatusTests(lessonIdWithoutBill);
            AssertForUpdatePaymentStatusTests(lessonIdWithoutBill, success: false, severity: InfoBarType.Warning, 
                isBusy: true);
        }

        [TestMethod]
        public async Task UpdatePaymentStatus_MarkAsUnpaid()
        {
            var lessonIdWithBill = Guid.NewGuid();
            var lessonIdWithoutBill = Guid.NewGuid();
            ArrangeForUpdatePaymentStatusTests(lessonIdWithBill, lessonIdWithoutBill);
            await ActForUpdatePaymentStatusTests(lessonIdWithBill, markAsPaid: false);
            AssertForUpdatePaymentStatusTests(lessonIdWithBill, success: true, markAsPaid: false, severity: InfoBarType.Success);
        }

        [TestMethod]
        public async Task UpdatePaymentStatus_DbError()
        {
            var lessonIdWithBill = Guid.NewGuid();
            var lessonIdWithoutBill = Guid.NewGuid();
            ArrangeForUpdatePaymentStatusTests(lessonIdWithBill, lessonIdWithoutBill);
            await ActForUpdatePaymentStatusTests(lessonIdWithoutBill, dbError: true);
            AssertForUpdatePaymentStatusTests(lessonIdWithoutBill, success: false, dbError: true, severity: InfoBarType.Error);
        }

        [TestMethod]
        public async Task UpdatePaymentStatus()
        {
            var lessonIdWithBill = Guid.NewGuid();
            var lessonIdWithoutBill = Guid.NewGuid();
            ArrangeForUpdatePaymentStatusTests(lessonIdWithBill, lessonIdWithoutBill);
            await ActForUpdatePaymentStatusTests(lessonIdWithoutBill);
            AssertForUpdatePaymentStatusTests(lessonIdWithoutBill, success: true, severity: InfoBarType.Success);
        }

    }
}
