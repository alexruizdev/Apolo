using Microsoft.EntityFrameworkCore;
using Models;
using Repository;

namespace Apolo.Tests.Data
{
    [TestClass]
    public class SessionRepositoryTests : RepositoryTests
    {
        private SessionRepository _repository = null!;

        [TestInitialize]
        public override void Setup()
        {
            base.Setup();
            _repository = new SessionRepository(_context);
        }

        // --- GET TESTS (Filtering & Projections) ---

        [TestMethod]
        public async Task GetSessionsAsync_FilterByUnpaid_ReturnsCorrectSessions()
        {
            // Filter
            var studentName = "alice";
            var payerName = "doe";
            var isPaid = true;
            var startDate = new DateOnly(2024, 1, 1);
            var endDate = new DateOnly(2024, 12, 1);

            // Act
            var results = (await _repository.GetSessionsAsync(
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
        public async Task AddSessionAsync_CreatesSessionAndSessions()
        {
            // Act
            var session = new Session(new DateOnly(2024, 06, 10), "Guitar Class", isPaid: false, _data.Students[0].Id, null,
                60, 25.0m, false, 0, false, 0, 0.5m, "Note");
            await _repository.AddSessionAsync(session);
            var dbSession = await _context.Sessions.FirstAsync(l => l.Id == session.Id, TestContext.CancellationToken);

            // Assert
            Assert.AreEqual("Guitar Class", dbSession.Name);
            Assert.AreEqual(25.0m, dbSession.FinalPrice);
            Assert.AreEqual(60, dbSession.DurationMinutes);
            Assert.AreEqual(25.0m, dbSession.BasePrice);
            Assert.IsFalse(dbSession.IsOnline);
            Assert.AreEqual(0, dbSession.TravelAllowance);
            Assert.IsFalse(dbSession.IsWeekendOrHoliday);
            Assert.AreEqual(0, dbSession.WeekendFee);
            Assert.AreEqual(0.5m, dbSession.PriceRounding);
            Assert.AreEqual("Note", dbSession.Notes);
            Assert.AreEqual(_data.Students[0].Id, dbSession.StudentId);
        }

        // --- UPDATE TESTS ---

        [TestMethod]
        public async Task UpdateSessionAsync_InvalidId_ThrowsException()
        {
            // Arrange
            await Assert.ThrowsAsync<InvalidDataException>(async () =>
            {
                var l = new Session(DateOnly.FromDateTime(DateTime.Now), "Guitar Class", false, _data.Students[0].Id, null,
                    60, 25.0m, false, 0, false, 0, 0.5m, "Note")
                {
                    Id = Guid.NewGuid()
                };
                await _repository.UpdateSession(l);
            });
        }

        [TestMethod]
        public async Task UpdateSessionAsync()
        {
            var targetSession = _data.Sessions[19];
            var l = new Session(DateOnly.FromDateTime(DateTime.Now), "Guitar Class", false, targetSession.StudentId, null,
                60, 25.0m, false, 0, false, 0, 0.5m, "Updated note")
            {
                Id = targetSession.Id
            };
            await _repository.UpdateSession(l);
            var dbSession = await _context.Sessions.FirstAsync(item => item.Id == l.Id, TestContext.CancellationToken);
            Assert.AreEqual("Guitar Class", dbSession.Name);
            Assert.AreEqual("Updated note", dbSession.Notes);
            Assert.AreEqual(60, dbSession.DurationMinutes);
            Assert.AreEqual(25.0m, dbSession.BasePrice);
            Assert.IsFalse(dbSession.IsOnline);
            Assert.AreEqual(0, dbSession.TravelAllowance);
            Assert.IsFalse(dbSession.IsWeekendOrHoliday);
            Assert.AreEqual(0, dbSession.WeekendFee);
            Assert.AreEqual(0.5m, dbSession.PriceRounding);
        }

        [TestMethod]
        public async Task UpdateSessionsAsync()
        {
            var sessionIds = _data.Sessions.
                Where(l => l.StudentId == _data.Students[9].Id).
                Select(l => l.Id).ToList();

            Assert.AreEqual(34, _context.Sessions.Count(a => a.IsPaid));

            await _repository.UpdateSessionsPayment(sessionIds, isPaid: true);

            Assert.AreEqual(39, _context.Sessions.Count(a => a.IsPaid));

        }

        [TestMethod]
        public async Task UpdateSessionsAsyncEmpty()
        {
            await _repository.UpdateSessionsPayment([], isPaid: true);

            Assert.AreEqual(34, _context.Sessions.Count(l => l.IsPaid));

        }

        [TestMethod]
        public async Task UnassignBillToSessions()
        {
            var sessionIds = _data.Sessions.Select(l => l.Id).ToList();

            await _repository.UnassignBillToSessions(sessionIds);

            foreach (var session in _context.Sessions)
            {
                Assert.IsNull(session.BillingDocumentId);
            }
        }

        [TestMethod]
        public async Task AddAndUpdateSession_PreservesIsLateCancellation()
        {
            var studentId = _data.Students[0].Id;
            var session = new Session(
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

            await _repository.AddSessionAsync(session);

            var summaries = await _repository.GetSessionsAsync("", "", null, new DateOnly(2026, 5, 1), new DateOnly(2026, 5, 1));
            var added = summaries.FirstOrDefault(s => s.Id == session.Id);
            Assert.IsNotNull(added);
            Assert.IsTrue(added.IsLateCancellation);

            var updatedSession = new Session(
                session.Date,
                session.Name,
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
                Id = session.Id
            };
            await _repository.UpdateSession(updatedSession);

            var dbSession = await _context.Sessions.FindAsync(session.Id);
            Assert.IsNotNull(dbSession);
            Assert.IsFalse(dbSession.IsLateCancellation);
        }

        public TestContext TestContext { get; set; }
    }
}
