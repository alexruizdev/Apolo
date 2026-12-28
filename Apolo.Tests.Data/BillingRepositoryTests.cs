using Microsoft.EntityFrameworkCore;
using Models;
using Repository;

namespace Apolo.Tests.Data
{
    [TestClass]
    public class BillingRepositoryTests : RepositoryTests
    {
        private BillingRepository _repository = null!;

        [TestInitialize]
        public override void Setup()
        {
            base.Setup();
            _repository = new BillingRepository(_context);
        }

        [TestMethod]
        public async Task GetInvoiceSessionsAsyncByPayerId()
        {

            var results = (await _repository.GetUnbilledSessionsAsync(_data.Payers[2].Id)).ToList();

            Assert.HasCount(1, results);

            // Session 3
            int idx = results.FindIndex(r => r.Id == _data.Sessions[19].Id);
            Assert.AreEqual(_data.Sessions[19].Id, results[idx].Id);
            Assert.AreEqual(_data.Sessions[19].Date, results[idx].Date);
            Assert.AreEqual(_data.Sessions[19].Name, results[idx].Name);
            Assert.AreEqual(_data.Students[4].Id, results[idx].StudentId);
            Assert.AreEqual(_data.Students[4].FullName, results[idx].StudentName);
        }

        [TestMethod]
        public async Task CreateInvoiceAsyncEmptySession()
        {
            await Assert.ThrowsAsync<ArgumentException>(async () =>
            {
                await _repository.CreateBillAsync(_data.Payers[0].Id, [], DocumentType.Invoice, new DateTime(2026, 01, 31));
            });

        }

        [TestMethod]
        public async Task CreateInvoiceAsync()
        {
            var sessionIds = _data.Sessions
                .Where(l => l.BillingDocumentId == null && l.StudentId == _data.Students[9].Id)
                .Select(l => l.Id).ToList();

            var entity = await _repository.CreateBillAsync(_data.Payers[7].Id, sessionIds, DocumentType.Invoice, 
                new DateTime(2026, 01, 31));

            var result = await _context.BillingDocuments.ToListAsync(TestContext.CancellationToken);

            Assert.HasCount(25, result);
            Assert.HasCount(4, result.Last().Lines);
            Assert.AreEqual("01-2026-4", entity.DocumentNumber);
        }

        [TestMethod]
        public async Task GetNextSequenceNumberAsync_ReturnsNextAvailablePerTypeAndYear()
        {
            int nextInvoice2026 = await _repository.GetNextSequenceNumberAsync(DocumentType.Invoice, 2026);
            int nextTicket2026 = await _repository.GetNextSequenceNumberAsync(DocumentType.Ticket, 2026);
            int nextInvoice2030 = await _repository.GetNextSequenceNumberAsync(DocumentType.Invoice, 2030);

            Assert.AreEqual(4, nextInvoice2026);
            Assert.AreEqual(3, nextTicket2026);
            Assert.AreEqual(1, nextInvoice2030);
        }

        [TestMethod]
        public async Task CreateBillAsync_CustomSequenceNumber_UsesProvidedSequence()
        {
            var sessionIds = _data.Sessions
                .Where(l => l.BillingDocumentId == null && l.StudentId == _data.Students[9].Id)
                .Select(l => l.Id).ToList();

            var entity = await _repository.CreateBillAsync(
                _data.Payers[7].Id,
                sessionIds,
                DocumentType.Invoice,
                new DateTime(2026, 01, 31),
                0m,
                sequence: 42);

            Assert.AreEqual(42, entity.SequenceNumber);
            Assert.AreEqual("01-2026-42", entity.DocumentNumber);
        }

        [TestMethod]
        public async Task CreateBillAsync_DuplicateSequenceNumber_ThrowsWithNextSequence()
        {
            var sessionIds = _data.Sessions
                .Where(l => l.BillingDocumentId == null && l.StudentId == _data.Students[9].Id)
                .Select(l => l.Id).ToList();

            var ex = await Assert.ThrowsAsync<ArgumentException>(async () =>
            {
                await _repository.CreateBillAsync(
                    _data.Payers[7].Id,
                    sessionIds,
                    DocumentType.Invoice,
                    new DateTime(2026, 01, 31),
                    0m,
                    sequence: 1);
            });

            Assert.AreEqual("4", ex.Message);
        }

        [TestMethod]
        public async Task CreateBillAsync_NonPositiveSequenceNumber_ThrowsArgumentException()
        {
            var sessionIds = _data.Sessions
                .Where(l => l.BillingDocumentId == null && l.StudentId == _data.Students[9].Id)
                .Select(l => l.Id).ToList();

            await Assert.ThrowsAsync<ArgumentException>(async () =>
            {
                await _repository.CreateBillAsync(
                    _data.Payers[7].Id,
                    sessionIds,
                    DocumentType.Invoice,
                    new DateTime(2026, 01, 31),
                    0m,
                    sequence: 0);
            });
        }

        [TestMethod]
        public async Task EditInvoiceAsync()
        {
            var bill = _data.Bills[0];

            var entity = await _repository.EditAsync(bill.Id, DocumentType.Ticket, 20, new DateTime(2024, 08, 30), 15.75m);

            var result = await _context.BillingDocuments.ToListAsync(TestContext.CancellationToken);

            Assert.HasCount(15, result.Where(b => b.Type == DocumentType.Invoice));
            Assert.HasCount(9, result.Where(b => b.Type == DocumentType.Ticket));
            Assert.HasCount(2, result.First(b => b.Id == entity.Id).Lines);
            Assert.AreEqual(15.75m, entity.Tip);
        }

        [TestMethod]
        public async Task CreateBillAsync_NegativeTip_ThrowsArgumentException()
        {
            var sessionIds = _data.Sessions
                .Where(l => l.BillingDocumentId == null && l.StudentId == _data.Students[9].Id)
                .Select(l => l.Id).ToList();

            await Assert.ThrowsAsync<ArgumentException>(async () =>
            {
                await _repository.CreateBillAsync(_data.Payers[7].Id, sessionIds, DocumentType.Invoice,
                    new DateTime(2026, 01, 31), -1m);
            });
        }

        [TestMethod]
        public async Task EditAsync_NegativeTip_ThrowsArgumentException()
        {
            var bill = _data.Bills[0];

            await Assert.ThrowsAsync<ArgumentException>(async () =>
            {
                await _repository.EditAsync(bill.Id, DocumentType.Ticket, 20, new DateTime(2024, 08, 30), -5m);
            });
        }

        [TestMethod]
        public async Task EditAsync_DuplicateSequenceNumber_ThrowsWithNextSequence()
        {
            var targetBill = _data.Bills[0];
            var conflictingBill = _data.Bills.First(b =>
                b.Id != targetBill.Id
                && b.Type == targetBill.Type
                && b.Year == targetBill.Year);

            var expectedNextSequence = _data.Bills
                .Where(b => b.Type == conflictingBill.Type && b.Year == targetBill.Year)
                .Max(b => b.SequenceNumber) + 1;

            var ex = await Assert.ThrowsAsync<ArgumentException>(async () =>
            {
                await _repository.EditAsync(
                    targetBill.Id,
                    conflictingBill.Type,
                    conflictingBill.SequenceNumber,
                    conflictingBill.CreatedUTC);
            });

            Assert.AreEqual($"{expectedNextSequence}", ex.Message);
        }

        [TestMethod]
        public async Task EditAsync_DuplicateSequenceNumberAcrossYears_ReturnsTargetYearNextSequence()
        {
            var targetBill = _data.Bills.First(b => b.Type == DocumentType.Invoice && b.Year == 2024);
            var conflictingBill = _data.Bills.First(b => b.Type == DocumentType.Invoice && b.Year == 2025);

            var expectedNextSequence = _data.Bills
                .Where(b => b.Type == DocumentType.Invoice && b.Year == 2025)
                .Max(b => b.SequenceNumber) + 1;

            var ex = await Assert.ThrowsAsync<ArgumentException>(async () =>
            {
                await _repository.EditAsync(
                    targetBill.Id,
                    conflictingBill.Type,
                    conflictingBill.SequenceNumber,
                    conflictingBill.CreatedUTC);
            });

            Assert.AreEqual($"{expectedNextSequence}", ex.Message);
        }

        [TestMethod]
        public async Task EditAsync_NonPositiveSequenceNumber_ThrowsArgumentException()
        {
            var bill = _data.Bills[0];

            await Assert.ThrowsAsync<ArgumentException>(async () =>
            {
                await _repository.EditAsync(bill.Id, DocumentType.Invoice, 0, bill.CreatedUTC);
            });
        }

        [TestMethod]
        public async Task CreateBillAsync_PersistsIrpfAndIvaPercent()
        {
            var sessionIds = _data.Sessions
                .Where(l => l.BillingDocumentId == null && l.StudentId == _data.Students[9].Id)
                .Select(l => l.Id).ToList();

            var entity = await _repository.CreateBillAsync(
                _data.Payers[7].Id,
                sessionIds,
                DocumentType.Invoice,
                new DateTime(2026, 01, 31),
                tip: 0m,
                sequence: null,
                irpfPercent: 15m,
                ivaPercent: 21m);

            Assert.AreEqual(15m, entity.IrpfPercent);
            Assert.AreEqual(21m, entity.IvaPercent);
        }

        [TestMethod]
        public async Task UpdateBillAsync_InvalidAddedSession_RollsBackAllChanges()
        {
            var bill = _data.Bills[0];
            var originalSequence = bill.SequenceNumber;
            var originalTip = bill.Tip;
            var originalIrpf = bill.IrpfPercent;
            var originalIva = bill.IvaPercent;
            var existingSession = _data.Sessions.First(l => l.BillingDocumentId == bill.Id);
            var alreadyBilledElsewhere = _data.Sessions.First(l => l.BillingDocumentId != null && l.BillingDocumentId != bill.Id);

            await Assert.ThrowsAsync<ArgumentException>(async () =>
            {
                await _repository.UpdateBillAsync(
                    bill.Id,
                    DocumentType.Invoice,
                    originalSequence + 100,
                    bill.CreatedUTC,
                    99m,
                    15m,
                    21m,
                    [existingSession.Id],
                    [alreadyBilledElsewhere.Id],
                    [],
                    []);
            });

            _context.ChangeTracker.Clear();
            var reloadedBill = await _context.BillingDocuments.FindAsync(bill.Id);
            var reloadedSession = await _context.Sessions.FindAsync(existingSession.Id);

            Assert.IsNotNull(reloadedBill);
            Assert.IsNotNull(reloadedSession);
            Assert.AreEqual(originalSequence, reloadedBill.SequenceNumber);
            Assert.AreEqual(originalTip, reloadedBill.Tip);
            Assert.AreEqual(originalIrpf, reloadedBill.IrpfPercent);
            Assert.AreEqual(originalIva, reloadedBill.IvaPercent);
            Assert.AreEqual(bill.Id, reloadedSession.BillingDocumentId);
        }

        [TestMethod]
        public async Task CreateTicketAsync()
        {
            var sessionIds = _data.Sessions
                .Where(l => l.BillingDocumentId == null && l.StudentId == _data.Students[9].Id)
                .Select(l => l.Id).ToList();

            var entity = await _repository.CreateBillAsync(_data.Payers[2].Id, sessionIds, DocumentType.Ticket, 
                new DateTime(2026, 01, 31));

            var result = await _context.BillingDocuments.ToListAsync(TestContext.CancellationToken);

            Assert.HasCount(25, result);
            Assert.HasCount(4, result.Last().Lines);
            Assert.AreEqual("TCK-01-2026-3", entity.DocumentNumber);
        }

        [TestMethod]
        public async Task DeleteInvoiceAsync()
        {

            Assert.HasCount(24, _context.BillingDocuments);

            await _repository.DeleteAsync(_data.Bills[0].Id);

            Assert.HasCount(23, _context.BillingDocuments);
        }

        [TestMethod]
        public async Task DeleteInvoiceAsyncInvalidInvoice()
        {
            await Assert.ThrowsAsync<KeyNotFoundException>(async () =>
            {
                await _repository.DeleteAsync(Guid.NewGuid());
            });
        }

        [TestMethod]
        public async Task GetBillAsync()
        {
            var expectedDocument = _data.Bills[0];
            var document = await _repository.GetBill(expectedDocument.Id);

            Assert.AreEqual(expectedDocument.Id, document.Id);
            Assert.AreEqual(expectedDocument.PayerId, document.PayerId);
            Assert.AreEqual(expectedDocument.Type, document.Type);
            Assert.AreEqual(expectedDocument.SequenceNumber, document.SequenceNumber);
            Assert.AreEqual(expectedDocument.DocumentNumber, document.DocumentNumber);
            Assert.AreEqual(expectedDocument.CreatedUTC, document.CreatedUTC);
        }

        [TestMethod]
        public async Task GetBillAsyncInvalidInvoice()
        {
            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await _repository.GetBill(Guid.NewGuid());
            });
        }

        [TestMethod]
        public async Task GetBillsAsync_NoFilters_ReturnsAllOrderedByDateDescending()
        {
            var results = (await _repository.GetBillsAsync("", "", null, null, null, null)).ToList();

            Assert.HasCount(_data.Bills.Count, results);
            for (int i = 1; i < results.Count; i++)
            {
                Assert.IsTrue(results[i - 1].CreatedUTC >= results[i].CreatedUTC);
            }
        }

        [TestMethod]
        public async Task GetBillsAsync_FilterByBillNameAndTypeAndPayer()
        {
            var expected = _data.Bills[0];
            var payer = _data.Payers.First(p => p.Id == expected.PayerId);

            var byName = (await _repository.GetBillsAsync(expected.DocumentNumber, "", null, null, null, null)).ToList();
            Assert.IsTrue(byName.Any(b => b.Id == expected.Id));

            var byType = (await _repository.GetBillsAsync("", "", expected.Type, null, null, null)).ToList();
            Assert.IsTrue(byType.All(b => b.Type == expected.Type));

            var byPayer = (await _repository.GetBillsAsync("", payer.FirstName, null, null, null, null)).ToList();
            Assert.IsTrue(byPayer.Any());
            Assert.IsTrue(byPayer.All(b => b.PayerName.Contains(payer.FirstName, StringComparison.OrdinalIgnoreCase)));
        }

        [TestMethod]
        public async Task GetBillsAsync_FilterByPaidStatusAndDateRange()
        {
            var all = (await _repository.GetBillsAsync("", "", null, null, null, null)).ToList();
            var paidOnly = (await _repository.GetBillsAsync("", "", null, true, null, null)).ToList();
            var unpaidOnly = (await _repository.GetBillsAsync("", "", null, false, null, null)).ToList();

            Assert.IsTrue(paidOnly.All(b => b.IsPaid));
            Assert.IsTrue(unpaidOnly.All(b => !b.IsPaid));
            Assert.AreEqual(all.Count, paidOnly.Count + unpaidOnly.Count);

            if (all.Count > 0)
            {
                var targetDate = DateOnly.FromDateTime(all[0].CreatedUTC);
                var rangeFiltered = (await _repository.GetBillsAsync("", "", null, null, targetDate, targetDate)).ToList();
                Assert.IsTrue(rangeFiltered.Any(b => b.Id == all[0].Id));
                Assert.IsTrue(rangeFiltered.All(b => DateOnly.FromDateTime(b.CreatedUTC) == targetDate));
            }
        }

        [TestMethod]
        public async Task GetBillSummaryAsync_ReturnsPopulatedSummaryOrNull()
        {
            var doc = _data.Bills[0];
            var summary = await _repository.GetBillSummaryAsync(doc.Id);

            Assert.IsNotNull(summary);
            Assert.AreEqual(doc.Id, summary.Id);
            Assert.AreEqual(doc.DocumentNumber, summary.Name);
            Assert.IsFalse(string.IsNullOrWhiteSpace(summary.PayerName));

            var missing = await _repository.GetBillSummaryAsync(Guid.NewGuid());
            Assert.IsNull(missing);
        }

        [TestMethod]
        public async Task AssignSessionsToBillAsync_AssignsUnbilledSessionsToBill()
        {
            var targetBill = _data.Bills[0];
            var unbilledSession = _data.Sessions.FirstOrDefault(l => l.BillingDocumentId == null);
            Assert.IsNotNull(unbilledSession);

            await _repository.AssignSessionsToBillAsync(targetBill.Id, [unbilledSession.Id]);

            var sessionsFromBill = (await _repository.GetSessionsFromBillAsync(targetBill.Id)).ToList();
            Assert.IsTrue(sessionsFromBill.Any(l => l.Id == unbilledSession.Id));
        }

        [TestMethod]
        public async Task AssignSessionsToBillAsync_UnknownBill_ThrowsKeyNotFoundException()
        {
            var unbilledSession = _data.Sessions.First(l => l.BillingDocumentId == null);

            await Assert.ThrowsAsync<KeyNotFoundException>(async () =>
            {
                await _repository.AssignSessionsToBillAsync(Guid.NewGuid(), [unbilledSession.Id]);
            });
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow(null)]
        public async Task GetBillSuggestionsAsync_NullOrWhitespaceTerm_ReturnsEmpty(string? searchTerm)
        {
            var results = (await _repository.GetBillSuggestionsAsync(searchTerm!)).ToList();

            Assert.IsEmpty(results);
        }

        [TestMethod]
        public async Task GetBillSuggestionsAsync_MatchesDocumentNumberCaseInsensitivelyAndTrims()
        {
            var expected = _data.Bills.First(b => b.Type == DocumentType.Ticket);
            var term = $"  {expected.DocumentNumber.ToLowerInvariant()}  ";

            var results = (await _repository.GetBillSuggestionsAsync(term)).ToList();

            Assert.IsTrue(results.Any(b => b.Id == expected.Id));
            Assert.IsTrue(results.All(b => b.DocumentNumber.Contains(expected.DocumentNumber, StringComparison.OrdinalIgnoreCase)));
        }

        [TestMethod]
        public async Task GetBillSuggestionsAsync_MoreThanTenMatches_ReturnsTopTenOrderedByDateDescending()
        {
            var results = (await _repository.GetBillSuggestionsAsync("-")).ToList();

            Assert.HasCount(10, results);
            for (int i = 1; i < results.Count; i++)
            {
                Assert.IsTrue(results[i - 1].CreatedUTC >= results[i].CreatedUTC);
            }
        }

        [TestMethod]
        public async Task GetBillSuggestionsAsync_NoMatches_ReturnsEmpty()
        {
            var results = (await _repository.GetBillSuggestionsAsync("NO-MATCH-9999")).ToList();

            Assert.IsEmpty(results);
        }

        [TestMethod]
        public async Task AdvancedSearchBillsAsync_NoFilters_ReturnsTopFiveOrderedByDateDescendingWithIncludes()
        {
            var results = (await _repository.AdvancedSearchBillsAsync(null, null, null, null)).ToList();

            Assert.HasCount(5, results);
            for (int i = 1; i < results.Count; i++)
            {
                Assert.IsTrue(results[i - 1].CreatedUTC >= results[i].CreatedUTC);
            }
            Assert.IsTrue(results.All(b => b.Payer is not null));
            Assert.IsTrue(results.All(b => b.Lines is not null));
        }

        [TestMethod]
        public async Task AdvancedSearchBillsAsync_FilterByPayerId_ReturnsOnlyPayersBills()
        {
            var payerId = _data.Bills[0].PayerId;
            var expectedCount = Math.Min(5, _data.Bills.Count(b => b.PayerId == payerId));

            var results = (await _repository.AdvancedSearchBillsAsync(payerId, null, null, null)).ToList();

            Assert.HasCount(expectedCount, results);
            Assert.IsTrue(results.All(b => b.PayerId == payerId));

            var unknownPayerResults = (await _repository.AdvancedSearchBillsAsync(Guid.NewGuid(), null, null, null)).ToList();
            Assert.IsEmpty(unknownPayerResults);
        }

        [TestMethod]
        public async Task AdvancedSearchBillsAsync_FilterByDateRange_ReturnsBillsWithinInclusiveRange()
        {
            var orderedDates = _data.Bills.Select(b => b.CreatedUTC).OrderBy(d => d).ToList();
            var startDate = orderedDates[2];
            var endDate = orderedDates[6];

            var results = (await _repository.AdvancedSearchBillsAsync(null, null, startDate, endDate)).ToList();

            Assert.IsNotEmpty(results);
            Assert.IsLessThanOrEqualTo(5, results.Count);
            Assert.IsTrue(results.All(b => b.CreatedUTC >= startDate && b.CreatedUTC <= endDate));
        }

        [TestMethod]
        public async Task AdvancedSearchBillsAsync_FilterByIsPaid_ReturnsMatchingPaymentStatus()
        {
            var paidResults = (await _repository.AdvancedSearchBillsAsync(null, true, null, null)).ToList();
            var unpaidResults = (await _repository.AdvancedSearchBillsAsync(null, false, null, null)).ToList();

            Assert.IsTrue(paidResults.All(b => b.Lines.All(l => l.IsPaid)));
            Assert.IsTrue(unpaidResults.All(b => b.Lines.Any(l => !l.IsPaid)));
            Assert.IsLessThanOrEqualTo(5, paidResults.Count);
            Assert.IsLessThanOrEqualTo(5, unpaidResults.Count);
        }

        [TestMethod]
        public async Task AdvancedSearchBillsAsync_CombinedFilters_ReturnsMatchingBills()
        {
            var targetBill = await _context.BillingDocuments
                .Include(b => b.Lines)
                .AsNoTracking()
                .FirstAsync(b => b.Lines.Any(), TestContext.CancellationToken);
            var isPaid = targetBill.Lines.All(l => l.IsPaid);

            var results = (await _repository.AdvancedSearchBillsAsync(
                targetBill.PayerId,
                isPaid,
                targetBill.CreatedUTC,
                targetBill.CreatedUTC)).ToList();

            Assert.IsTrue(results.Any(b => b.Id == targetBill.Id));
            Assert.IsTrue(results.All(b => b.PayerId == targetBill.PayerId
                && b.CreatedUTC == targetBill.CreatedUTC
                && (isPaid ? b.Lines.All(l => l.IsPaid) : b.Lines.Any(l => !l.IsPaid))));
        }

        public TestContext TestContext { get; set; }
    }
}
