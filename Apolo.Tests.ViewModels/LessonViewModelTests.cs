using Models;
using Moq;
using Repository;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class LessonViewModelTests
    {
        [TestMethod]
        public void Contructor()
        {
            var data = new DummyData();
            Assert.HasCount(44, data.Lessons);
            var l = data.Lessons[0];
            var lesson = new LessonViewModel(data.LessonSummaries[0]);
            Assert.AreEqual(l.Id, lesson.Id);
            Assert.AreEqual(l.StudentId, lesson.StudentId);
            Assert.AreEqual(l.BillingDocumentId, lesson.BillingDocumentId);
            Assert.AreEqual(l.Notes, lesson.Notes);
            Assert.AreEqual(l.Date, lesson.Date);
            Assert.AreEqual(l.Name, lesson.Name);
            Assert.AreEqual(l.FinalPrice, lesson.FinalPrice);
            Assert.AreEqual(l.IsPaid, lesson.IsPaid);
            Assert.AreEqual("Alice Doe", lesson.StudentName);
            Assert.AreEqual("06-2024-4", lesson.BillingName);
            Assert.IsTrue(lesson.IsPricePerHour);
            Assert.AreEqual(l.DurationMinutes, lesson.DurationMinutes);
            Assert.AreEqual(l.BasePrice, lesson.BasePrice);
            Assert.AreEqual(l.IsOnline, lesson.IsOnline);
            Assert.AreEqual(l.TravelAllowance, lesson.TravelAllowance);
            Assert.AreEqual(l.IsWeekendOrHoliday, lesson.IsWeekendOrHoliday);
            Assert.AreEqual(l.WeekendFee, lesson.WeekendFee);
            Assert.AreEqual(l.PriceRounding, lesson.PriceRounding);

            l = data.Lessons[20];
            lesson = new LessonViewModel(data.LessonSummaries[20]);
            Assert.AreEqual(l.Id, lesson.Id);
            Assert.AreEqual(l.StudentId, lesson.StudentId);
            Assert.AreEqual(l.BillingDocumentId, lesson.BillingDocumentId);
            Assert.AreEqual(l.Notes, lesson.Notes);
            Assert.AreEqual(l.Date, lesson.Date);
            Assert.AreEqual(l.Name, lesson.Name);
            Assert.AreEqual(l.FinalPrice, lesson.FinalPrice);
            Assert.AreEqual(l.IsPaid, lesson.IsPaid);
            Assert.AreEqual("Sofia Lopez", lesson.StudentName);
            Assert.AreEqual("09-2024-7", lesson.BillingName);
            Assert.IsFalse(lesson.IsPricePerHour);
            Assert.AreEqual(0, lesson.DurationMinutes);
            Assert.AreEqual(l.BasePrice, lesson.BasePrice);
            Assert.AreEqual(l.IsOnline, lesson.IsOnline);
            Assert.AreEqual(l.TravelAllowance, lesson.TravelAllowance);
            Assert.AreEqual(l.IsWeekendOrHoliday, lesson.IsWeekendOrHoliday);
            Assert.AreEqual(l.WeekendFee, lesson.WeekendFee);
            Assert.AreEqual(l.PriceRounding, lesson.PriceRounding);
        }

        [TestMethod]
        public void RecalculatePrice()
        {
            var lesson = new LessonViewModel(new DummyData().LessonSummaries[0]);
            Assert.AreEqual(40, lesson.FinalPrice);
            lesson.DurationMinutes = 90;
            Assert.AreEqual(60, lesson.FinalPrice);
            lesson.IsOnline = false;
            Assert.AreEqual(65, lesson.FinalPrice);
            lesson.TravelAllowance = 10;
            Assert.AreEqual(70, lesson.FinalPrice);
            lesson.IsWeekendOrHoliday = true;
            Assert.AreEqual(70, lesson.FinalPrice);
            lesson.WeekendFee = 3.5m;
            Assert.AreEqual(75.5m, lesson.FinalPrice);
            lesson.PriceRounding = 0;
            Assert.AreEqual(75.25m, lesson.FinalPrice);
            lesson.IsPricePerHour = false;
            Assert.AreEqual(53.5m, lesson.FinalPrice);
            lesson.IsPricePerHour = true;
            Assert.AreEqual(53.5m, lesson.FinalPrice);
        }

        [TestMethod]
        public void ChangePayment()
        {
            // TODO: can edit implementation should be in lesson view model
            var lesson = new LessonViewModel(new DummyData().LessonSummaries[0]);
            Assert.IsTrue(lesson.IsPaid);
            lesson.ChangePayment();
            Assert.IsFalse(lesson.IsPaid);
        }

        [TestMethod]
        public void Validate()
        {
            var loc = new Mock<IStringLocalizer>();
            loc.Setup(l => l.Get(ResourceKeys.Common.DurationValueValidation)).Returns("Duration validation");
            loc.Setup(l => l.Get(ResourceKeys.Common.PriceValidation)).Returns("Price validation");
            loc.Setup(l => l.Get(ResourceKeys.Common.LessonNameValidation)).Returns("Lesson name validation");

            var lesson = new LessonViewModel(new DummyData().LessonSummaries[0]);
            Assert.IsEmpty(lesson.Validate(loc.Object));
            loc.Verify(l => l.Get(ResourceKeys.Common.DurationValueValidation), Times.Never);
            loc.Verify(l => l.Get(ResourceKeys.Common.PriceValidation), Times.Never);
            loc.Verify(l => l.Get(ResourceKeys.Common.LessonNameValidation), Times.Never);
            lesson.DurationMinutes = 0;
            lesson.BasePrice = 0;
            lesson.Name = "";
            Assert.HasCount(3, lesson.Validate(loc.Object));
            loc.Verify(l => l.Get(ResourceKeys.Common.DurationValueValidation), Times.Once);
            loc.Verify(l => l.Get(ResourceKeys.Common.PriceValidation), Times.Once);
            loc.Verify(l => l.Get(ResourceKeys.Common.LessonNameValidation), Times.Once);
        }

        [TestMethod]
        public void IsEditable()
        {
            var lesson = new LessonViewModel(new DummyData().LessonSummaries[0]);
            var loc = new Mock<IStringLocalizer>();
            loc.Setup(l => l.Get(ResourceKeys.Common.LessonPaidValidation)).Returns("Paid validation");
            loc.Setup(l => l.Get(ResourceKeys.Common.LessonBillValidation)).Returns("Billing validation");
            Assert.HasCount(2, lesson.IsEditable(loc.Object));
            loc.Verify(l => l.Get(ResourceKeys.Common.LessonPaidValidation), Times.Once);
            loc.Verify(l => l.Get(ResourceKeys.Common.LessonBillValidation), Times.Once);
        }

        [TestMethod]
        public void LateCancellation_PreservedAcrossConversionsAndUpdateFrom()
        {
            var summary = new DummyData().LessonSummaries[0] with { IsLateCancellation = true };
            var vm = new LessonViewModel(summary);

            Assert.IsTrue(vm.IsLateCancellation);
            Assert.IsTrue(vm.ToSummary().IsLateCancellation);
            Assert.IsTrue(vm.GetLesson().IsLateCancellation);

            var target = new LessonViewModel(new DummyData().LessonSummaries[1]);
            Assert.IsFalse(target.IsLateCancellation);
            target.UpdateFrom(vm);
            Assert.IsTrue(target.IsLateCancellation);
        }

        private static LessonsBaseViewModel CreateLessonsBaseViewModel()
        {
            var lessonRepo = new Mock<ILessonRepository>();
            var studentRepo = new Mock<IStudentRepository>();
            var serviceRepo = new Mock<IServiceRepository>();
            var loc = new Mock<IStringLocalizer>();
            var profileService = new Mock<IUserProfileService>();
            profileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(DummyData.Profile());

            return new LessonsBaseViewModel(
                lessonRepo.Object,
                studentRepo.Object,
                serviceRepo.Object,
                loc.Object,
                profileService.Object);
        }

        [TestMethod]
        public async Task LessonsBaseViewModel_GetSpecificationOptionsAsync_ReturnsEmpty()
        {
            var vm = CreateLessonsBaseViewModel();

            var result = await vm.GetSpecificationOptionsAsync([Guid.NewGuid()]);

            Assert.IsEmpty(result);
        }

        [TestMethod]
        public async Task LessonsBaseViewModel_UpdateLessonAsync_IsNoOp()
        {
            var vm = CreateLessonsBaseViewModel();
            var lesson = new LessonViewModel(new DummyData().LessonSummaries[0]);

            await vm.UpdateLessonAsync(lesson);

            Assert.IsFalse(vm.IsBusy);
            Assert.IsFalse(vm.OpenInfoBar);
        }

        [TestMethod]
        public async Task LessonsBaseViewModel_AddSpecificationAsync_IsNoOp()
        {
            var vm = CreateLessonsBaseViewModel();
            var spec = new SpecificationViewModel(Helper.NewSpecification(), new UserSetting(DummyData.Profile()));

            await vm.AddSpecificationAsync(spec);

            Assert.IsFalse(vm.IsBusy);
            Assert.IsFalse(vm.OpenInfoBar);
        }

        [TestMethod]
        public async Task LessonsBaseViewModel_UpdateSpecificationAsync_IsNoOp()
        {
            var vm = CreateLessonsBaseViewModel();
            var spec = new SpecificationViewModel(Helper.NewSpecification(), new UserSetting(DummyData.Profile()));

            await vm.UpdateSpecificationAsync(spec);

            Assert.IsFalse(vm.IsBusy);
            Assert.IsFalse(vm.OpenInfoBar);
        }
    }
}
