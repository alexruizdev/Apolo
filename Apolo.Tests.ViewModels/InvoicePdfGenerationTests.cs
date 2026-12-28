using Models;
using Moq;
using PDF;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class InvoicePdfGenerationTests
    {
        private Mock<IStringLocalizer> _localizerMock = null!;
        private Writer _writer = null!;
        private readonly List<string> _tempFiles = [];

        [TestInitialize]
        public void Setup()
        {
            _localizerMock = new Mock<IStringLocalizer>();
            _localizerMock.Setup(l => l.Get(It.IsAny<string>())).Returns<string>(key => key);
            _localizerMock.Setup(l => l.Get(It.IsAny<string>(), It.IsAny<object[]>())).Returns<string, object[]>((key, args) => key);
            _writer = new Writer(_localizerMock.Object);
        }

        [TestCleanup]
        public void Cleanup()
        {
            foreach (var file in _tempFiles)
            {
                if (File.Exists(file))
                {
                    try { File.Delete(file); } catch { }
                }
            }
        }

        private string GetTempPdfPath()
        {
            var path = Path.Combine(Path.GetTempPath(), $"apolo_test_{Guid.NewGuid():N}.pdf");
            _tempFiles.Add(path);
            return path;
        }

        [TestMethod]
        public void GenerateInvoice_WithoutIrpf_GeneratesPdf()
        {
            var user = DummyData.Profile();
            user.IvaPercent = 21;
            user.IrpfPercent = 0;

            var payer = new PayerSummary(Guid.NewGuid(), "Jane", "Doe", 0, "Main St 1", "28001", "Madrid", "12345678Z");
            var sessions = new List<SessionLine>
            {
                new(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 10, 1), "Math Tutoring", "Student 1", 100m, false, 60)
            };

            var filePath = GetTempPdfPath();
            _writer.GenerateInvoice("INV-001", payer, sessions, user, filePath, "15/10/2026");

            Assert.IsTrue(File.Exists(filePath));
            Assert.IsGreaterThan(0, new FileInfo(filePath).Length);
        }

        [TestMethod]
        public void GenerateInvoice_WithIrpfGreaterThanZero_GeneratesPdf()
        {
            var user = DummyData.Profile();
            user.IvaPercent = 21;
            user.IrpfPercent = 15;

            var payer = new PayerSummary(Guid.NewGuid(), "Jane", "Doe", 0, "Main St 1", "28001", "Madrid", "12345678Z");
            var sessions = new List<SessionLine>
            {
                new(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 10, 1), "Math Tutoring", "Student 1", 100m, false, 60),
                new(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 10, 8), "Science Tutoring", "Student 1", 50m, false, 60)
            };

            var filePath = GetTempPdfPath();
            _writer.GenerateInvoice("INV-002", payer, sessions, user, filePath, "15/10/2026", irpfPercent: 15m);

            Assert.IsTrue(File.Exists(filePath));
            Assert.IsGreaterThan(0, new FileInfo(filePath).Length);
        }

        [TestMethod]
        public void CalculateInvoiceTotals_WithIvaAndIrpf_CalculatesExpectedAmounts()
        {
            var (subTotal, ivaAmount, irpfAmount, total) = Writer.CalculateInvoiceTotals(100m, 21m, 15m);

            Assert.AreEqual(100m, subTotal);
            Assert.AreEqual(21m, ivaAmount);
            Assert.AreEqual(15m, irpfAmount);
            Assert.AreEqual(106m, total);
        }

        [TestMethod]
        public void CalculateInvoiceTotals_RoundsAwayFromZeroAndIgnoresZeroIrpf()
        {
            var (_, ivaAmount, irpfAmount, total) = Writer.CalculateInvoiceTotals(33.33m, 21m, 0m);

            Assert.AreEqual(7.00m, ivaAmount);
            Assert.AreEqual(0m, irpfAmount);
            Assert.AreEqual(40.33m, total);
        }

        [TestMethod]
        public void GenerateInvoiceAndTicket_WithLateCancellation_LocalizesAndGeneratesPdf()
        {
            var user = DummyData.Profile();
            var payer = new PayerSummary(Guid.NewGuid(), "Jane", "Doe", 0, "Main St 1", "28001", "Madrid", "12345678Z");
            var sessions = new List<SessionLine>
            {
                new(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 10, 1), "Math Tutoring", "Student 1", 40m, false, 60, IsLateCancellation: true)
            };

            var invoicePath = GetTempPdfPath();
            _writer.GenerateInvoice("INV-003", payer, sessions, user, invoicePath, "15/10/2026");

            var ticketPath = GetTempPdfPath();
            _writer.GenerateTicket("TCK-003", payer, sessions, user, ticketPath, "15/10/2026");

            Assert.IsTrue(File.Exists(invoicePath));
            Assert.IsGreaterThan(0, new FileInfo(invoicePath).Length);
            Assert.IsTrue(File.Exists(ticketPath));
            Assert.IsGreaterThan(0, new FileInfo(ticketPath).Length);
            _localizerMock.Verify(l => l.Get("Invoice/LateCancellation"), Times.Exactly(2));
        }
    }
}
