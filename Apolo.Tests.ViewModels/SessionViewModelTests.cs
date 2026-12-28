using Models;
using Moq;
using Repository;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class SessionViewModelTests
    {
        [TestMethod]
        public void Contructor()
        {
            var data = new DummyData();
            Assert.HasCount(44, data.Sessions);
            var l = data.Sessions[0];
            var session = new SessionViewModel(data.SessionSummaries[0]);
            Assert.AreEqual(l.Id, session.Id);
            Assert.AreEqual(l.StudentId, session.StudentId);
            Assert.AreEqual(l.BillingDocumentId, session.BillingDocumentId);
            Assert.AreEqual(l.Notes, session.Notes);
            Assert.AreEqual(l.Date, session.Date);
            Assert.AreEqual(l.Name, session.Name);
            Assert.AreEqual(l.FinalPrice, session.FinalPrice);
            Assert.AreEqual(l.IsPaid, session.IsPaid);
            Assert.AreEqual("Alice Doe", session.StudentName);
            Assert.AreEqual("06-2024-4", session.BillingName);
            Assert.IsTrue(session.IsPricePerHour);
            Assert.AreEqual(l.DurationMinutes, session.DurationMinutes);
            Assert.AreEqual(l.BasePrice, session.BasePrice);
            Assert.AreEqual(l.IsOnline, session.IsOnline);
            Assert.AreEqual(l.TravelAllowance, session.TravelAllowance);
            Assert.AreEqual(l.IsWeekendOrHoliday, session.IsWeekendOrHoliday);
            Assert.AreEqual(l.WeekendFee, session.WeekendFee);
            Assert.AreEqual(l.PriceRounding, session.PriceRounding);

            l = data.Sessions[20];
            session = new SessionViewModel(data.SessionSummaries[20]);
            Assert.AreEqual(l.Id, session.Id);
            Assert.AreEqual(l.StudentId, session.StudentId);
            Assert.AreEqual(l.BillingDocumentId, session.BillingDocumentId);
            Assert.AreEqual(l.Notes, session.Notes);
            Assert.AreEqual(l.Date, session.Date);
            Assert.AreEqual(l.Name, session.Name);
            Assert.AreEqual(l.FinalPrice, session.FinalPrice);
            Assert.AreEqual(l.IsPaid, session.IsPaid);
            Assert.AreEqual("Sofia Lopez", session.StudentName);
            Assert.AreEqual("09-2024-7", session.BillingName);
            Assert.IsFalse(session.IsPricePerHour);
            Assert.AreEqual(0, session.DurationMinutes);
            Assert.AreEqual(l.BasePrice, session.BasePrice);
            Assert.AreEqual(l.IsOnline, session.IsOnline);
            Assert.AreEqual(l.TravelAllowance, session.TravelAllowance);
            Assert.AreEqual(l.IsWeekendOrHoliday, session.IsWeekendOrHoliday);
            Assert.AreEqual(l.WeekendFee, session.WeekendFee);
            Assert.AreEqual(l.PriceRounding, session.PriceRounding);
        }

        [TestMethod]
        public void RecalculatePrice()
        {
            var session = new SessionViewModel(new DummyData().SessionSummaries[0]);
            Assert.AreEqual(40, session.FinalPrice);
            session.DurationMinutes = 90;
            Assert.AreEqual(60, session.FinalPrice);
            session.IsOnline = false;
            Assert.AreEqual(65, session.FinalPrice);
            session.TravelAllowance = 10;
            Assert.AreEqual(70, session.FinalPrice);
            session.IsWeekendOrHoliday = true;
            Assert.AreEqual(70, session.FinalPrice);
            session.WeekendFee = 3.5m;
            Assert.AreEqual(75.5m, session.FinalPrice);
            session.PriceRounding = 0;
            Assert.AreEqual(75.25m, session.FinalPrice);
            session.IsPricePerHour = false;
            Assert.AreEqual(53.5m, session.FinalPrice);
            session.IsPricePerHour = true;
            Assert.AreEqual(53.5m, session.FinalPrice);
        }

        [TestMethod]
        public void ChangePayment()
        {
            // TODO: can edit implementation should be in session view model
            var session = new SessionViewModel(new DummyData().SessionSummaries[0]);
            Assert.IsTrue(session.IsPaid);
            session.ChangePayment();
            Assert.IsFalse(session.IsPaid);
        }

        [TestMethod]
        public void Validate()
        {
            var loc = new Mock<IStringLocalizer>();
            loc.Setup(l => l.Get(ResourceKeys.Common.DurationValueValidation)).Returns("Duration validation");
            loc.Setup(l => l.Get(ResourceKeys.Common.PriceValidation)).Returns("Price validation");
            loc.Setup(l => l.Get(ResourceKeys.Common.SessionNameValidation)).Returns("Session name validation");

            var session = new SessionViewModel(new DummyData().SessionSummaries[0]);
            Assert.IsEmpty(session.Validate(loc.Object));
            loc.Verify(l => l.Get(ResourceKeys.Common.DurationValueValidation), Times.Never);
            loc.Verify(l => l.Get(ResourceKeys.Common.PriceValidation), Times.Never);
            loc.Verify(l => l.Get(ResourceKeys.Common.SessionNameValidation), Times.Never);
            session.DurationMinutes = 0;
            session.BasePrice = 0;
            session.Name = "";
            Assert.HasCount(3, session.Validate(loc.Object));
            loc.Verify(l => l.Get(ResourceKeys.Common.DurationValueValidation), Times.Once);
            loc.Verify(l => l.Get(ResourceKeys.Common.PriceValidation), Times.Once);
            loc.Verify(l => l.Get(ResourceKeys.Common.SessionNameValidation), Times.Once);
        }

        [TestMethod]
        public void IsEditable()
        {
            var session = new SessionViewModel(new DummyData().SessionSummaries[0]);
            var loc = new Mock<IStringLocalizer>();
            loc.Setup(l => l.Get(ResourceKeys.Common.SessionPaidValidation)).Returns("Paid validation");
            loc.Setup(l => l.Get(ResourceKeys.Common.SessionBillValidation)).Returns("Billing validation");
            Assert.HasCount(2, session.IsEditable(loc.Object));
            loc.Verify(l => l.Get(ResourceKeys.Common.SessionPaidValidation), Times.Once);
            loc.Verify(l => l.Get(ResourceKeys.Common.SessionBillValidation), Times.Once);
        }

        [TestMethod]
        public void LateCancellation_PreservedAcrossConversionsAndUpdateFrom()
        {
            var summary = new DummyData().SessionSummaries[0] with { IsLateCancellation = true };
            var vm = new SessionViewModel(summary);

            Assert.IsTrue(vm.IsLateCancellation);
            Assert.IsTrue(vm.ToSummary().IsLateCancellation);
            Assert.IsTrue(vm.GetSession().IsLateCancellation);

            var target = new SessionViewModel(new DummyData().SessionSummaries[1]);
            Assert.IsFalse(target.IsLateCancellation);
            target.UpdateFrom(vm);
            Assert.IsTrue(target.IsLateCancellation);
        }

        private static SessionsBaseViewModel CreateSessionsBaseViewModel()
        {
            var sessionRepo = new Mock<ISessionRepository>();
            var studentRepo = new Mock<IStudentRepository>();
            var serviceRepo = new Mock<IServiceRepository>();
            var loc = new Mock<IStringLocalizer>();
            var profileService = new Mock<IUserProfileService>();
            profileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(DummyData.Profile());

            return new SessionsBaseViewModel(
                sessionRepo.Object,
                studentRepo.Object,
                serviceRepo.Object,
                loc.Object,
                profileService.Object);
        }

        [TestMethod]
        public async Task SessionsBaseViewModel_GetSpecificationOptionsAsync_ReturnsEmpty()
        {
            var vm = CreateSessionsBaseViewModel();

            var result = await vm.GetSpecificationOptionsAsync([Guid.NewGuid()]);

            Assert.IsEmpty(result);
        }

        [TestMethod]
        public async Task SessionsBaseViewModel_UpdateSessionAsync_IsNoOp()
        {
            var vm = CreateSessionsBaseViewModel();
            var session = new SessionViewModel(new DummyData().SessionSummaries[0]);

            await vm.UpdateSessionAsync(session);

            Assert.IsFalse(vm.IsBusy);
            Assert.IsFalse(vm.OpenInfoBar);
        }

        [TestMethod]
        public async Task SessionsBaseViewModel_AddSpecificationAsync_IsNoOp()
        {
            var vm = CreateSessionsBaseViewModel();
            var spec = new SpecificationViewModel(Helper.NewSpecification(), new UserSetting(DummyData.Profile()));

            await vm.AddSpecificationAsync(spec);

            Assert.IsFalse(vm.IsBusy);
            Assert.IsFalse(vm.OpenInfoBar);
        }

        [TestMethod]
        public async Task SessionsBaseViewModel_UpdateSpecificationAsync_IsNoOp()
        {
            var vm = CreateSessionsBaseViewModel();
            var spec = new SpecificationViewModel(Helper.NewSpecification(), new UserSetting(DummyData.Profile()));

            await vm.UpdateSpecificationAsync(spec);

            Assert.IsFalse(vm.IsBusy);
            Assert.IsFalse(vm.OpenInfoBar);
        }
    }
}
