using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.Effects;
using Repository;
using SkiaSharp;
using System.Globalization;
using Models;

namespace ViewModels
{
    public record MonthOption(int Value, string Name);
    public partial class DashboardViewModel : BaseViewModel
    {
        readonly IDashboardRepository _dashboardRepository;

        // Filters
        [ObservableProperty] private int _selectedYear;
        [ObservableProperty] private MonthOption _selectedMonth;

        public List<int> AvailableYears { get; }
        public List<MonthOption> AvailableMonths { get; }

        // KPIs
        [ObservableProperty] private decimal _currentMonthEarnings;
        [ObservableProperty] private decimal _previousMonthEarnings;
        [ObservableProperty] private decimal _currentMonthTips;
        [ObservableProperty] private decimal _totalUnpaidAmount;
        [ObservableProperty] private int _sessionsThisMonth;
        [ObservableProperty] private decimal _monthlyHoursPerWeek;
        [ObservableProperty] private decimal _yearlyAverageHoursPerWeek;
        [ObservableProperty] private string _monthlyHoursPerWeekText = string.Empty;
        [ObservableProperty] private string _yearlyAverageHoursPerWeekText = string.Empty;
        [ObservableProperty] private decimal _effectiveHourlyRate;
        [ObservableProperty] private decimal _yearlyEffectiveHourlyRate;
        [ObservableProperty] private string _effectiveHourlyRateText = string.Empty;
        [ObservableProperty] private string _yearlyEffectiveHourlyRateText = string.Empty;
        [ObservableProperty] private int _lateCancellationCount;
        [ObservableProperty] private decimal _lateCancellationRate;
        [ObservableProperty] private string _lateCancellationRateText = string.Empty;
        [ObservableProperty] private string _lateCancellationDetailText = string.Empty;
        [ObservableProperty] private string _earningsTrend = string.Empty;

        // Charts
        [ObservableProperty] private ISeries[] _incomeTrendSeries = null!;
        [ObservableProperty] private List<Axis> _xAxes =
        [
            new Axis
            {
                Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"]
            }
        ];
        [ObservableProperty] private ISeries[] _topPayersSeries = null!;
        [ObservableProperty] private Axis[] _topPayersYAxes = null!;
        [ObservableProperty] private Axis[] _topPayersXAxes = null!;
        [ObservableProperty] private ISeries[] _paidVsUnpaidSeries = null!;
        [ObservableProperty] private ISeries[] _revenueByServiceSeries = null!;


        public DashboardViewModel(IDashboardRepository dashboardRepository, IStringLocalizer stringLocalizer, IUserProfileService userProfileService)
            : base(stringLocalizer, userProfileService)
        {
            _dashboardRepository = dashboardRepository;

            // Initialize Filters
            var now = DateTime.Now;
            AvailableYears = [.. Enumerable.Range(now.Year - 5, 6).OrderByDescending(y => y)]; // Last 5 years + current
            AvailableMonths = [.. Enumerable.Range(1, 12).Select(m => new MonthOption(m, CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(m)))];

            SelectedYear = now.Year;
            SelectedMonth = AvailableMonths.First(m => m.Value == now.Month);
        }

        [RelayCommand]
        public async Task LoadAsync()
        {
            if (!SetEnterFunction(ResourceKeys.Dashboard.LoadError)) return;

            await RefreshProfileAsync();

            int year = SelectedYear;
            int month = SelectedMonth.Value;

            var currentPeriod = new DateTime(year, month, 1);
            var prevPeriod = currentPeriod.AddMonths(-1);

            // Load KPIs
            TotalUnpaidAmount = await _dashboardRepository.GetTotalUnpaidAmountAsync();
            SessionsThisMonth = await _dashboardRepository.GetMonthlySessionCountAsync(year, month);
            LateCancellationCount = await _dashboardRepository.GetLateCancellationCountThisMonthAsync(year, month);
            CurrentMonthTips = await _dashboardRepository.GetMonthlyTipsAsync(year, month);
            CurrentMonthEarnings = await _dashboardRepository.GetMonthlyEarningsAsync(year, month);
            PreviousMonthEarnings = await _dashboardRepository.GetMonthlyEarningsAsync(prevPeriod.Year, prevPeriod.Month);
            var monthlyHours = await _dashboardRepository.GetMonthlyHoursWorkedAsync(year, month);
            var yearlyHours = await _dashboardRepository.GetYearlyHoursWorkedAsync(year);

            CalculateEarningsTrend();
            CalculateHoursMetrics(year, month, monthlyHours, yearlyHours);
            CalculateLateCancellationRate();

            // Load Charts
            var currentYearIncomes = await _dashboardRepository.GetYearlyIncomeTrendAsync(year);
            var prevYearIncomes = await _dashboardRepository.GetYearlyIncomeTrendAsync(year - 1);

            CalculateEffectiveHourlyRate(monthlyHours, yearlyHours, currentYearIncomes.Sum());

            // 1. Yearly Income Trend (Current vs Previous Year)
            IncomeTrendSeries =
            [
                new LineSeries<decimal>
                {
                    Values = currentYearIncomes,
                    Name = $"{_loc.Get(ResourceKeys.Dashboard.Income, year)}",
                    Fill = new SolidColorPaint(SKColors.LightBlue.WithAlpha(90)),
                    Stroke = new SolidColorPaint(SKColors.DodgerBlue) { StrokeThickness = 3 },
                    GeometrySize = 10
                },
                new LineSeries<decimal>
                    {
                        Values = prevYearIncomes,
                        Name = $"{_loc.Get(ResourceKeys.Dashboard.Income, year - 1)}",
                        Fill = null, // No fill for the comparison line to keep it clean
                        Stroke = new SolidColorPaint(SKColors.Gray)
                        {
                            StrokeThickness = 2,
                            PathEffect = new DashEffect([5, 5]) // Dashed line
                        },
                        GeometrySize = 0 // Hide points on the comparison line
                    }
            ];

            // 2. Top Payers (Horizontal Bar Chart)
            var topPayers = await _dashboardRepository.GetTopPayersThisMonthAsync(year, month);
            TopPayersSeries =
            [
                new ColumnSeries<decimal>
                {
                    Values = [.. topPayers.Values],
                    Name = _loc.Get(ResourceKeys.Dashboard.TotalAmount),
                    MaxBarWidth = 40, // Keeps the bars from getting too thick
                    DataLabelsPaint = new SolidColorPaint(new SKColor(30, 30, 30)),
                    DataLabelsPosition = LiveChartsCore.Measure.DataLabelsPosition.Right,
                    DataLabelsFormatter = point => CurrencyHelper.Format(point.Model, Currency)
                }
            ];

            TopPayersYAxes =
            [
                new Axis
                {
                    Labels = [.. topPayers.Keys],
                    IsInverted = true, // CRITICAL: Puts the #1 highest payer at the TOP of the chart
                    LabelsPaint = new SolidColorPaint(new SKColor(100, 100, 100)),
                    TextSize = 14,
                    SeparatorsPaint = null // Removes the grid lines behind the names for a cleaner look
                }
            ];

            TopPayersXAxes =
            [
                new Axis
                {
                    Labeler = value => CurrencyHelper.Format(value, Currency), // Formats the bottom axis as currency
                    MinLimit = 0 // Ensures the bars always start exactly from 0
                }
            ];

            // 3. Paid vs Unpaid
            var (paid, unpaid) = await _dashboardRepository.GetPaidVsUnpaidCountThisMonthAsync(year, month);
            PaidVsUnpaidSeries =
            [
                new PieSeries<int> { Values = [paid], Name = _loc.Get(ResourceKeys.Dashboard.Paid) },
                new PieSeries<int> { Values = [unpaid], Name = _loc.Get(ResourceKeys.Dashboard.Unpaid) }
            ];

            // 4. Revenue by Service
            var revenueByService = await _dashboardRepository.GetRevenueByServiceThisMonthAsync(year, month);
            RevenueByServiceSeries = [.. revenueByService.Select(kvp => new PieSeries<decimal>
            {
                Values = [kvp.Value],
                Name = kvp.Key,
                ToolTipLabelFormatter = point => CurrencyHelper.Format(point.Model, Currency)
            })];
            SetExitFunction();
        }

        private void CalculateEarningsTrend()
        {
            if (PreviousMonthEarnings == 0)
            {
                EarningsTrend = CurrentMonthEarnings > 0 ? _loc.Get(ResourceKeys.Dashboard.New) : "0%";
                return;
            }

            var difference = CurrentMonthEarnings - PreviousMonthEarnings;
            var percentage = difference / PreviousMonthEarnings * 100;
            EarningsTrend = $"{(percentage >= 0 ? "+" : "")}{percentage:F1}%";
        }

        private void CalculateHoursMetrics(int year, int month, decimal monthlyHours, decimal yearlyHours)
        {
            var weeksInMonth = DateTime.DaysInMonth(year, month) / 7m;
            MonthlyHoursPerWeek = weeksInMonth > 0 ? Math.Round(monthlyHours / weeksInMonth, 1) : 0m;

            var now = DateTime.Now;
            decimal weeksInYear;
            if (year == now.Year)
            {
                weeksInYear = Math.Max(1m, now.DayOfYear / 7m);
            }
            else if (year < now.Year)
            {
                weeksInYear = (DateTime.IsLeapYear(year) ? 366m : 365m) / 7m;
            }
            else
            {
                weeksInYear = 0m;
            }

            YearlyAverageHoursPerWeek = weeksInYear > 0 ? Math.Round(yearlyHours / weeksInYear, 1) : 0m;
            MonthlyHoursPerWeekText = _loc.Get(ResourceKeys.Dashboard.HoursPerWeekFormat, MonthlyHoursPerWeek);
            YearlyAverageHoursPerWeekText = _loc.Get(ResourceKeys.Dashboard.YearlyHoursAverage, YearlyAverageHoursPerWeek);
        }

        private void CalculateEffectiveHourlyRate(decimal monthlyHours, decimal yearlyHours, decimal yearlyTotalEarnings)
        {
            EffectiveHourlyRate = monthlyHours > 0 ? Math.Round(CurrentMonthEarnings / monthlyHours, 2) : 0m;
            YearlyEffectiveHourlyRate = yearlyHours > 0 ? Math.Round(yearlyTotalEarnings / yearlyHours, 2) : 0m;

            EffectiveHourlyRateText = _loc.Get(
                ResourceKeys.Dashboard.EffectiveHourlyRateFormat,
                CurrencyHelper.Format(EffectiveHourlyRate, Currency));
            YearlyEffectiveHourlyRateText = _loc.Get(
                ResourceKeys.Dashboard.YearlyHourlyRateAverage,
                CurrencyHelper.Format(YearlyEffectiveHourlyRate, Currency));
        }

        private void CalculateLateCancellationRate()
        {
            LateCancellationRate = SessionsThisMonth > 0
                ? Math.Round((decimal)LateCancellationCount / SessionsThisMonth * 100m, 1)
                : 0m;
            LateCancellationRateText = $"{LateCancellationRate:F1}%";
            LateCancellationDetailText = _loc.Get(
                ResourceKeys.Dashboard.LateCancellationDetail,
                LateCancellationCount,
                SessionsThisMonth);
        }
    }
}
