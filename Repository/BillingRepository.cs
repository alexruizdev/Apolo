using Microsoft.EntityFrameworkCore;
using Models;
using System.Data;

namespace Repository
{
    public sealed class BillingRepository(ApoloContext context) : IBillingRepository
    {
        private readonly ApoloContext _context = context;

        public async Task<IEnumerable<SessionLine>> GetUnbilledSessionsAsync(Guid payerId)
        {
            // 1. Fetch only the raw 'ingredients' from SQL
            return await _context.Sessions
                .AsNoTracking()
                .Where(l => l.Student.PayerId == payerId && l.BillingDocumentId == null && !l.IsPaid)
                .OrderBy(l => l.Date)
                .Select(l => new SessionLine(l.Id, l.StudentId, l.Date, l.Name, l.Student.FullName, l.FinalPrice, l.IsPaid, l.DurationMinutes, l.IsLateCancellation))
                .ToListAsync();
        }

        public async Task<IEnumerable<SessionLine>> GetSessionsFromBillAsync(Guid billId)
        {
            // 1. Fetch only the raw 'ingredients' from SQL
            return await _context.Sessions
                .AsNoTracking()
                .Where(l => l.BillingDocumentId == billId)
                .OrderBy(l => l.Date)
                .Select(l => new SessionLine(l.Id, l.StudentId, l.Date, l.Name, l.Student.FullName, l.FinalPrice, l.IsPaid, l.DurationMinutes, l.IsLateCancellation))
                .ToListAsync();
        }

        public async Task<int> GetNextSequenceNumberAsync(DocumentType type, int year)
        {
            var maxSequence = await _context.BillingDocuments
                .Where(bd => bd.Type == type && bd.Year == year)
                .MaxAsync(bd => (int?)bd.SequenceNumber) ?? 0;

            return maxSequence + 1;
        }

        public async Task<BillingDocument> CreateBillAsync(Guid payerId, List<Guid> ids, DocumentType type, DateTime date, decimal tip = 0m, int? sequence = null, decimal irpfPercent = 0m, decimal ivaPercent = 0m)
        {
            if (ids.Count == 0)
                throw new ArgumentException($"Cannot create {type} without any session.");

            if (tip < 0)
                throw new ArgumentException("Tip cannot be negative.", nameof(tip));

            if (irpfPercent < 0 || irpfPercent > 100)
                throw new ArgumentException("IRPF percent must be between 0 and 100.", nameof(irpfPercent));

            if (ivaPercent < 0 || ivaPercent > 100)
                throw new ArgumentException("IVA percent must be between 0 and 100.", nameof(ivaPercent));

            if (sequence.HasValue && sequence.Value <= 0)
                throw new ArgumentException("Sequence number must be greater than 0.", nameof(sequence));

            var sessionsToBill = await _context.Sessions
                .Where(l => ids.Contains(l.Id) && l.BillingDocumentId == null)
                .ToListAsync();

            if (sessionsToBill.Count != ids.Count)
                throw new ArgumentException($"Invalid sessions selected.");

            int sequenceNumber;
            if (sequence.HasValue)
            {
                bool isTaken = await _context.BillingDocuments
                    .AnyAsync(bd => bd.Type == type
                         && bd.Year == date.Year
                         && bd.SequenceNumber == sequence.Value);

                if (isTaken)
                {
                    int nextSequence = await GetNextSequenceNumberAsync(type, date.Year);
                    throw new ArgumentException($"{nextSequence}");
                }

                sequenceNumber = sequence.Value;
            }
            else
            {
                sequenceNumber = await GetNextSequenceNumberAsync(type, date.Year);
            }

            var doc = new BillingDocument(date)
            {
                PayerId = payerId,
                Type = type,
                SequenceNumber = sequenceNumber,
                Tip = tip,
                IrpfPercent = irpfPercent,
                IvaPercent = ivaPercent
            };

            foreach (var session in sessionsToBill)
                doc.Lines.Add(session);

            _context.BillingDocuments.Add(doc);
            await _context.SaveChangesAsync();

            return doc;
        }

        public async Task DeleteAsync(Guid id)
        {
            var entity = await _context.BillingDocuments.FindAsync(id)
                         ?? throw new KeyNotFoundException($"Billing document with ID {id} was not found.");

            _context.BillingDocuments.Remove(entity);
            await _context.SaveChangesAsync();
        }

        public async Task<BillingDocument> EditAsync(Guid id, DocumentType type, int sequence, DateTime newDate, decimal tip = 0m, decimal irpfPercent = 0m, decimal ivaPercent = 0m)
        {
            if (tip < 0)
                throw new ArgumentException("Tip cannot be negative.", nameof(tip));

            if (irpfPercent < 0 || irpfPercent > 100)
                throw new ArgumentException("IRPF percent must be between 0 and 100.", nameof(irpfPercent));

            if (ivaPercent < 0 || ivaPercent > 100)
                throw new ArgumentException("IVA percent must be between 0 and 100.", nameof(ivaPercent));

            if (sequence <= 0)
                throw new ArgumentException("Sequence number must be greater than 0.", nameof(sequence));

            var entity = await _context.BillingDocuments.FindAsync(id)
                         ?? throw new KeyNotFoundException($"Billing document with ID {id} was not found.");

            bool isTaken = await _context.BillingDocuments
                .AnyAsync(bd => bd.Id != id
                     && bd.Type == type
                     && bd.Year == newDate.Year
                     && bd.SequenceNumber == sequence);

            if (isTaken)
            {
                int nextSequence = await GetNextSequenceNumberAsync(type, newDate.Year);
                throw new ArgumentException($"{nextSequence}");
            }

            entity.SequenceNumber = sequence;
            entity.Type = type;
            entity.Tip = tip;
            entity.IrpfPercent = irpfPercent;
            entity.IvaPercent = ivaPercent;
            entity.EditDate(newDate);

            await _context.SaveChangesAsync();

            return entity;
        }

        public async Task<BillingDocument> UpdateBillAsync(
            Guid id,
            DocumentType type,
            int sequence,
            DateTime newDate,
            decimal tip,
            decimal irpfPercent,
            decimal ivaPercent,
            List<Guid> removedSessionIds,
            List<Guid> addedSessionIds,
            List<Guid> markPaidIds,
            List<Guid> markUnpaidIds)
        {
            if (tip < 0)
                throw new ArgumentException("Tip cannot be negative.", nameof(tip));

            if (irpfPercent < 0 || irpfPercent > 100)
                throw new ArgumentException("IRPF percent must be between 0 and 100.", nameof(irpfPercent));

            if (ivaPercent < 0 || ivaPercent > 100)
                throw new ArgumentException("IVA percent must be between 0 and 100.", nameof(ivaPercent));

            if (sequence <= 0)
                throw new ArgumentException("Sequence number must be greater than 0.", nameof(sequence));

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var entity = await _context.BillingDocuments.FindAsync(id)
                         ?? throw new KeyNotFoundException($"Billing document with ID {id} was not found.");

            bool isTaken = await _context.BillingDocuments
                .AnyAsync(bd => bd.Id != id
                     && bd.Type == type
                     && bd.Year == newDate.Year
                     && bd.SequenceNumber == sequence);

            if (isTaken)
            {
                int nextSequence = await GetNextSequenceNumberAsync(type, newDate.Year);
                throw new ArgumentException($"{nextSequence}");
            }

            entity.SequenceNumber = sequence;
            entity.Type = type;
            entity.Tip = tip;
            entity.IrpfPercent = irpfPercent;
            entity.IvaPercent = ivaPercent;
            entity.EditDate(newDate);

            if (removedSessionIds.Count > 0)
            {
                var toRemove = await _context.Sessions
                    .Where(l => removedSessionIds.Contains(l.Id) && l.BillingDocumentId == id)
                    .ToListAsync();

                foreach (var session in toRemove)
                {
                    session.BillingDocumentId = null;
                }
            }

            if (addedSessionIds.Count > 0)
            {
                var distinctAddedIds = addedSessionIds.Distinct().ToList();
                var toAdd = await _context.Sessions
                    .Where(l => distinctAddedIds.Contains(l.Id) && (l.BillingDocumentId == null || l.BillingDocumentId == id))
                    .ToListAsync();

                if (toAdd.Count != distinctAddedIds.Count)
                    throw new ArgumentException("One or more selected sessions are invalid or already billed.");

                foreach (var session in toAdd)
                {
                    session.BillingDocumentId = id;
                }
            }

            if (markPaidIds.Count > 0)
            {
                var toMarkPaid = await _context.Sessions
                    .Where(l => markPaidIds.Contains(l.Id))
                    .ToListAsync();

                foreach (var session in toMarkPaid)
                {
                    session.IsPaid = true;
                }
            }

            if (markUnpaidIds.Count > 0)
            {
                var toMarkUnpaid = await _context.Sessions
                    .Where(l => markUnpaidIds.Contains(l.Id))
                    .ToListAsync();

                foreach (var session in toMarkUnpaid)
                {
                    session.IsPaid = false;
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return entity;
        }

        public async Task<IEnumerable<BillingDocument>> GetBillSuggestionsAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return [];

            var normalizedTerm = searchTerm.Trim();

            // DocumentNumber is computed in C#, so we filter in-memory to match the exact UI format.
            var documents = await _context.BillingDocuments
                .AsNoTracking()
                .OrderByDescending(b => b.CreatedUTC)
                .ToListAsync();

            return [.. documents
                .Where(b => b.DocumentNumber.Contains(normalizedTerm, StringComparison.OrdinalIgnoreCase))
                .Take(10)];
        }

        public async Task<BillingDocument> GetBill(Guid id) =>
           await _context.BillingDocuments .AsNoTracking() .FirstAsync(b => b.Id == id);
           
        public async Task<IEnumerable<BillingDocument>> AdvancedSearchBillsAsync(Guid? payerId, bool? isPaid, DateTime? startDate, DateTime? endDate)
        {
            var query = _context.BillingDocuments
                .Include(b => b.Payer)
                .Include(b => b.Lines)
                .AsNoTracking()
                .AsQueryable();

            if (payerId.HasValue)
            {
                query = query.Where(b => b.PayerId == payerId.Value);
            }

            if (startDate.HasValue)
            {
                query = query.Where(b => b.CreatedUTC >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                query = query.Where(b => b.CreatedUTC <= endDate.Value);
            }

            if (isPaid.HasValue)
            {
                if (isPaid.Value)
                {
                    query = query.Where(b => b.Lines.All(l => l.IsPaid));
                }
                else
                {
                    query = query.Where(b => b.Lines.Any(l => !l.IsPaid));
                }
            }

            return await query
                .OrderByDescending(b => b.CreatedUTC)
                .Take(5)
                .ToListAsync();
        }

        public async Task<IEnumerable<BillSummary>> GetBillsAsync(string billName, string payerName, DocumentType? type, bool? isPaid, DateOnly? startDate, DateOnly? endDate)
        {
            var query = _context.BillingDocuments
                .Include(b => b.Payer)
                .Include(b => b.Lines)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(payerName))
            {
                var formattedSearch = $"%{payerName.Trim()}%";
                query = query.Where(b => EF.Functions.Like(
                    b.Payer.FirstName + " " + b.Payer.LastName, formattedSearch));
            }

            if (type.HasValue)
            {
                query = query.Where(b => b.Type == type.Value);
            }

            if (isPaid.HasValue)
            {
                if (isPaid.Value)
                {
                    query = query.Where(b => b.Lines.Any() && b.Lines.All(l => l.IsPaid));
                }
                else
                {
                    query = query.Where(b => !b.Lines.Any() || b.Lines.Any(l => !l.IsPaid));
                }
            }

            if (startDate.HasValue)
            {
                var start = startDate.Value.ToDateTime(TimeOnly.MinValue);
                query = query.Where(b => b.CreatedUTC >= start);
            }

            if (endDate.HasValue)
            {
                var end = endDate.Value.ToDateTime(TimeOnly.MaxValue);
                query = query.Where(b => b.CreatedUTC <= end);
            }

            var documents = await query
                .OrderByDescending(b => b.CreatedUTC)
                .ToListAsync();

            var summaries = documents.Select(Helper.ConverToBillSumary);

            if (!string.IsNullOrWhiteSpace(billName))
            {
                var normalized = billName.Trim();
                summaries = summaries.Where(b => b.Name.Contains(normalized, StringComparison.OrdinalIgnoreCase));
            }

            return [.. summaries];
        }

        public async Task<BillSummary?> GetBillSummaryAsync(Guid id)
        {
            var doc = await _context.BillingDocuments
                .Include(b => b.Payer)
                .Include(b => b.Lines)
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id);

            return doc is null ? null : Helper.ConverToBillSumary(doc);
        }

        public async Task AssignSessionsToBillAsync(Guid billId, List<Guid> sessionIds)
        {
            if (sessionIds is null || sessionIds.Count == 0)
                return;

            bool billExists = await _context.BillingDocuments.AnyAsync(b => b.Id == billId);
            if (!billExists)
                throw new KeyNotFoundException($"Billing document with ID {billId} was not found.");

            var sessions = await _context.Sessions
                .Where(l => sessionIds.Contains(l.Id) && (l.BillingDocumentId == null || l.BillingDocumentId == billId))
                .ToListAsync();

            if (sessions.Count != sessionIds.Distinct().Count())
                throw new ArgumentException("One or more selected sessions are invalid or already billed.");

            foreach (var session in sessions)
                session.BillingDocumentId = billId;

            await _context.SaveChangesAsync();
        }
        
    }
}
