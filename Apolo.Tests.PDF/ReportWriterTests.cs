using Models;
using PDF;
using System.Text;

namespace Apolo.Tests.PDF
{
    [TestClass]
    public class ReportWriterTests
    {
        private string _tempDir = string.Empty;

        [TestInitialize]
        public void Setup()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), $"ApoloPdfTests_{Guid.NewGuid():N}");
            Directory.CreateDirectory(_tempDir);
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }

        private string GetTempPdfPath(string name) => Path.Combine(_tempDir, $"{name}.pdf");

        private static void AssertValidPdf(string path)
        {
            Assert.IsTrue(File.Exists(path), $"Expected PDF file to exist at {path}");
            var bytes = File.ReadAllBytes(path);
            Assert.IsNotEmpty(bytes, "Expected PDF file to be non-empty.");
            var header = Encoding.ASCII.GetString(bytes, 0, Math.Min(5, bytes.Length));
            Assert.AreEqual("%PDF-", header, "Expected valid PDF header.");
        }

        [TestMethod]
        public void GenerateProposal_FullPerWeekReport_CreatesValidPdf()
        {
            var input = new ProposalInput
            {
                ServiceName = "Piano Sessions",
                BasePrice = 40m,
                IsOnline = false,
                TravelAllowance = 5m,
                IsWeekendOrHoliday = true,
                WeekendFee = 10m,
                IsPricePerHour = true,
                Duration = 90,
                Frequency = 2,
                Unit = FrequencyUnit.PerWeek,
                IncludeFrequencyScalingBudgets = true,
                IncludeAlternativeOperationalScenarios = true,
                IncludeCancellationPolicy = true,
                CancellationPolicyTitle = "Cancellation Policy",
                CancellationPolicyItems =
                [
                    new PolicySectionItem
                    {
                        Subtitle = "24-Hour Notice",
                        Content = "Please notify at least 24 hours in advance.",
                        Note = "Exceptions apply for emergencies."
                    },
                    new PolicySectionItem
                    {
                        Subtitle = string.Empty,
                        Content = "Content without subtitle."
                    },
                    new PolicySectionItem
                    {
                        Subtitle = "Subtitle only"
                    },
                    new PolicySectionItem
                    {
                        Note = "Standalone note."
                    }
                ],
                Currency = "EUR"
            };

            var report = ProposalService.CalculateProposal(input);
            var path = GetTempPdfPath(nameof(GenerateProposal_FullPerWeekReport_CreatesValidPdf));

            new ReportWriter().GenerateProposal(path, report);

            AssertValidPdf(path);
        }

        [TestMethod]
        public void GenerateProposal_MinimalPerMonthReport_CreatesValidPdf()
        {
            var input = new ProposalInput
            {
                ServiceName = "Online Tutoring",
                BasePrice = 30m,
                IsOnline = true,
                TravelAllowance = 0m,
                IsWeekendOrHoliday = false,
                WeekendFee = 0m,
                IsPricePerHour = false,
                Duration = 60,
                Frequency = 4,
                Unit = FrequencyUnit.PerMonth,
                IncludeFrequencyScalingBudgets = false,
                IncludeAlternativeOperationalScenarios = false,
                IncludeCancellationPolicy = false,
                Currency = "USD"
            };

            var report = ProposalService.CalculateProposal(input);
            var path = GetTempPdfPath(nameof(GenerateProposal_MinimalPerMonthReport_CreatesValidPdf));

            new ReportWriter().GenerateProposal(path, report);

            AssertValidPdf(path);
        }

        [TestMethod]
        public void GenerateProposal_PerMonthWithScalingBudgetsAndEmptyPolicy_CreatesValidPdf()
        {
            var input = new ProposalInput
            {
                ServiceName = "Monthly Coaching",
                BasePrice = 50m,
                IsOnline = true,
                IsWeekendOrHoliday = false,
                IsPricePerHour = false,
                Duration = 60,
                Frequency = 4,
                Unit = FrequencyUnit.PerMonth,
                IncludeFrequencyScalingBudgets = true,
                IncludeAlternativeOperationalScenarios = false,
                IncludeCancellationPolicy = true,
                CancellationPolicyTitle = "   ",
                CancellationPolicyItems = [],
                Currency = "EUR"
            };

            var report = ProposalService.CalculateProposal(input);
            var path = GetTempPdfPath(nameof(GenerateProposal_PerMonthWithScalingBudgetsAndEmptyPolicy_CreatesValidPdf));

            new ReportWriter().GenerateProposal(path, report);

            AssertValidPdf(path);
        }

        [TestMethod]
        public void GenerateProposal_CancellationPolicyTitleOnly_CreatesValidPdf()
        {
            var input = new ProposalInput
            {
                ServiceName = "Workshop",
                BasePrice = 60m,
                IsOnline = true,
                Frequency = 1,
                Unit = FrequencyUnit.PerMonth,
                IncludeCancellationPolicy = true,
                CancellationPolicyTitle = "Terms & Conditions",
                CancellationPolicyItems = []
            };

            var report = ProposalService.CalculateProposal(input);
            var path = GetTempPdfPath(nameof(GenerateProposal_CancellationPolicyTitleOnly_CreatesValidPdf));

            new ReportWriter().GenerateProposal(path, report);

            AssertValidPdf(path);
        }

        [TestMethod]
        public void GenerateProposal_CancellationPolicyItemsOnly_CreatesValidPdf()
        {
            var input = new ProposalInput
            {
                ServiceName = "Mentoring",
                BasePrice = 75m,
                IsOnline = true,
                Frequency = 2,
                Unit = FrequencyUnit.PerMonth,
                IncludeCancellationPolicy = true,
                CancellationPolicyTitle = string.Empty,
                CancellationPolicyItems =
                [
                    new PolicySectionItem
                    {
                        Content = "Cancellations within 24 hours are billed at 50%."
                    }
                ]
            };

            var report = ProposalService.CalculateProposal(input);
            var path = GetTempPdfPath(nameof(GenerateProposal_CancellationPolicyItemsOnly_CreatesValidPdf));

            new ReportWriter().GenerateProposal(path, report);

            AssertValidPdf(path);
        }

        [TestMethod]
        public void GenerateProposal_CancellationPolicyNullItems_CreatesValidPdf()
        {
            var report = ProposalService.CalculateProposal(new ProposalInput
            {
                ServiceName = "Consultation",
                BasePrice = 100m,
                IsOnline = true,
                Frequency = 1,
                Unit = FrequencyUnit.PerMonth,
                IncludeCancellationPolicy = true,
                CancellationPolicyTitle = "Cancellation Notice"
            });
            report.CancellationPolicyItems = null!;

            var path = GetTempPdfPath(nameof(GenerateProposal_CancellationPolicyNullItems_CreatesValidPdf));

            new ReportWriter().GenerateProposal(path, report);

            AssertValidPdf(path);
        }
    }
}
