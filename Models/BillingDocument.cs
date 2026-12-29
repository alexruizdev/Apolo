using Microsoft.EntityFrameworkCore;
using System.Reflection.Metadata;
using System.Xml.Linq;

namespace Models
{
    public enum DocumentType
    {
        Invoice,
        Ticket
    }

    public sealed record BillSummary(Guid? Id, Guid PayerId, DocumentType Type, int SequenceNumber, string Name, DateTime CreatedUTC, decimal Tip = 0m, decimal IrpfPercent = 0m,
        string PayerName = "", decimal SessionsTotal = 0m, int SessionCount = 0, bool IsPaid = false, decimal IvaPercent = 0m)
    { 
        public string Date => CreatedUTC.ToString("dd/MM/yyyy");
        public decimal TotalPrice => SessionsTotal + Tip;
        public decimal IvaAmount => IvaPercent > 0
            ? Math.Round(SessionsTotal * IvaPercent / 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;
        public decimal IrpfAmount => IrpfPercent > 0
            ? Math.Round(SessionsTotal * IrpfPercent / 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;
        public decimal InvoiceTotal => SessionsTotal + IvaAmount - IrpfAmount;
    };

    public sealed class BillingDocument
    {
        public BillingDocument(DateTime createdUTC)
        {
            CreatedUTC = createdUTC;
            Year = createdUTC.Year;
        }
        private BillingDocument() { }

        public Guid Id { get; set; } = Guid.NewGuid();
        public DocumentType Type { get; set; }
        public int SequenceNumber { get; set; }
        public DateTime CreatedUTC { get; private set; }
        public int Year { get; private set; }

        [Precision(18, 2)]
        public decimal Tip { get; set; } = 0;

        [Precision(18, 2)]
        public decimal IrpfPercent { get; set; } = 0;

        [Precision(18, 2)]
        public decimal IvaPercent { get; set; } = 0;

        public void EditDate(DateTime newDate)
        {
            CreatedUTC = newDate;
            Year = newDate.Year;
        }

        // Computed property for display and UI (e.g., "01-2024-0013" or "TCK-03-2024-0015")
        public string DocumentNumber => Type == DocumentType.Invoice
        ? $"{CreatedUTC:MM-yyyy}-{SequenceNumber}"
        : $"TCK-{CreatedUTC:MM-yyyy}-{SequenceNumber}";
    
        public Guid PayerId { get; set; }
        public Payer Payer { get; set; } = null!;

        public ICollection<Session> Lines { get; set; } = [];
    }
}
