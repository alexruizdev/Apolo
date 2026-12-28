using Microsoft.EntityFrameworkCore;
using Models;
using Repository;

namespace Apolo.Tests.Data
{
    [TestClass]
    public class LessonRepositoryTests : RepositoryTests
    {
        private LessonRepository _repository = null!;

        [TestInitialize]
        public override void Setup()
        {
            base.Setup();
            _repository = new LessonRepository(_context);
        }

        // --- GET TESTS (Filtering & Projections) ---

        [TestMethod]
        public async Task GetLessonsAsync_FilterByUnpaid_ReturnsCorrectLessons()
        {
            // Filter
            var studentName = "alice";
            var payerName = "doe";
            var isPaid = true;
            var startDate = new DateOnly(2024, 1, 1);
            var endDate = new DateOnly(2024, 12, 1);

            // Act
            var results = (await _repository.GetLessonsAsync(
                studentName, payerName, isPaid, startDate, endDate)).ToList();

            // Assert
            Assert.HasCount(2, results);
            Assert.AreEqual("Math Tutoring - Alice", results[0].Name);
            Assert.AreEqual(60, results[0].DurationMinutes);
            Assert.AreEqual(42, results[0].BasePrice);
            Assert.IsTrue(results[0].IsOnline);
            Assert.AreEqual(5, results[0].TravelAllowance);
            Assert.IsFalse(results[0].IsWeekendOrHoliday);
            Assert.AreEqual(0, results[0].WeekendFee);
            Assert.IsNull(results[0].Notes);
            Assert.IsTrue(results[0].IsPaid);
            Assert.AreEqual(0.5m, results[0].PriceRounding);
        }

        // --- CREATE TESTS ---

        [TestMethod]
        public async Task AddLessonAsync_CreatesLessonAndLessons()
        {
            // Act
            var lesson = new Lesson(new DateOnly(2024, 06, 10), "Guitar Class", isPaid: false, _data.Students[0].Id, null,
                60, 25.0m, false, 0, false, 0, 0.5m, "Note");
            await _repository.AddLessonAsync(lesson);
            var dbLesson = await _context.Lessons.FirstAsync(l => l.Id == lesson.Id, TestContext.CancellationToken);

            // Assert
            Assert.AreEqual("Guitar Class", dbLesson.Name);
            Assert.AreEqual(25.0m, dbLesson.FinalPrice);
            Assert.AreEqual(60, dbLesson.DurationMinutes);
            Assert.AreEqual(25.0m, dbLesson.BasePrice);
            Assert.IsFalse(dbLesson.IsOnline);
            Assert.AreEqual(0, dbLesson.TravelAllowance);
            Assert.IsFalse(dbLesson.IsWeekendOrHoliday);
            Assert.AreEqual(0, dbLesson.WeekendFee);
            Assert.AreEqual(0.5m, dbLesson.PriceRounding);
            Assert.AreEqual("Note", dbLesson.Notes);
            Assert.AreEqual(_data.Students[0].Id, dbLesson.StudentId);
        }

        // --- UPDATE TESTS ---

        [TestMethod]
        public async Task UpdateLessonAsync_InvalidId_ThrowsException()
        {
            // Arrange
            await Assert.ThrowsAsync<InvalidDataException>(async () =>
            {
                var l = new Lesson(DateOnly.FromDateTime(DateTime.Now), "Guitar Class", false, _data.Students[0].Id, null,
                    60, 25.0m, false, 0, false, 0, 0.5m, "Note")
                {
                    Id = Guid.NewGuid()
                };
                await _repository.UpdateLesson(l);
            });
        }

        [TestMethod]
        public async Task UpdateLessonAsync()
        {
            var targetLesson = _data.Lessons[19];
            var l = new Lesson(DateOnly.FromDateTime(DateTime.Now), "Guitar Class", false, targetLesson.StudentId, null,
                60, 25.0m, false, 0, false, 0, 0.5m, "Updated note")
            {
                Id = targetLesson.Id
            };
            await _repository.UpdateLesson(l);
            var dbLesson = await _context.Lessons.FirstAsync(item => item.Id == l.Id, TestContext.CancellationToken);
            Assert.AreEqual("Guitar Class", dbLesson.Name);
            Assert.AreEqual("Updated note", dbLesson.Notes);
            Assert.AreEqual(60, dbLesson.DurationMinutes);
            Assert.AreEqual(25.0m, dbLesson.BasePrice);
            Assert.IsFalse(dbLesson.IsOnline);
            Assert.AreEqual(0, dbLesson.TravelAllowance);
            Assert.IsFalse(dbLesson.IsWeekendOrHoliday);
            Assert.AreEqual(0, dbLesson.WeekendFee);
            Assert.AreEqual(0.5m, dbLesson.PriceRounding);
        }

        [TestMethod]
        public async Task UpdateLessonsAsync()
        {
            var lessonIds = _data.Lessons.
                Where(l => l.StudentId == _data.Students[9].Id).
                Select(l => l.Id).ToList();

            Assert.AreEqual(34, _context.Lessons.Count(a => a.IsPaid));

            await _repository.UpdateLessonsPayment(lessonIds, isPaid: true);

            Assert.AreEqual(39, _context.Lessons.Count(a => a.IsPaid));

        }

        [TestMethod]
        public async Task UpdateLessonsAsyncEmpty()
        {
            await _repository.UpdateLessonsPayment([], isPaid: true);

            Assert.AreEqual(34, _context.Lessons.Count(l => l.IsPaid));

        }

        [TestMethod]
        public async Task UnassignBillToLessons()
        {
            var lessonIds = _data.Lessons.Select(l => l.Id).ToList();

            await _repository.UnassignBillToLessons(lessonIds);

            foreach (var lesson in _context.Lessons)
            {
                Assert.IsNull(lesson.BillingDocumentId);
            }
        }

        [TestMethod]
        public async Task AddAndUpdateLesson_PreservesIsLateCancellation()
        {
            var studentId = _data.Students[0].Id;
            var lesson = new Lesson(
                new DateOnly(2026, 5, 1),
                "Late Cancel Test",
                false,
                studentId,
                null,
                60,
                40m,
                true,
                0m,
                false,
                0m,
                0.5m,
                null,
                isLateCancellation: true);

            await _repository.AddLessonAsync(lesson);

            var summaries = await _repository.GetLessonsAsync("", "", null, new DateOnly(2026, 5, 1), new DateOnly(2026, 5, 1));
            var added = summaries.FirstOrDefault(s => s.Id == lesson.Id);
            Assert.IsNotNull(added);
            Assert.IsTrue(added.IsLateCancellation);

            var updatedLesson = new Lesson(
                lesson.Date,
                lesson.Name,
                false,
                studentId,
                null,
                60,
                40m,
                true,
                0m,
                false,
                0m,
                0.5m,
                null,
                isLateCancellation: false)
            {
                Id = lesson.Id
            };
            await _repository.UpdateLesson(updatedLesson);

            var dbLesson = await _context.Lessons.FindAsync(lesson.Id);
            Assert.IsNotNull(dbLesson);
            Assert.IsFalse(dbLesson.IsLateCancellation);
        }

        public TestContext TestContext { get; set; }
    }
}
