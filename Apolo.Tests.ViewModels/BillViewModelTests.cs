using Models;
using Moq;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class BillViewModelTests
    {
        private Mock<IStringLocalizer> _localizerMock = null!;

        [TestInitialize]
        public void TestInit()
        {
            _localizerMock = new Mock<IStringLocalizer>();
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>()))
                .Returns((string key) => key);
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>(), It.IsAny<object[]>()))
                .Returns((string key, object[] _) => key);
        }

        [TestMethod]
        public void Constructor_MapsAllPropertiesAndComputedTotals()
        {
            var id = Guid.NewGuid();
            var payerId = Guid.NewGuid();
            var created = new DateTime(2026, 4, 10, 14, 30, 0);
            var summary = new BillSummary(id, payerId, DocumentType.Invoice, 12, "04-2026-12", created, 5m, 15m, "Alice Smith", 120m, 3, true, 21m);

            var vm = new BillViewModel(summary);

            Assert.AreEqual(id, vm.Id);
            Assert.AreEqual(payerId, vm.PayerId);
            Assert.AreEqual("Alice Smith", vm.PayerName);
            Assert.AreEqual(DocumentType.Invoice, vm.Type);
            Assert.AreEqual(12, vm.SequenceNumber);
            Assert.AreEqual("04-2026-12", vm.Name);
            Assert.AreEqual(new DateOnly(2026, 4, 10), vm.Date);
            Assert.AreEqual(created, vm.CreatedUTC);
            Assert.AreEqual(5m, vm.Tip);
            Assert.AreEqual(15m, vm.IrpfPercent);
            Assert.AreEqual(21m, vm.IvaPercent);
            Assert.IsTrue(vm.HasIva);
            Assert.IsTrue(vm.HasIrpf);
            Assert.AreEqual("21%", vm.IvaPercentText);
            Assert.AreEqual("15%", vm.IrpfPercentText);
            Assert.AreEqual(120m, vm.SessionsTotal);
            Assert.AreEqual(25.20m, vm.IvaAmount);
            Assert.AreEqual(18.00m, vm.IrpfAmount);
            Assert.AreEqual(-18.00m, vm.NegativeIrpfAmount);
            Assert.AreEqual(127.20m, vm.InvoiceTotal);
            Assert.AreEqual(125m, vm.TotalPrice);
            Assert.AreEqual(3, vm.SessionCount);
            Assert.IsTrue(vm.IsPaid);
            Assert.IsTrue(vm.HasTip);
            Assert.IsTrue(vm.IsInvoice);
            Assert.IsFalse(vm.IsTicket);
            Assert.AreEqual(0, vm.DocumentTypeIndex);
        }

        [TestMethod]
        public void ChangingDocumentTypeOrSequenceOrDate_RefreshesDocumentNumber()
        {
            var summary = new BillSummary(Guid.NewGuid(), Guid.NewGuid(), DocumentType.Invoice, 4, "03-2026-4", new DateTime(2026, 3, 15));
            var vm = new BillViewModel(summary);

            vm.Type = DocumentType.Ticket;
            Assert.AreEqual("TCK-03-2026-4", vm.Name);
            Assert.IsTrue(vm.IsTicket);
            Assert.AreEqual(1, vm.DocumentTypeIndex);

            vm.SequenceNumber = 9;
            Assert.AreEqual("TCK-03-2026-9", vm.Name);

            vm.Date = new DateOnly(2026, 5, 1);
            Assert.AreEqual("TCK-05-2026-9", vm.Name);

            vm.DocumentTypeIndex = 0;
            Assert.AreEqual("05-2026-9", vm.Name);
        }

        [TestMethod]
        public void Validate_ChecksTipAndSequence()
        {
            var vm = new BillViewModel(Helper.NewBill());

            var initialErrors = vm.Validate(_localizerMock.Object);
            Assert.Contains(ResourceKeys.Billing.InvalidSequenceValidation, initialErrors);

            vm.SequenceNumber = 1;
            Assert.IsEmpty(vm.Validate(_localizerMock.Object));

            vm.Tip = -1m;
            var tipErrors = vm.Validate(_localizerMock.Object);
            Assert.Contains(ResourceKeys.Billing.NegativeTipValidation, tipErrors);

            vm.Tip = 0m;
            vm.SequenceNumber = 0;
            var seqErrors = vm.Validate(_localizerMock.Object);
            Assert.Contains(ResourceKeys.Billing.InvalidSequenceValidation, seqErrors);

            vm.SequenceNumber = 2;
            Assert.IsEmpty(vm.Validate(_localizerMock.Object));

            vm.IrpfPercent = -1m;
            Assert.Contains(ResourceKeys.Billing.InvalidIrpfValidation, vm.Validate(_localizerMock.Object));

            vm.IrpfPercent = 101m;
            Assert.Contains(ResourceKeys.Billing.InvalidIrpfValidation, vm.Validate(_localizerMock.Object));

            vm.IrpfPercent = 15m;
            vm.IvaPercent = -1m;
            Assert.Contains(ResourceKeys.Billing.InvalidIvaValidation, vm.Validate(_localizerMock.Object));

            vm.IvaPercent = 101m;
            Assert.Contains(ResourceKeys.Billing.InvalidIvaValidation, vm.Validate(_localizerMock.Object));

            vm.IvaPercent = 21m;
            Assert.IsEmpty(vm.Validate(_localizerMock.Object));
        }

        [TestMethod]
        public void ToSummaryAndApplySummary_RoundTripsData()
        {
            var original = new BillViewModel(new BillSummary(
                Guid.NewGuid(), Guid.NewGuid(), DocumentType.Ticket, 5, "TCK-02-2026-5", new DateTime(2026, 2, 20), 7.5m, 0m, "Bob", 90m, 2, false));

            var copy = new BillViewModel(Helper.NewBill());
            copy.UpdateFrom(original);

            var roundTripped = copy.ToSummary();
            Assert.AreEqual(original.PayerId, roundTripped.PayerId);
            Assert.AreEqual(original.Type, roundTripped.Type);
            Assert.AreEqual(original.SequenceNumber, roundTripped.SequenceNumber);
            Assert.AreEqual(original.TotalPrice, roundTripped.TotalPrice);
            Assert.AreEqual(original.PayerName, roundTripped.PayerName);
        }

        [TestMethod]
        public void InvoiceLine_ToSessionLine_MapsAllPropertiesIncludingUpdatedIsPaid()
        {
            var original = new SessionLine(
                Guid.NewGuid(),
                Guid.NewGuid(),
                new DateOnly(2026, 4, 15),
                "Math Tutoring",
                "Alice Doe",
                45.50m,
                IsPaid: false,
                DurationMinutes: 90,
                IsLateCancellation: true);

            var invoiceLine = new InvoiceLine(original)
            {
                IsPaid = true
            };

            var result = invoiceLine.ToSessionLine();

            Assert.AreEqual(original.Id, result.Id);
            Assert.AreEqual(original.StudentId, result.StudentId);
            Assert.AreEqual(original.Date, result.Date);
            Assert.AreEqual(original.Name, result.Name);
            Assert.AreEqual(original.StudentName, result.StudentName);
            Assert.AreEqual(original.FinalPrice, result.FinalPrice);
            Assert.IsTrue(result.IsPaid);
            Assert.AreEqual(original.DurationMinutes, result.DurationMinutes);
            Assert.AreEqual(original.IsLateCancellation, result.IsLateCancellation);
        }
    }
}
