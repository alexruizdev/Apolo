using Apolo.ViewModels;
using Models;
using Moq;
using Repository;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class BillsViewModelTests
    {
        private Mock<IBillingRepository> _mockBillingRepo = null!;
        private Mock<ISessionRepository> _mockSessionRepo = null!;
        private Mock<IPayerRepository> _mockPayerRepo = null!;
        private Mock<PDF.IWriter> _mockPdfWriter = null!;
        private Mock<IShareService> _mockShareService = null!;
        private Mock<IUserProfileService> _mockUserProfileService = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;
        private BillsViewModel _viewModel = null!;

        [TestInitialize]
        public void TestInit()
        {
            _mockBillingRepo = new Mock<IBillingRepository>();
            _mockSessionRepo = new Mock<ISessionRepository>();
            _mockPayerRepo = new Mock<IPayerRepository>();
            _mockPdfWriter = new Mock<PDF.IWriter>();
            _mockShareService = new Mock<IShareService>();
            _mockUserProfileService = new Mock<IUserProfileService>();
            _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(DummyData.Profile());

            _localizerMock = new Mock<IStringLocalizer>();
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>()))
                .Returns((string key) => key);
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>(), It.IsAny<object[]>()))
                .Returns((string key, object[] args) => args.Length > 0 ? $"{key}:{string.Join("|", args)}" : key);

            _viewModel = new BillsViewModel(
                _mockBillingRepo.Object,
                _mockSessionRepo.Object,
                _mockPayerRepo.Object,
                _mockPdfWriter.Object,
                _mockShareService.Object,
                _localizerMock.Object,
                _mockUserProfileService.Object);
        }

        [TestMethod]
        public void InitialState_DefaultsCorrectly()
        {
            Assert.IsEmpty(_viewModel.Bills);
            Assert.IsEmpty(_viewModel.Payers);
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsFalse(_viewModel.OpenInfoBar);
            Assert.IsTrue(_viewModel.AreFiltersActive);
            Assert.IsNotNull(_viewModel.FilterStartDate);
            Assert.AreEqual(DateOnly.FromDateTime(DateTime.Now.AddMonths(-2)), DateOnly.FromDateTime(_viewModel.FilterStartDate.Value.DateTime));
            Assert.IsNull(_viewModel.FilterEndDate);
            Assert.AreEqual(0, _viewModel.SelectedDocumentTypeIndex);
            Assert.AreEqual(0, _viewModel.SelectedPaymentStatusIndex);
        }

        [TestMethod]
        public void FilterProperties_UpdateAreFiltersActive()
        {
            _viewModel.FilterStartDate = null;
            Assert.IsFalse(_viewModel.AreFiltersActive);

            _viewModel.FilterBillName = "2026";
            Assert.IsTrue(_viewModel.AreFiltersActive);

            _viewModel.FilterBillName = string.Empty;
            _viewModel.SelectedDocumentTypeIndex = 1;
            Assert.IsTrue(_viewModel.AreFiltersActive);

            _viewModel.SelectedDocumentTypeIndex = 0;
            _viewModel.SelectedPaymentStatusIndex = 2;
            Assert.IsTrue(_viewModel.AreFiltersActive);

            _viewModel.SelectedPaymentStatusIndex = 0;
            _viewModel.FilterStartDate = new DateTimeOffset(new DateTime(2026, 1, 1));
            Assert.IsTrue(_viewModel.AreFiltersActive);
        }

        [TestMethod]
        public async Task LoadAsync_WhenBusy_DoesNotCallRepositories()
        {
            _viewModel.IsBusy = true;

            await _viewModel.LoadAsync();

            _mockBillingRepo.Verify(r => r.GetBillsAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DocumentType?>(),
                It.IsAny<bool?>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>()), Times.Never);
        }

        [TestMethod]
        public async Task LoadAsync_PopulatesBillsAndPayersAndPassesFilters()
        {
            var payerId = Guid.NewGuid();
            var summaries = new List<BillSummary>
            {
                new(Guid.NewGuid(), payerId, DocumentType.Invoice, 1, "03-2026-1", new DateTime(2026, 3, 15), 5m, 0m, "Alice Smith", 100m, 2, true),
                new(Guid.NewGuid(), payerId, DocumentType.Ticket, 2, "TCK-03-2026-2", new DateTime(2026, 3, 10), 0m, 0m, "Bob Jones", 50m, 1, false)
            };
            var payerOptions = new List<PayerOption> { new(payerId, "Alice Smith (2)") };

            _viewModel.FilterBillName = "03";
            _viewModel.FilterPayerName = "Alice";
            _viewModel.SelectedDocumentTypeIndex = 1; // Invoice
            _viewModel.SelectedPaymentStatusIndex = 2; // Unpaid
            _viewModel.FilterStartDate = new DateTimeOffset(new DateTime(2026, 3, 1));
            _viewModel.FilterEndDate = new DateTimeOffset(new DateTime(2026, 3, 31));

            _mockBillingRepo
                .Setup(r => r.GetBillsAsync("03", "Alice", DocumentType.Invoice, false, new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31)))
                .ReturnsAsync(summaries);
            _mockPayerRepo
                .Setup(r => r.GetPayerOptionsByUnbilledSessions())
                .ReturnsAsync(payerOptions);

            await _viewModel.LoadAsync();

            Assert.HasCount(2, _viewModel.Bills);
            Assert.HasCount(1, _viewModel.Payers);
            Assert.AreEqual(105m, _viewModel.Bills[0].TotalPrice);
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsFalse(_viewModel.OpenInfoBar);
        }

        [TestMethod]
        public async Task LoadAsync_OnException_ShowsErrorInfoBar()
        {
            _mockBillingRepo
                .Setup(r => r.GetBillsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DocumentType?>(),
                    It.IsAny<bool?>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>()))
                .ThrowsAsync(new InvalidOperationException("DB fail"));

            await _viewModel.LoadAsync();

            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsTrue(_viewModel.OpenInfoBar);
            Assert.AreEqual(InfoBarType.Error, _viewModel.InfoBarType);
            Assert.AreEqual(ResourceKeys.Billing.LoadError, _viewModel.InfoMessage);
        }

        [TestMethod]
        public async Task ClearFiltersAsync_ResetsFiltersAndReloads()
        {
            _viewModel.FilterBillName = "INV";
            _viewModel.FilterPayerName = "Alice";
            _viewModel.SelectedDocumentTypeIndex = 2;
            _viewModel.SelectedPaymentStatusIndex = 1;
            _viewModel.FilterStartDate = new DateTimeOffset(new DateTime(2026, 1, 1));
            _viewModel.FilterEndDate = new DateTimeOffset(new DateTime(2026, 1, 31));

            _mockBillingRepo
                .Setup(r => r.GetBillsAsync("", "", null, null, null, null))
                .ReturnsAsync([]);
            _mockPayerRepo
                .Setup(r => r.GetPayerOptionsByUnbilledSessions())
                .ReturnsAsync([]);

            await _viewModel.ClearFiltersAsync();

            Assert.IsFalse(_viewModel.AreFiltersActive);
            Assert.AreEqual(string.Empty, _viewModel.FilterBillName);
            Assert.AreEqual(0, _viewModel.SelectedDocumentTypeIndex);
            Assert.AreEqual(0, _viewModel.SelectedPaymentStatusIndex);
            Assert.IsNull(_viewModel.FilterStartDate);
            Assert.IsNull(_viewModel.FilterEndDate);
            _mockBillingRepo.Verify(r => r.GetBillsAsync("", "", null, null, null, null), Times.Once);
        }

        [TestMethod]
        public async Task AddBillAsync_CreatesBillAppliesPaymentChangesAndInsertsIntoCollection()
        {
            var payerId = Guid.NewGuid();
            var session1 = new SessionLine(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 3, 5), "Math", "Stu", 40m, false, 60);
            var form = CreateForm(
                new BillViewModel(Helper.NewBill()),
                [new PayerOption(payerId, "Alice")],
                [session1],
                [],
                isEditMode: false);

            form.SelectedPayer = form.Payers[0];
            form.AddAllSessions();
            form.ToggleSessionPayment(form.BillSessions[0]); // mark Paid
            form.Bill.Tip = 10m;
            form.Bill.IrpfPercent = 15m;
            form.Bill.IvaPercent = 21m;
            form.Bill.Type = DocumentType.Invoice;
            form.Bill.SequenceNumber = 7;

            var createdDoc = new BillingDocument(form.Bill.CreatedUTC)
            {
                Id = Guid.NewGuid(),
                PayerId = payerId,
                Type = DocumentType.Invoice,
                SequenceNumber = 7,
                Tip = 10m,
                IrpfPercent = 15m,
                IvaPercent = 21m
            };
            var createdSummary = new BillSummary(createdDoc.Id, payerId, DocumentType.Invoice, 7, createdDoc.DocumentNumber, createdDoc.CreatedUTC, 10m, 15m, "Alice", 40m, 1, true, 21m);

            _mockBillingRepo
                .Setup(r => r.CreateBillAsync(payerId, It.Is<List<Guid>>(ids => ids.SequenceEqual(new[] { session1.Id })), DocumentType.Invoice, form.Bill.CreatedUTC, 10m, 7, 15m, 21m))
                .ReturnsAsync(createdDoc);
            _mockBillingRepo.Setup(r => r.GetBillSummaryAsync(createdDoc.Id)).ReturnsAsync(createdSummary);
            _mockPayerRepo.Setup(r => r.GetPayerOptionsByUnbilledSessions()).ReturnsAsync([]);

            await _viewModel.AddBillAsync(form);

            Assert.HasCount(1, _viewModel.Bills);
            Assert.AreEqual(createdDoc.Id, _viewModel.Bills[0].Id);
            Assert.AreEqual(50m, _viewModel.Bills[0].TotalPrice);
            Assert.IsTrue(_viewModel.Bills[0].IsPaid);
            Assert.AreEqual(InfoBarType.Success, _viewModel.InfoBarType);
            _mockSessionRepo.Verify(r => r.UpdateSessionsPayment(It.Is<IEnumerable<Guid>>(ids => ids.Single() == session1.Id), true), Times.Once);
        }

        [TestMethod]
        public async Task AddBillAsync_DuplicateSequence_FormatsSequenceTakenMessage()
        {
            var payerId = Guid.NewGuid();
            var session1 = new SessionLine(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 3, 5), "Math", "Stu", 40m, false, 60);
            var form = CreateForm(
                new BillViewModel(Helper.NewBill()),
                [new PayerOption(payerId, "Alice")],
                [session1],
                [],
                isEditMode: false);

            form.SelectedPayer = form.Payers[0];
            form.AddAllSessions();
            form.Bill.SequenceNumber = 2;

            _mockBillingRepo
                .Setup(r => r.CreateBillAsync(payerId, It.IsAny<List<Guid>>(), It.IsAny<DocumentType>(), It.IsAny<DateTime>(), It.IsAny<decimal>(), 2, It.IsAny<decimal>(), It.IsAny<decimal>()))
                .ThrowsAsync(new ArgumentException("8"));

            await _viewModel.AddBillAsync(form);

            Assert.IsTrue(_viewModel.OpenInfoBar);
            Assert.AreEqual(InfoBarType.Error, _viewModel.InfoBarType);
            Assert.IsNotNull(_viewModel.InfoMessage);
            Assert.Contains(ResourceKeys.Billing.SequenceTakenReason, _viewModel.InfoMessage);
            Assert.Contains("8", _viewModel.InfoMessage);
        }

        [TestMethod]
        public async Task UpdateBillAsync_PersistsMetadataSessionAddRemoveAndPaymentToggles()
        {
            var billId = Guid.NewGuid();
            var payerId = Guid.NewGuid();
            var existingSession = new SessionLine(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 3, 1), "L1", "Stu", 30m, false, 60);
            var unbilledSession = new SessionLine(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 3, 2), "L2", "Stu", 40m, false, 60);

            var initialSummary = new BillSummary(billId, payerId, DocumentType.Invoice, 2, "03-2026-2", new DateTime(2026, 3, 15), 0m, 0m, "Alice", 30m, 1, false);
            var listVm = new BillViewModel(initialSummary);
            _viewModel.Bills.Add(listVm);

            var form = CreateForm(
                new BillViewModel(initialSummary),
                [],
                [unbilledSession],
                [existingSession],
                isEditMode: true);

            // Remove L1, Add L2, mark L2 paid, set Tip = 5
            form.RemoveSession(form.BillSessions.Single());
            form.AddSession(form.AvailableSessions.Single(l => l.Id == unbilledSession.Id));
            form.ToggleSessionPayment(form.BillSessions.Single());
            form.Bill.Tip = 5m;
            form.Bill.IrpfPercent = 15m;
            form.Bill.IvaPercent = 21m;
            form.Bill.SequenceNumber = 3;

            var updatedSummary = new BillSummary(billId, payerId, DocumentType.Invoice, 3, "03-2026-3", new DateTime(2026, 3, 15), 5m, 15m, "Alice", 40m, 1, true, 21m);
            _mockBillingRepo.Setup(r => r.UpdateBillAsync(
                    billId,
                    DocumentType.Invoice,
                    3,
                    form.Bill.CreatedUTC,
                    5m,
                    15m,
                    21m,
                    It.Is<List<Guid>>(ids => ids.Single() == existingSession.Id),
                    It.Is<List<Guid>>(ids => ids.Single() == unbilledSession.Id),
                    It.Is<List<Guid>>(ids => ids.Single() == unbilledSession.Id),
                    It.Is<List<Guid>>(ids => ids.Count == 0)))
                .ReturnsAsync(new BillingDocument(form.Bill.CreatedUTC) { Id = billId, PayerId = payerId, SequenceNumber = 3, Tip = 5m, IrpfPercent = 15m, IvaPercent = 21m });
            _mockBillingRepo.Setup(r => r.GetBillSummaryAsync(billId)).ReturnsAsync(updatedSummary);
            _mockPayerRepo.Setup(r => r.GetPayerOptionsByUnbilledSessions()).ReturnsAsync([]);

            await _viewModel.UpdateBillAsync(form);

            _mockBillingRepo.Verify(r => r.UpdateBillAsync(
                billId,
                DocumentType.Invoice,
                3,
                form.Bill.CreatedUTC,
                5m,
                15m,
                21m,
                It.Is<List<Guid>>(ids => ids.Single() == existingSession.Id),
                It.Is<List<Guid>>(ids => ids.Single() == unbilledSession.Id),
                It.Is<List<Guid>>(ids => ids.Single() == unbilledSession.Id),
                It.Is<List<Guid>>(ids => ids.Count == 0)), Times.Once);

            Assert.AreEqual(45m, _viewModel.Bills[0].TotalPrice);
            Assert.AreEqual(15m, _viewModel.Bills[0].IrpfPercent);
            Assert.AreEqual(21m, _viewModel.Bills[0].IvaPercent);
            Assert.AreEqual("03-2026-3", _viewModel.Bills[0].Name);
            Assert.IsTrue(_viewModel.Bills[0].IsPaid);
            Assert.AreEqual(InfoBarType.Success, _viewModel.InfoBarType);
        }

        [TestMethod]
        public async Task UpdateBillAsync_DuplicateSequence_FormatsSequenceTakenMessage()
        {
            var billId = Guid.NewGuid();
            var summary = new BillSummary(billId, Guid.NewGuid(), DocumentType.Invoice, 2, "03-2026-2", new DateTime(2026, 3, 15), 0m, 0m, "Alice", 30m, 1, false);
            var form = CreateForm(new BillViewModel(summary), [], [], [], isEditMode: true);

            _mockBillingRepo
                .Setup(r => r.UpdateBillAsync(
                    billId,
                    It.IsAny<DocumentType>(),
                    It.IsAny<int>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<decimal>(),
                    It.IsAny<decimal>(),
                    It.IsAny<decimal>(),
                    It.IsAny<List<Guid>>(),
                    It.IsAny<List<Guid>>(),
                    It.IsAny<List<Guid>>(),
                    It.IsAny<List<Guid>>()))
                .ThrowsAsync(new ArgumentException("8"));

            await _viewModel.UpdateBillAsync(form);

            Assert.IsTrue(_viewModel.OpenInfoBar);
            Assert.AreEqual(InfoBarType.Error, _viewModel.InfoBarType);
            Assert.IsNotNull(_viewModel.InfoMessage);
            Assert.Contains(ResourceKeys.Billing.SequenceTakenReason, _viewModel.InfoMessage);
            Assert.Contains("8", _viewModel.InfoMessage);
        }

        [TestMethod]
        public async Task DeleteBillAsync_RemovesBillFromCollection()
        {
            var summary = new BillSummary(Guid.NewGuid(), Guid.NewGuid(), DocumentType.Invoice, 1, "03-2026-1", DateTime.Today, 0m, 0m, "Alice", 50m, 1, false);
            var vm = new BillViewModel(summary);
            _viewModel.Bills.Add(vm);
            _mockPayerRepo.Setup(r => r.GetPayerOptionsByUnbilledSessions()).ReturnsAsync([]);

            await _viewModel.DeleteBillAsync(vm);

            Assert.IsEmpty(_viewModel.Bills);
            Assert.AreEqual(InfoBarType.Success, _viewModel.InfoBarType);
            _mockBillingRepo.Verify(r => r.DeleteAsync(vm.Id), Times.Once);
        }

        [TestMethod]
        public async Task ExportBillAsync_MissingFolder_ShowsErrorWithoutCallingPdfWriter()
        {
            var profile = DummyData.Profile();
            profile.BillingFolder = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid()}");
            _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(profile);

            var bill = new BillViewModel(new BillSummary(Guid.NewGuid(), Guid.NewGuid(), DocumentType.Invoice, 1, "03-2026-1", DateTime.Today));

            await _viewModel.ExportBillAsync(bill);

            Assert.AreEqual(InfoBarType.Error, _viewModel.InfoBarType);
            Assert.IsTrue(_viewModel.OpenInfoBar);
            _mockPdfWriter.Verify(p => p.GenerateInvoice(It.IsAny<string>(), It.IsAny<PayerSummary>(), It.IsAny<IEnumerable<SessionLine>>(), It.IsAny<UserProfile>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<decimal?>()), Times.Never);
        }

        [TestMethod]
        public async Task ExportBillAsync_ValidInvoice_CallsGenerateInvoiceAndSetsOpenFolderAction()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"apolo-test-{Guid.NewGuid()}");
            Directory.CreateDirectory(tempDir);
            try
            {
                var profile = DummyData.Profile();
                profile.BillingFolder = tempDir;
                profile.GenerateTicketWithInvoice = true;
                profile.IrpfPercent = 7m; // differs from doc.IrpfPercent to ensure bill value is used
                profile.IvaPercent = 10m; // differs from doc.IvaPercent to ensure bill value is used
                _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(profile);

                var payerId = Guid.NewGuid();
                var billId = Guid.NewGuid();
                var date = new DateTime(2026, 3, 10);
                var doc = new BillingDocument(date) { Id = billId, PayerId = payerId, Type = DocumentType.Invoice, SequenceNumber = 4, IrpfPercent = 15m, IvaPercent = 21m };
                var billVm = new BillViewModel(Helper.ConverToBillSumary(doc));
                var payerSummary = new PayerSummary(payerId, "Alice", "Smith", 0m, null, null, null, null);
                var sessions = new List<SessionLine> { new(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 3, 1), "Math", "Stu", 40m, true, 60) };

                _mockBillingRepo.Setup(r => r.GetBill(billId)).ReturnsAsync(doc);
                _mockPayerRepo.Setup(r => r.GetPayerSummaryNoOutstandingAsync(payerId)).ReturnsAsync(payerSummary);
                _mockBillingRepo.Setup(r => r.GetSessionsFromBillAsync(billId)).ReturnsAsync(sessions);

                await _viewModel.ExportBillAsync(billVm);

                Assert.AreEqual(InfoBarType.Success, _viewModel.InfoBarType);
                Assert.IsNotNull(_viewModel.ActionButtonCommand);
                _mockPdfWriter.Verify(p => p.GenerateInvoice(doc.DocumentNumber, payerSummary, It.IsAny<IEnumerable<SessionLine>>(), It.IsAny<UserProfile>(), Path.Combine(tempDir, $"{doc.DocumentNumber}.pdf"), It.IsAny<string>(), 15m, 21m), Times.Once);
                _mockPdfWriter.Verify(p => p.GenerateTicket(doc.DocumentNumber, payerSummary, It.IsAny<IEnumerable<SessionLine>>(), It.IsAny<UserProfile>(), Path.Combine(tempDir, $"{doc.DocumentNumber}-list.pdf"), It.IsAny<string>()), Times.Once);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
        }

        [TestMethod]
        public async Task ShareBillAsync_ValidInvoice_GeneratesPdfAndOpensShareSheet()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"apolo-test-{Guid.NewGuid()}");
            Directory.CreateDirectory(tempDir);
            try
            {
                var profile = DummyData.Profile();
                profile.BillingFolder = tempDir;
                profile.GenerateTicketWithInvoice = false;
                profile.ShareMessageTemplate = "Hi {payer}, attached is {bill}.";
                _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(profile);

                var payerId = Guid.NewGuid();
                var billId = Guid.NewGuid();
                var doc = new BillingDocument(new DateTime(2026, 3, 10)) { Id = billId, PayerId = payerId, Type = DocumentType.Invoice, SequenceNumber = 6 };
                var payerSummary = new PayerSummary(payerId, "Alice", "Smith", 0m, null, null, null, null);
                var sessions = new List<SessionLine> { new(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 3, 1), "Math", "Stu", 40m, true, 60) };
                string expectedPath = Path.Combine(tempDir, $"{doc.DocumentNumber}.pdf");

                _mockBillingRepo.Setup(r => r.GetBill(billId)).ReturnsAsync(doc);
                _mockPayerRepo.Setup(r => r.GetPayerSummaryNoOutstandingAsync(payerId)).ReturnsAsync(payerSummary);
                _mockBillingRepo.Setup(r => r.GetSessionsFromBillAsync(billId)).ReturnsAsync(sessions);

                await _viewModel.ShareBillAsync(new BillViewModel(Helper.ConverToBillSumary(doc)));

                Assert.AreEqual(InfoBarType.Success, _viewModel.InfoBarType);
                Assert.Contains(ResourceKeys.Billing.ShareFileSuccess, _viewModel.InfoMessage!);
                _mockPdfWriter.Verify(p => p.GenerateInvoice(doc.DocumentNumber, payerSummary, It.IsAny<IEnumerable<SessionLine>>(), It.IsAny<UserProfile>(), expectedPath, It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<decimal?>()), Times.Once);
                _mockShareService.Verify(s => s.ShareFileAsync($"{ResourceKeys.Billing.ShareEmailSubject}:{doc.DocumentNumber}", $"Hi Alice Smith, attached is {doc.DocumentNumber}.", expectedPath), Times.Once);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
        }

        private BillingFormViewModel CreateForm(
            BillViewModel bill,
            IEnumerable<PayerOption> payers,
            IEnumerable<SessionLine> unbilled,
            IEnumerable<SessionLine> billSessions,
            bool isEditMode)
        {
            return new BillingFormViewModel(
                bill,
                payers,
                _ => Task.FromResult(unbilled),
                _ => Task.FromResult(billSessions),
                (_, _) => Task.FromResult(1),
                _localizerMock.Object,
                _mockUserProfileService.Object,
                isEditMode);
        }
    }
}
