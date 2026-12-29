using Moq;
using Repository;
using ViewModels;
using Models;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class DashboardViewModelTests
    {
        private DashboardViewModel _viewModel = null!;

        private Mock<IDashboardRepository> _repositoryMock = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;
        private Mock<IUserProfileService> _userProfileMock = null!;

        [TestInitialize]
        public void TestInit()
        {
            _repositoryMock = new Mock<IDashboardRepository>();
            _localizerMock = new Mock<IStringLocalizer>();
            _userProfileMock = new Mock<IUserProfileService>();
            _userProfileMock.Setup(u => u.LoadProfileAsync()).ReturnsAsync(Models.DummyData.Profile());

            _viewModel = new DashboardViewModel(_repositoryMock.Object, _localizerMock.Object, _userProfileMock.Object);
        }

        [TestMethod]
        public async Task Load()
        {
            List<decimal> current = [950, 1300, 925, 850, 375, 0, 659.5m, 730, 3560, 1020, 1560, 2490];
            List<decimal> previous = [720, 1460, 900, 835, 300, 55, 780.5m, 900, 3200, 870, 1940, 2046];

            Dictionary<string, decimal> topPayers = new(){ 
                { "Payer 1", 350}, 
                { "Payer 2", 164 }, 
                { "Payer 3", 60 }, 
                { "Payer 4", 55 },
                { "Payer 5", 20}
            };

            // Initialize Filters
            _viewModel.SelectedYear = 2025;
            _viewModel.SelectedMonth = _viewModel.AvailableMonths.First(m => m.Value == 9);

            // Is busy
            _viewModel.IsBusy = true;
            await _viewModel.LoadAsync();
            Assert.IsTrue(_viewModel.OpenInfoBar);
            Assert.AreEqual(InfoBarType.Warning, _viewModel.InfoBarType);

            // Normal execution
            _viewModel.IsBusy = false;

            // Mock repository
            _repositoryMock.Setup(r => r.GetTotalUnpaidAmountAsync()).ReturnsAsync(595);
            _repositoryMock.Setup(r => r.GetMonthlySessionCountAsync(2025, 9)).ReturnsAsync(10);
            _repositoryMock.Setup(r => r.GetLateCancellationCountThisMonthAsync(2025, 9)).ReturnsAsync(2);
            _repositoryMock.Setup(r => r.GetMonthlyTipsAsync(2025, 9)).ReturnsAsync(45.5m);
            _repositoryMock.Setup(r => r.GetMonthlyEarningsAsync(2025, 9)).ReturnsAsync(1650);
            _repositoryMock.Setup(r => r.GetMonthlyEarningsAsync(2025, 8)).ReturnsAsync(1935.5m);
            _repositoryMock.Setup(r => r.GetMonthlyHoursWorkedAsync(2025, 9)).ReturnsAsync(30m);
            _repositoryMock.Setup(r => r.GetYearlyHoursWorkedAsync(2025)).ReturnsAsync(365m);
            _repositoryMock.Setup(r => r.GetYearlyIncomeTrendAsync(2025)).ReturnsAsync(current);
            _repositoryMock.Setup(r => r.GetYearlyIncomeTrendAsync(2024)).ReturnsAsync(previous);
            _repositoryMock.Setup(r => r.GetTopPayersThisMonthAsync(2025, 9)).ReturnsAsync(topPayers);
            _repositoryMock.Setup(r => r.GetRevenueByServiceThisMonthAsync(2025, 9)).ReturnsAsync(new Dictionary<string, decimal>
            {
                { "Math Tutoring", 1000m },
                { "Science Tutoring", 650m }
            });
            _repositoryMock.Setup(r => r.GetPaidVsUnpaidCountThisMonthAsync(2025, 9)).ReturnsAsync((10, 3));

            await _viewModel.LoadAsync();

            // Check - Main Info
            _repositoryMock.Verify(r => r.GetTotalUnpaidAmountAsync(), Times.Once);
            Assert.AreEqual(595, _viewModel.TotalUnpaidAmount);

            _repositoryMock.Verify(r => r.GetMonthlySessionCountAsync(2025, 9), Times.Once);
            Assert.AreEqual(10, _viewModel.SessionsThisMonth);

            _repositoryMock.Verify(r => r.GetMonthlyTipsAsync(2025, 9), Times.Once);
            Assert.AreEqual(45.5m, _viewModel.CurrentMonthTips);

            _repositoryMock.Verify(r => r.GetMonthlyHoursWorkedAsync(2025, 9), Times.Once);
            Assert.AreEqual(7.0m, _viewModel.MonthlyHoursPerWeek); // 30 / (30 / 7) = 7.0

            _repositoryMock.Verify(r => r.GetYearlyHoursWorkedAsync(2025), Times.Once);
            Assert.AreEqual(7.0m, _viewModel.YearlyAverageHoursPerWeek); // 365 / (365 / 7) = 7.0

            _repositoryMock.Verify(r => r.GetLateCancellationCountThisMonthAsync(2025, 9), Times.Once);
            Assert.AreEqual(2, _viewModel.LateCancellationCount);
            Assert.AreEqual(20.0m, _viewModel.LateCancellationRate);
            Assert.AreEqual("20.0%", _viewModel.LateCancellationRateText);

            Assert.AreEqual(55.00m, _viewModel.EffectiveHourlyRate); // 1650 / 30
            Assert.AreEqual(Math.Round(current.Sum() / 365m, 2), _viewModel.YearlyEffectiveHourlyRate);

            _repositoryMock.Verify(r => r.GetRevenueByServiceThisMonthAsync(2025, 9), Times.Once);
            Assert.HasCount(2, _viewModel.RevenueByServiceSeries);

            _repositoryMock.Verify(r => r.GetMonthlyEarningsAsync(2025, 9), Times.Once);
            Assert.AreEqual(1650, _viewModel.CurrentMonthEarnings);

            _repositoryMock.Verify(r => r.GetMonthlyEarningsAsync(2025, 8), Times.Once);
            Assert.AreEqual(1935.5m, _viewModel.PreviousMonthEarnings);
            Assert.AreEqual("-14.8%", _viewModel.EarningsTrend);

            // Check - Yearly income
            _repositoryMock.Verify(r => r.GetYearlyIncomeTrendAsync(2025), Times.Once);
            _repositoryMock.Verify(r => r.GetYearlyIncomeTrendAsync(2024), Times.Once);
            Assert.HasCount(2, _viewModel.IncomeTrendSeries);
            Assert.IsNotNull(_viewModel.IncomeTrendSeries[0].Values);
            Assert.IsNotNull(_viewModel.IncomeTrendSeries[1].Values);

            // Check - Top payers
            _repositoryMock.Verify(r => r.GetTopPayersThisMonthAsync(2025, 9), Times.Once);

            // Check - Paid vs Unpaid
            _repositoryMock.Verify(r => r.GetPaidVsUnpaidCountThisMonthAsync(2025, 9), Times.Once);

        }
    }
}
