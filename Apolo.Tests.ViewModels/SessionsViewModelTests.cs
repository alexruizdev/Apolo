using Apolo.ViewModels;
using Microsoft.EntityFrameworkCore;
using Models;
using Moq;
using Repository;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    public class SessionsViewModelBaseTests
    {
        protected Mock<ISessionRepository> _mockSessionRepo = null!;
        protected Mock<IStudentRepository> _mockStudentRepo = null!;
        protected Mock<IServiceRepository> _mockServiceRepo = null!;
        protected Mock<ISpecificationRepository> _mockSpecificationRepo = null!;
        protected Mock<IUserProfileService> _mockUserProfileService = null!;
        protected SessionsViewModel _viewModel = null!;
        protected Mock<IStringLocalizer> _localizerMock = null!;


        [TestInitialize]
        public virtual void TestInit()
        {
            _mockSessionRepo = new Mock<ISessionRepository>();
            _mockStudentRepo = new Mock<IStudentRepository>();
            _mockServiceRepo = new Mock<IServiceRepository>();
            _mockSpecificationRepo = new Mock<ISpecificationRepository>();
            _mockUserProfileService = new Mock<IUserProfileService>();
            _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(DummyData.Profile());
            _localizerMock = new Mock<IStringLocalizer>();

            _viewModel = new SessionsViewModel(
                _mockSessionRepo.Object,
                _mockStudentRepo.Object,
                _mockServiceRepo.Object,
                _mockSpecificationRepo.Object,
                _mockUserProfileService.Object, _localizerMock.Object);
        }
    }

    [TestClass]
    public class SessionsViewModelTests : SessionsViewModelBaseTests
    {
        void VerifyAction(InfoBarType severity, bool isOpen, int sessionCount, int studentsCount, int servicesCount, bool isBusy = false)
        {
            Assert.HasCount(sessionCount, _viewModel.Sessions);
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
            var sessions = data.SessionSummaries;

            string student = clear ? string.Empty : "alice";
            string payer = clear ? string.Empty : "doe";
            bool? status = clear ? null : true;
            DateOnly? start = clear ? null : new DateOnly(2024, 1, 1);
            DateOnly? end = clear ? null : new DateOnly(2024, 12, 1);

            _mockStudentRepo.Setup(r => r.GetStudentOptionsAsync())
             .ReturnsAsync(students);

            _mockServiceRepo.Setup(r => r.GetServicesAsync())
             .ReturnsAsync(services);

            _mockSessionRepo.Setup(r => r.GetSessionsAsync(student, payer, status, start, end))
             .ReturnsAsync(sessions);

            if (clear)
                await _viewModel.ClearFiltersAsync();
            else
                await _viewModel.LoadAsync();
        }

        private void AssertForLoadAsyncTests(bool success, InfoBarType severity, bool isBusy = false, bool clear = false)
        {
            int sessionCount = success ? 44 : 0;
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
                _mockSessionRepo.Verify(r => r.GetSessionsAsync(
                    student, payer, status, start, end), Times.Once);
            }
            else
            {
                _mockStudentRepo.Verify(r => r.GetStudentOptionsAsync(), Times.Never);
                _mockServiceRepo.Verify(r => r.GetServicesAsync(), Times.Never);
                _mockSessionRepo.Verify(r => r.GetSessionsAsync(It.IsAny<string>(), It.IsAny<string>(), 
                    It.IsAny<bool?>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>()), Times.Never);
            }

            VerifyAction(severity, isOpen: true, sessionCount: sessionCount, 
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

        // Validate session
        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        public void ValidateSession_InvalidSessionName(string? invalidName)
        {
            var summary = new SessionSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), invalidName ?? string.Empty, 30m, false, Guid.NewGuid(), "Student", null, string.Empty, true, 60, 30m, false, 0, false, 0, 0.5m, null);
            var vm = new SessionViewModel(summary) { Name = invalidName ?? string.Empty };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.IsNotEmpty(errors);
        }

        [TestMethod]
        public void ValidateSession_InvalidSessionDurationRequired()
        {
            var summary = new SessionSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Session", 30m, false, Guid.NewGuid(), "Student", null, string.Empty, true, 0, 30m, false, 0, false, 0, 0.5m, null);
            var vm = new SessionViewModel(summary) { IsPricePerHour = true, DurationMinutes = 0 };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.IsNotEmpty(errors);
        }

        [TestMethod]
        public void ValidateSession_InvalidDuration()
        {
            var summary = new SessionSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Session", 30m, false, Guid.NewGuid(), "Student", null, string.Empty, true, -30, 30m, false, 0, false, 0, 0.5m, null);
            var vm = new SessionViewModel(summary) { IsPricePerHour = true, DurationMinutes = -30 };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.IsNotEmpty(errors);
        }

        [TestMethod]
        public void ValidateSession_InvalidPrice()
        {
            var summary = new SessionSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Session", 30m, false, Guid.NewGuid(), "Student", null, string.Empty, true, 30, -30m, false, 0, false, 0, 0.5m, null);
            var vm = new SessionViewModel(summary) { BasePrice = -30m };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.IsNotEmpty(errors);
        }

        [TestMethod]
        public void ValidateSession_FlatRate_Valid()
        {
            var summary = new SessionSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Session", 30m, false, Guid.NewGuid(), "Student", null, string.Empty, false, 0, 30m, false, 0, false, 0, 0.5m, null);
            var vm = new SessionViewModel(summary) { IsPricePerHour = false, DurationMinutes = 0, BasePrice = 30m };
            var errors = vm.Validate(_localizerMock.Object);
            Assert.IsEmpty(errors);
        }

        [TestMethod]
        public void SessionViewModel_GetSession_WhenIsPricePerHour_ReturnsDuration()
        {
            var summary = new SessionSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Session", 40m, false, Guid.NewGuid(), "Student", null, string.Empty, true, 60, 40m, true, 0, false, 0, 0.5m, null);
            var vm = new SessionViewModel(summary) { IsPricePerHour = true, DurationMinutes = 60 };
            var session = vm.GetSession();
            Assert.AreEqual(60, session.DurationMinutes);
        }

        [TestMethod]
        public void SessionViewModel_GetSession_WhenNotPricePerHour_ReturnsNullDuration()
        {
            var summary = new SessionSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Session", 40m, false, Guid.NewGuid(), "Student", null, string.Empty, false, 60, 40m, true, 0, false, 0, 0.5m, null);
            var vm = new SessionViewModel(summary) { IsPricePerHour = false, DurationMinutes = 60 };
            var session = vm.GetSession();
            Assert.IsNull(session.DurationMinutes);
        }

        // Get Session

        [TestMethod]
        public void GetSession_InvalidId_ThrowsException()
        {
            var exception = Assert.Throws<InvalidDataException>(() => _viewModel.GetSession(Guid.NewGuid()));
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsFalse(_viewModel.OpenInfoBar);
        }

        [TestMethod]
        public void GetSession()
        {
            var student = new StudentOption(Guid.NewGuid(), "Old Man");
            var summary = new SessionSummary(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Old Session 1", 30m, false, student.Id, student.FullName, null, string.Empty, false, 0, 30m, false, 5m, false, 5m, 0.5m, null);
            var session = new SessionViewModel(summary);
            _viewModel.Sessions.Add(session);
            var result = _viewModel.GetSession(session.Id);
            Assert.AreEqual(session.Name, result.Name);
            Assert.IsFalse(_viewModel.IsBusy);
        }

        // Add session
        private void ArrangeForAddSessionTests(Guid studentId)
        {
            var student = new StudentOption(studentId, "Old Man");
            var service = new ServiceSummary(Guid.NewGuid(), "Old Service", false, 30m);
            _viewModel.Students.Add(student);
            _viewModel.Services.Add(service);
        }

        private async Task ActForAddSessionTests(Guid studentId, ServiceSummary service, bool dbError = false)
        {
            var date = DateOnly.FromDateTime(new DateTime(1993, 8, 17));
            var name = "Session";
            string notes = "Some notes";
            var summary = new SessionSummary(Guid.NewGuid(), date, name, 30m, false, studentId, "Old Man", null, string.Empty, false, 0, 30m, true, 10m, false, 20m, 0.5m, notes);
            var sessionVm = new SessionViewModel(summary);

            //Mock
            if (dbError)
            {
                _mockSessionRepo.Setup(r => r.AddSessionAsync(It.IsAny<Session>()))
                    .ThrowsAsync(new DbUpdateException("Constraint failed."));
            }
            else
            {
                _mockSessionRepo.Setup(r => r.AddSessionAsync(It.IsAny<Session>()))
                    .Returns(Task.CompletedTask);
            }
            // Act
            await _viewModel.AddSessionAsync(sessionVm);
        }

        private void AssertForAddSessionTests(Guid studentId, bool success, InfoBarType severity, bool isBusy = false, 
            bool dbError = false)
        {
            var date = DateOnly.FromDateTime(new DateTime(1993, 8, 17));
            string notes = "Some notes";
            Guid? sessionID = _viewModel.Sessions.Count > 0 ? _viewModel.Sessions[0].Id : null;

            if (success || dbError)
            {
                _mockSessionRepo.Verify(r => r.AddSessionAsync(It.Is<Session>(l => l.Name == "Session" && l.StudentId == studentId)), Times.Once);
            }
            else
            {
                _mockSessionRepo.Verify(r => r.AddSessionAsync(It.IsAny<Session>()), Times.Never);
            }
            VerifyAction(severity, isOpen: true, studentsCount: 1, servicesCount: 1, 
                sessionCount: success ? 1 : 0, isBusy: isBusy);

            if (success)
            {
                var addedSession = _viewModel.Sessions.First();
                Assert.AreEqual(sessionID, addedSession.Id);
                Assert.AreEqual("Session", addedSession.Name);
                Assert.AreEqual(date, addedSession.Date);
                Assert.IsFalse(addedSession.IsPricePerHour);
                Assert.AreEqual(0, addedSession.DurationMinutes);
                Assert.AreEqual(30m, addedSession.BasePrice);
                Assert.IsTrue(addedSession.IsOnline);
                Assert.AreEqual(10m, addedSession.TravelAllowance);
                Assert.IsFalse(addedSession.IsWeekendOrHoliday);
                Assert.AreEqual(20m, addedSession.WeekendFee);
                Assert.AreEqual(notes, addedSession.Notes);
            }
        }

        [TestMethod]
        public async Task AddSession_WhenAlreadyBusy()
        {
            var studentId = Guid.NewGuid();
            ArrangeForAddSessionTests(studentId);
            _viewModel.IsBusy = true;
            await ActForAddSessionTests(studentId, _viewModel.Services[0]);
            AssertForAddSessionTests(_viewModel.Students[0].Id, success: false, severity: InfoBarType.Warning, isBusy: true);
        }

        [TestMethod]
        public async Task AddSession_DBException()
        {
            var studentId = Guid.NewGuid();
            ArrangeForAddSessionTests(studentId);
            await ActForAddSessionTests(studentId, _viewModel.Services[0], dbError: true);
            AssertForAddSessionTests(studentId, success: false, dbError: true, severity: InfoBarType.Error);
        }

        [TestMethod]
        public async Task AddSession()
        {
            var studentId = Guid.NewGuid();
            ArrangeForAddSessionTests(studentId);
            await ActForAddSessionTests(studentId, _viewModel.Services[0]);
            AssertForAddSessionTests(studentId, success: true, severity: InfoBarType.Success);
        }

        // Update session

        private void ArrangeForUpdateSessionTests(Guid sessionId, Guid studentId)
        {
            var student = new StudentOption(studentId, "Student");
            var service = new ServiceSummary(Guid.NewGuid(), "Service", false, 30m);
            var date = DateOnly.FromDateTime(new DateTime(1993, 8, 17));
            var originalSession = new SessionSummary
            (sessionId, date, "Old session", 25m, false, studentId, student.FullName, null, string.Empty, false, 60, 25m, false, 5m, false, 10m, 0.5m, null);
            var otherSession = new SessionSummary
            (Guid.NewGuid(), date, "Other session", 25m, false, studentId, student.FullName, null, string.Empty, false, 60, 25m, false, 5m, false, 10m, 0.5m, null);
            _viewModel.Sessions.Add(new SessionViewModel(otherSession));
            _viewModel.Sessions.Add(new SessionViewModel(originalSession));
            _viewModel.Students.Add(student);
            _viewModel.Services.Add(service);
        }

        private async Task ActForUpdateSessionTests(Guid sessionId, Guid studentId, bool dbError = false)
        {
            var sessionVm = _viewModel.Sessions.First(l => l.Id == sessionId);
            sessionVm.Date = DateOnly.FromDateTime(new DateTime(1999, 8, 17));
            sessionVm.Name = "Session";
            sessionVm.IsPricePerHour = false;
            sessionVm.DurationMinutes = 0;
            sessionVm.BasePrice = 30m;
            sessionVm.IsOnline = true;
            sessionVm.TravelAllowance = 10m;
            sessionVm.IsWeekendOrHoliday = true;
            sessionVm.WeekendFee = 20m;
            sessionVm.Notes = "Some notes";

            //Mock
            if (dbError)
            {
                _mockSessionRepo.Setup(r => r.UpdateSession(It.IsAny<Session>()))
                    .ThrowsAsync(new DbUpdateException("Constraint failed."));
            }
            else
            {
                _mockSessionRepo.Setup(r => r.UpdateSession(It.IsAny<Session>()))
                    .Returns(Task.CompletedTask);
            }
            // Act
            await _viewModel.UpdateSessionAsync(sessionVm);
        }

        private void AssertForUpdateSessionTests(Guid sessionId, bool success, InfoBarType severity, bool isBusy = false, 
            bool dbError = false)
        {
            var date = DateOnly.FromDateTime(new DateTime(1999, 8, 17));
            string notes = "Some notes";

            if (success || dbError)
            {
                _mockSessionRepo.Verify(r => r.UpdateSession(It.Is<Session>(l => l.Id == sessionId)), Times.Once);
            }
            else
            {
                _mockSessionRepo.Verify(r => r.UpdateSession(It.IsAny<Session>()), Times.Never);
            }
            VerifyAction(severity, isOpen: true, studentsCount: 1, servicesCount: 1, sessionCount: 2, isBusy: isBusy);

            if (success)
            {
                var addedSession = _viewModel.Sessions.First(l => l.Id == sessionId);
                Assert.AreEqual("Session", addedSession.Name);
                Assert.AreEqual(date, addedSession.Date);
                Assert.IsFalse(addedSession.IsPricePerHour);
                Assert.AreEqual(0, addedSession.DurationMinutes);
                Assert.AreEqual(30m, addedSession.BasePrice);
                Assert.IsTrue(addedSession.IsOnline);
                Assert.AreEqual(10m, addedSession.TravelAllowance);
                Assert.IsTrue(addedSession.IsWeekendOrHoliday);
                Assert.AreEqual(20m, addedSession.WeekendFee);
                Assert.AreEqual(notes, addedSession.Notes);
                Assert.AreEqual(50m, addedSession.FinalPrice);
            }
        }

        [TestMethod]
        public async Task UpdateSessionAsync_WhenAlreadyBusy()
        {
            var sessionId = Guid.NewGuid();
            var studentId = Guid.NewGuid();

            ArrangeForUpdateSessionTests(sessionId, studentId);
            _viewModel.IsBusy = true;
            await ActForUpdateSessionTests(sessionId, studentId);
            AssertForUpdateSessionTests(sessionId, success: false, severity: InfoBarType.Warning, isBusy: true);
        }

        [TestMethod]
        public async Task UpdateSessionAsync_DBError()
        {
            var sessionId = Guid.NewGuid();
            var studentId = Guid.NewGuid();

            ArrangeForUpdateSessionTests(sessionId, studentId);
            await ActForUpdateSessionTests(sessionId, studentId, dbError: true);
            AssertForUpdateSessionTests(sessionId, success: false, dbError: true, severity: InfoBarType.Error);
        }

        [TestMethod]
        public async Task UpdateSessionAsync()
        {
            var sessionId = Guid.NewGuid();
            var studentId = Guid.NewGuid();

            ArrangeForUpdateSessionTests(sessionId, studentId);
            await ActForUpdateSessionTests(sessionId, studentId);
            AssertForUpdateSessionTests(sessionId, success: true, severity: InfoBarType.Success);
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

        private void ArrangeForDeleteSessionTests(Guid sessionIdWithBill, Guid sessionIdWithoutBill)
        {
            var student = new StudentOption(Guid.NewGuid(), "Student");
            var service = new ServiceSummary(Guid.NewGuid(), "Service", false, 30);
            var date = DateOnly.FromDateTime(new DateTime(1993, 8, 17));
            var sessionWithBill = new SessionSummary
            (sessionIdWithBill, date, "Session with bill", 25, false, student.Id, student.FullName, Guid.NewGuid(), "Invoice_Name", false, 60, 25, false, 5, false, 10, 0.5m, null);
            var sessionWithoutBill = new SessionSummary
            (sessionIdWithoutBill, date, "Session without bill", 25, false, student.Id, student.FullName, null, string.Empty, false, 60, 25, false, 5, false, 10, 0.5m, null);
            _viewModel.Sessions.Add(new SessionViewModel(sessionWithBill));
            _viewModel.Sessions.Add(new SessionViewModel(sessionWithoutBill));
            _viewModel.Students.Add(student);
            _viewModel.Services.Add(service);
        }

        private async Task ActForDeleteSessionTests(Guid sessionId, bool dbError = false)
        {
            //Mock
            if (dbError)
            {
                _mockSessionRepo.Setup(r => r.DeleteAsync(sessionId))
                    .ThrowsAsync(new DbUpdateException("Constraint failed."));
            }
            // Act
            await _viewModel.DeleteSessionAsync(sessionId);
        }

        private void AssertForDeleteSessionTests(Guid sessionId, bool success, InfoBarType severity, bool isBusy = false, 
            bool dbError = false)
        {
            if (success || dbError)
            {
                _mockSessionRepo.Verify(r => r.DeleteAsync(sessionId), Times.Once);
            }
            else
            {
                _mockSessionRepo.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
            }
            VerifyAction(severity, isOpen: true, studentsCount: 1, servicesCount: 1, sessionCount: success ? 1 : 2, 
                isBusy: isBusy);

            if (success)
            {
                var addedSession = _viewModel.Sessions[0];
                Assert.AreEqual("Session with bill", addedSession.Name);
            }
        }

        [TestMethod]
        public async Task DeleteSession_IsBusy()
        {
            _viewModel.IsBusy = true;
            var sessionIdWithBill = Guid.NewGuid();
            var sessionIdWithoutBill = Guid.NewGuid();
            ArrangeForDeleteSessionTests(sessionIdWithBill, sessionIdWithoutBill);
            await ActForDeleteSessionTests(sessionIdWithoutBill);
            AssertForDeleteSessionTests(sessionIdWithoutBill, success: false, severity: InfoBarType.Warning, isBusy: true);
        }

        [TestMethod]
        public async Task DeleteSession_InvalidSession()
        {
            var sessionIdWithBill = Guid.NewGuid();
            var sessionIdWithoutBill = Guid.NewGuid();
            ArrangeForDeleteSessionTests(sessionIdWithBill, sessionIdWithoutBill);
            await ActForDeleteSessionTests(sessionIdWithBill);
            AssertForDeleteSessionTests(sessionIdWithBill, success: false, severity: InfoBarType.Error);
        }

        [TestMethod]
        public async Task DeleteSession_DbError()
        {
            var sessionIdWithBill = Guid.NewGuid();
            var sessionIdWithoutBill = Guid.NewGuid();
            ArrangeForDeleteSessionTests(sessionIdWithBill, sessionIdWithoutBill);
            await ActForDeleteSessionTests(sessionIdWithoutBill, dbError: true);
            AssertForDeleteSessionTests(sessionIdWithoutBill, success: false, dbError: true, severity: InfoBarType.Error);
        }

        [TestMethod]
        public async Task DeleteSession()
        {
            var sessionIdWithBill = Guid.NewGuid();
            var sessionIdWithoutBill = Guid.NewGuid();
            ArrangeForDeleteSessionTests(sessionIdWithBill, sessionIdWithoutBill);
            await ActForDeleteSessionTests(sessionIdWithoutBill);
            AssertForDeleteSessionTests(sessionIdWithoutBill, success: true, severity: InfoBarType.Success);
        }

        // Update Payment status

        private void ArrangeForUpdatePaymentStatusTests(Guid sessionIdWithBill, Guid sessionIdWithoutBill)
        {
            var student = new StudentOption(Guid.NewGuid(), "Student");
            var service = new ServiceSummary(Guid.NewGuid(), "Service", false, 30);
            var date = DateOnly.FromDateTime(new DateTime(1993, 8, 17));
            var sessionWithBill = new SessionSummary
            (sessionIdWithBill, date, "Session with bill", 25, true, student.Id, student.FullName, Guid.NewGuid(), "Invoice_Name", false, 60, 25, false, 5, false, 10, 0.5m, null);
            var sessionWithoutBill = new SessionSummary
            (sessionIdWithoutBill, date, "Session without bill", 25, false, student.Id, student.FullName, null, string.Empty, false, 60, 25, false, 5, false, 10, 0.5m, null);
            _viewModel.Sessions.Add(new SessionViewModel(sessionWithBill));
            _viewModel.Sessions.Add(new SessionViewModel(sessionWithoutBill));
            _viewModel.Students.Add(student);
            _viewModel.Services.Add(service);
        }

        private async Task ActForUpdatePaymentStatusTests(Guid sessionId, bool dbError = false, bool markAsPaid = true)
        {
            //Mock
            if (dbError)
            {
                _mockSessionRepo.Setup(r => r.UpdateSessionsPayment(new List<Guid> { sessionId }, markAsPaid))
                    .ThrowsAsync(new DbUpdateException("Constraint failed."));
            }
            // Act
            await _viewModel.ChangePayment(sessionId);
        }

        private void AssertForUpdatePaymentStatusTests(Guid sessionId, bool success, InfoBarType severity, 
            bool isBusy = false, bool dbError = false, bool markAsPaid = true)
        {
            if (success || dbError)
            {
                _mockSessionRepo.Verify(r => r.UpdateSessionsPayment(new List<Guid> { sessionId }, markAsPaid), Times.Once);
            }
            else
            {
                _mockSessionRepo.Verify(r => r.UpdateSessionsPayment(It.IsAny<List<Guid>>(), It.IsAny<bool>()), Times.Never);
            }
            VerifyAction(severity, isOpen: true, studentsCount: 1, servicesCount: 1, sessionCount: 2,
                isBusy: isBusy);

            if (success)
            {
                var updatedSession = _viewModel.Sessions[1];
                Assert.AreEqual(markAsPaid, updatedSession.IsPaid);
            }
        }

        [TestMethod]
        public async Task UpdatePaymentStatus_IsBusy()
        {
            _viewModel.IsBusy = true;
            var sessionIdWithBill = Guid.NewGuid();
            var sessionIdWithoutBill = Guid.NewGuid();
            ArrangeForUpdatePaymentStatusTests(sessionIdWithBill, sessionIdWithoutBill);
            await ActForUpdatePaymentStatusTests(sessionIdWithoutBill);
            AssertForUpdatePaymentStatusTests(sessionIdWithoutBill, success: false, severity: InfoBarType.Warning, 
                isBusy: true);
        }

        [TestMethod]
        public async Task UpdatePaymentStatus_MarkAsUnpaid()
        {
            var sessionIdWithBill = Guid.NewGuid();
            var sessionIdWithoutBill = Guid.NewGuid();
            ArrangeForUpdatePaymentStatusTests(sessionIdWithBill, sessionIdWithoutBill);
            await ActForUpdatePaymentStatusTests(sessionIdWithBill, markAsPaid: false);
            AssertForUpdatePaymentStatusTests(sessionIdWithBill, success: true, markAsPaid: false, severity: InfoBarType.Success);
        }

        [TestMethod]
        public async Task UpdatePaymentStatus_DbError()
        {
            var sessionIdWithBill = Guid.NewGuid();
            var sessionIdWithoutBill = Guid.NewGuid();
            ArrangeForUpdatePaymentStatusTests(sessionIdWithBill, sessionIdWithoutBill);
            await ActForUpdatePaymentStatusTests(sessionIdWithoutBill, dbError: true);
            AssertForUpdatePaymentStatusTests(sessionIdWithoutBill, success: false, dbError: true, severity: InfoBarType.Error);
        }

        [TestMethod]
        public async Task UpdatePaymentStatus()
        {
            var sessionIdWithBill = Guid.NewGuid();
            var sessionIdWithoutBill = Guid.NewGuid();
            ArrangeForUpdatePaymentStatusTests(sessionIdWithBill, sessionIdWithoutBill);
            await ActForUpdatePaymentStatusTests(sessionIdWithoutBill);
            AssertForUpdatePaymentStatusTests(sessionIdWithoutBill, success: true, severity: InfoBarType.Success);
        }

    }
}
