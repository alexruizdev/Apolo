using Repository;

namespace Apolo.Tests.Data
{
    [TestClass]
    public class DashboardRepositoryTests : RepositoryTests
    {
        private DashboardRepository _repository = null!;

        [TestInitialize]
        public override void Setup()
        {
            base.Setup();
            _repository = new DashboardRepository(_context, _archiveContext);
        }


        [TestMethod]
        public async Task TotalUnpaidAmount()
        {
            var total = await _repository.GetTotalUnpaidAmountAsync();
            Assert.AreEqual(595, total);
        }

        [TestMethod]
        public async Task MonthlyEarning()
        {
            var earnings = await _repository.GetMonthlyEarningsAsync(2025, 09);
            Assert.AreEqual(285, earnings);
            earnings = await _repository.GetMonthlyEarningsAsync(2024, 04);
            Assert.AreEqual(35, earnings);
        }

        [TestMethod]
        public async Task SessionCount()
        {
            var count = await _repository.GetMonthlySessionCountAsync(2025, 09);
            Assert.AreEqual(4, count);
            count = await _repository.GetMonthlySessionCountAsync(2024, 04);
            Assert.AreEqual(1, count);
        }

        [TestMethod]
        public async Task YearlyIncome()
        {
            var income = await _repository.GetYearlyIncomeTrendAsync(2024);
            Assert.HasCount(12, income);
            Assert.AreEqual(35, income[0]);
            Assert.AreEqual(101, income[1]);
            Assert.AreEqual(193, income[2]);
            Assert.AreEqual(35, income[3]);
            Assert.AreEqual(0, income[4]);
            Assert.AreEqual(112.5m, income[5]);
            Assert.AreEqual(310, income[6]);
            Assert.AreEqual(180, income[7]);
            Assert.AreEqual(175, income[8]);
            Assert.AreEqual(114.5m, income[9]);
            Assert.AreEqual(136, income[10]);
            Assert.AreEqual(250, income[11]);
        }

        [TestMethod]
        public async Task TopPayers()
        {
            var top = await _repository.GetTopPayersThisMonthAsync(2025, 09);
            Assert.HasCount(2, top);
            Assert.AreEqual(142.5m, top.First().Value);
            top = await _repository.GetTopPayersThisMonthAsync(2024, 04);
            Assert.HasCount(1, top);
            Assert.AreEqual(35, top.First().Value);
        }

        [TestMethod]
        public async Task PaidVsUnpaid()
        {
            var (paid, unpaid) = await _repository.GetPaidVsUnpaidCountThisMonthAsync(2025, 09);
            Assert.AreEqual(4, paid);
            Assert.AreEqual(0, unpaid);
            (paid, unpaid) = await _repository.GetPaidVsUnpaidCountThisMonthAsync(2024, 04);
            Assert.AreEqual(1, paid);
            Assert.AreEqual(0, unpaid);
        }

        [TestMethod]
        public async Task MonthlyTipsAndEarningsIncludePaidTipsOnly()
        {
            // Bills[22] is 2025-09-30 (all paid) -> Olivia Dubois
            var paidLiveBill = await _context.BillingDocuments.FindAsync(_data.Bills[22].Id);
            paidLiveBill!.Tip = 15m;

            // ArchiveBills[3] is 2025-03-30 (all paid) -> Sofia Martinez
            var paidArchiveBill = await _archiveContext.BillingDocuments.FindAsync(_data.ArchiveBills[3].Id);
            paidArchiveBill!.Tip = 10m;

            // Bills[11] is 2026-01-31 (unpaid session) -> should NOT be counted
            var unpaidBill = await _context.BillingDocuments.FindAsync(_data.Bills[11].Id);
            unpaidBill!.Tip = 25m;

            await _context.SaveChangesAsync();
            await _archiveContext.SaveChangesAsync();

            Assert.AreEqual(15m, await _repository.GetMonthlyTipsAsync(2025, 09));
            Assert.AreEqual(300m, await _repository.GetMonthlyEarningsAsync(2025, 09));

            Assert.AreEqual(10m, await _repository.GetMonthlyTipsAsync(2025, 03));
            Assert.AreEqual(0m, await _repository.GetMonthlyTipsAsync(2026, 01));

            var yearlyIncome = await _repository.GetYearlyIncomeTrendAsync(2025);
            Assert.AreEqual(300m, yearlyIncome[8]); // September (index 8): 285 + 15 tip

            var topPayers = await _repository.GetTopPayersThisMonthAsync(2025, 09);
            Assert.AreEqual(15m, topPayers["Olivia Dubois"]);
        }

        [TestMethod]
        public async Task HoursWorked()
        {
            // 2025-09:
            // Live: Charlie 60m + Diana 120m = 180m (3h)
            // Archive: Valentina 60m + Diego 120m = 180m (3h)
            var monthHours = await _repository.GetMonthlyHoursWorkedAsync(2025, 09);
            Assert.AreEqual(6m, monthHours);

            // Add a late cancellation in 2025-09; it should NOT count toward hours worked
            _context.Sessions.Add(new Models.Session(
                new DateOnly(2025, 09, 20),
                "Cancelled session",
                true,
                _data.Clients[0].Id,
                null,
                60,
                40m,
                true,
                0m,
                false,
                0m,
                0.5m,
                null,
                isLateCancellation: true));
            await _context.SaveChangesAsync();

            Assert.AreEqual(6m, await _repository.GetMonthlyHoursWorkedAsync(2025, 09));
            Assert.AreEqual(1, await _repository.GetLateCancellationCountThisMonthAsync(2025, 09));

            var yearHours = await _repository.GetYearlyHoursWorkedAsync(2024);
            Assert.IsGreaterThan(0m, yearHours);
        }

        [TestMethod]
        public async Task RevenueByService()
        {
            var revenue = await _repository.GetRevenueByServiceThisMonthAsync(2025, 09);
            Assert.HasCount(4, revenue);
            Assert.AreEqual(107.5m, revenue.First().Value);
            Assert.AreEqual(285m, revenue.Values.Sum());
        }
    }
}
