using Models;
using Moq;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class BillingFormViewModelTests
    {
        private Mock<IUserProfileService> _mockUserProfileService = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;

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
        }

        [TestMethod]
        public void CreateMode_SelectingPayerLoadsUnbilledSessionsAndAddRemoveUpdatesTotals()
        {
            var payerId = Guid.NewGuid();
            var l1 = new SessionLine(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 3, 2), "Physics", "Stu", 40m, false, 60);
            var l2 = new SessionLine(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 3, 1), "Math", "Stu", 35m, false, 60);

            var form = new BillingFormViewModel(
                new BillViewModel(Helper.NewBill()),
                [new PayerOption(payerId, "Alice Smith (2)")],
                id => Task.FromResult<IEnumerable<SessionLine>>(id == payerId ? [l1, l2] : []),
                _ => Task.FromResult<IEnumerable<SessionLine>>([]),
                (_, _) => Task.FromResult(1),
                _localizerMock.Object,
                _mockUserProfileService.Object,
                isEditMode: false);

            Assert.IsFalse(form.IsPrimaryButtonEnabled);

            form.SelectedPayer = form.Payers[0];

            Assert.HasCount(2, form.AvailableSessions);
            Assert.IsEmpty(form.BillSessions);
            Assert.IsFalse(form.IsPrimaryButtonEnabled);

            form.AddSession(form.AvailableSessions[0]);

            Assert.HasCount(1, form.BillSessions);
            Assert.HasCount(1, form.AvailableSessions);
            Assert.AreEqual(40m, form.Bill.TotalPrice);
            Assert.IsTrue(form.IsPrimaryButtonEnabled);

            form.AddAllSessions();

            Assert.HasCount(2, form.BillSessions);
            Assert.IsEmpty(form.AvailableSessions);
            Assert.AreEqual(75m, form.Bill.SessionsTotal);

            form.Bill.Tip = 10m;
            Assert.AreEqual(85m, form.Bill.TotalPrice);

            form.RemoveSession(form.BillSessions[0]);
            Assert.HasCount(1, form.BillSessions);
            Assert.HasCount(1, form.AvailableSessions);
        }

        [TestMethod]
        public void EditMode_TracksAddedRemovedAndPaymentStatusDiffs()
        {
            var billId = Guid.NewGuid();
            var payerId = Guid.NewGuid();
            var l1 = new SessionLine(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 3, 1), "L1", "Stu", 30m, false, 60);
            var l2 = new SessionLine(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 3, 5), "L2", "Stu", 50m, true, 60);
            var l3 = new SessionLine(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 3, 8), "L3", "Stu", 40m, false, 60);

            var bill = new BillViewModel(new BillSummary(billId, payerId, DocumentType.Invoice, 3, "03-2026-3", new DateTime(2026, 3, 10), 5m, 0m, "Alice", 80m, 2, false));

            var form = new BillingFormViewModel(
                bill,
                [],
                _ => Task.FromResult<IEnumerable<SessionLine>>([l3]),
                _ => Task.FromResult<IEnumerable<SessionLine>>([l1, l2]),
                (_, _) => Task.FromResult(1),
                _localizerMock.Object,
                _mockUserProfileService.Object,
                isEditMode: true);

            Assert.HasCount(2, form.BillSessions);
            Assert.HasCount(1, form.AvailableSessions);
            Assert.AreEqual(85m, form.Bill.TotalPrice);
            Assert.IsTrue(form.IsPrimaryButtonEnabled);

            // Toggle L1 from Unpaid -> Paid, toggle L2 from Paid -> Unpaid, remove L2, add L3
            var vmL1 = form.BillSessions.Single(l => l.Id == l1.Id);
            var vmL2 = form.BillSessions.Single(l => l.Id == l2.Id);
            var vmL3 = form.AvailableSessions.Single(l => l.Id == l3.Id);

            form.ToggleSessionPayment(vmL1);
            form.RemoveSession(vmL2);
            form.AddSession(vmL3);

            Assert.AreEqual(new[] { l3.Id }.Single(), form.GetAddedSessionIds().Single());
            Assert.AreEqual(new[] { l2.Id }.Single(), form.GetRemovedSessionIds().Single());
            Assert.AreEqual(new[] { l1.Id }.Single(), form.GetSessionsMarkedPaidIds().Single());
            Assert.IsEmpty(form.GetSessionsMarkedUnpaidIds());

            // Mark all paid & check IsPaid on bill
            form.MarkAllPaid();
            Assert.IsTrue(form.Bill.IsPaid);

            form.MarkAllUnpaid();
            Assert.IsFalse(form.Bill.IsPaid);
            Assert.DoesNotContain(l1.Id, form.GetSessionsMarkedUnpaidIds()); // L1 initially false
        }

        [TestMethod]
        public void Validation_DisablesPrimaryButtonOnNegativeTipZeroSequenceOrEmptySessions()
        {
            var l1 = new SessionLine(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 3, 1), "L1", "Stu", 30m, false, 60);
            var bill = new BillViewModel(new BillSummary(Guid.NewGuid(), Guid.NewGuid(), DocumentType.Invoice, 2, "03-2026-2", DateTime.Today));

            var form = new BillingFormViewModel(
                bill,
                [],
                _ => Task.FromResult<IEnumerable<SessionLine>>([]),
                _ => Task.FromResult<IEnumerable<SessionLine>>([l1]),
                (_, _) => Task.FromResult(1),
                _localizerMock.Object,
                _mockUserProfileService.Object,
                isEditMode: true);

            Assert.IsTrue(form.IsPrimaryButtonEnabled);

            form.Bill.Tip = -2m;
            Assert.IsFalse(form.IsPrimaryButtonEnabled);
            Assert.IsTrue(form.OpenInfoBar);
            Assert.AreEqual(InfoBarType.Error, form.InfoBarType);

            form.Bill.Tip = 0m;
            Assert.IsTrue(form.IsPrimaryButtonEnabled);

            form.Bill.SequenceNumber = 0;
            Assert.IsFalse(form.IsPrimaryButtonEnabled);

            form.Bill.SequenceNumber = 2;
            form.RemoveAllSessions();
            Assert.IsFalse(form.IsPrimaryButtonEnabled);
            Assert.IsTrue(form.OpenInfoBar);
        }

        [TestMethod]
        public void CreateMode_PrepopulatesSequenceNumberAndRefreshesOnTypeOrYearChange()
        {
            var bill = new BillViewModel(new BillSummary(Guid.NewGuid(), Guid.Empty, DocumentType.Invoice, 0, string.Empty, new DateTime(2026, 3, 15)));
            var payerId = Guid.NewGuid();
            var l1 = new SessionLine(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 3, 1), "Math", "Stu", 40m, false, 60);

            var form = new BillingFormViewModel(
                bill,
                [new PayerOption(payerId, "Alice")],
                _ => Task.FromResult<IEnumerable<SessionLine>>([l1]),
                _ => Task.FromResult<IEnumerable<SessionLine>>([]),
                (type, year) => Task.FromResult((type, year) switch
                {
                    (DocumentType.Invoice, 2026) => 5,
                    (DocumentType.Ticket, 2026) => 2,
                    (DocumentType.Ticket, 2025) => 9,
                    _ => 1
                }),
                _localizerMock.Object,
                _mockUserProfileService.Object,
                isEditMode: false);

            Assert.AreEqual(5, form.Bill.SequenceNumber);

            // Custom sequence preserved when changing date within same year
            form.Bill.SequenceNumber = 12;
            form.Bill.Date = new DateOnly(2026, 4, 20);
            Assert.AreEqual(12, form.Bill.SequenceNumber);

            // Changing document type refreshes to next sequence for that type
            form.Bill.Type = DocumentType.Ticket;
            Assert.AreEqual(2, form.Bill.SequenceNumber);

            // Changing year refreshes to next sequence for that year
            form.Bill.Date = new DateOnly(2025, 11, 10);
            Assert.AreEqual(9, form.Bill.SequenceNumber);

            // Sequence <= 0 disables primary button in create mode
            form.SelectedPayer = form.Payers[0];
            form.AddAllSessions();
            Assert.IsTrue(form.IsPrimaryButtonEnabled);

            form.Bill.SequenceNumber = 0;
            Assert.IsFalse(form.IsPrimaryButtonEnabled);
        }
    }
}
