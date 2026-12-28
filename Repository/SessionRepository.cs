using Microsoft.EntityFrameworkCore;
using Models;

namespace Repository
{
    public sealed class SessionRepository(ApoloContext context) : ISessionRepository
    {
        private readonly ApoloContext _context = context;

        public async Task<IEnumerable<SessionSummary>> GetSessionsAsync(string clientName,
            string payerName,
            bool? isPaid, // Null = All, True = Paid, False = Unpaid
            DateOnly? startDate,
            DateOnly? endDate)
        {
            // 1. Start the query with AsNoTracking for optimal read-only performance
            var query = _context.Sessions.AsNoTracking();

            // 2. Filter by Client Name (case-insensitive text check)
            if (!string.IsNullOrWhiteSpace(clientName))
            {
                var formattedSearch = $"%{clientName.Trim()}%";
                query = query.Where(l => EF.Functions.Like(
                    l.Client.FirstName + " " + l.Client.LastName, formattedSearch));
            }

            // 3. Filter by Payer Name 
            if (!string.IsNullOrWhiteSpace(payerName))
            {
                var formattedSearch = $"%{payerName.Trim()}%";
                query = query.Where(l => EF.Functions.Like(
                    l.Client.Payer.FirstName + " " + l.Client.Payer.LastName, formattedSearch));
            }

            // 4. Handle Payment Status (Replaces your old showOnlyUnpaid bool)
            if (isPaid.HasValue)
            {
                query = query.Where(l => l.IsPaid == isPaid.Value);
            }

            // 5. Handle Start and End Date Ranges
            if (startDate.HasValue)
            {
                query = query.Where(l => l.Date >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                query = query.Where(l => l.Date <= endDate.Value);
            }

            return await query
                .OrderByDescending(l => l.Date)
                .Select(l => new SessionSummary(
                    l.Id,
                    l.Date,
                    l.Name,
                    l.FinalPrice,
                    l.IsPaid,
                    l.ClientId,
                    l.Client.FullName,
                    l.BillingDocumentId,
                    l.BillingDocument == null ? string.Empty : l.BillingDocument.DocumentNumber,
                    l.DurationMinutes != null, // is price per hour
                    l.DurationMinutes ?? 0,
                    l.BasePrice,
                    l.IsOnline,
                    l.TravelAllowance,
                    l.IsWeekendOrHoliday,
                    l.WeekendFee,
                    l.PriceRounding,
                    l.Notes,
                    l.IsLateCancellation))
                .ToListAsync();
        }

        public async Task AddSessionsAsync(IEnumerable<Session> sessions)
        {
            _context.Sessions.AddRange(sessions);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateSession(Session l)
        {
            var entity = await _context.Sessions.FirstOrDefaultAsync(i => i.Id == l.Id) ?? 
                throw new InvalidDataException("Session not found.");

            entity.Date = l.Date;
            entity.Name = l.Name;
            var canEdit = entity.Set(l.DurationMinutes, l.BasePrice, l.IsOnline, l.TravelAllowance,
                l.IsWeekendOrHoliday, l.WeekendFee, l.PriceRounding, l.IsLateCancellation);
            if (!canEdit)
            {
                var reason = entity.IsPaid ? "is marked as paid." : "is assigned to a ticket/invoice.";
                throw new InvalidDataException($"Session {entity.Name} can't be edited because {reason}");
            }
            entity.Notes = l.Notes;

            await _context.SaveChangesAsync();
        }

        public async Task UpdateSessionsPayment(IEnumerable<Guid> sessionsIds, bool isPaid)
        {
            if (!sessionsIds.Any()) return;

            await _context.Sessions
                .Where(l => sessionsIds.Contains(l.Id))
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.IsPaid, isPaid));
        }

        public async Task DeleteAsync(Guid id)
        {
            var entity = await _context.Sessions.FindAsync(id)
                         ?? throw new ArgumentNullException("Session not found.");

            _context.Sessions.Remove(entity);
            await _context.SaveChangesAsync();
        }

        public async Task UnassignBillToSessions(IEnumerable<Guid> sessionsIds)
        {
            if (!sessionsIds.Any()) return;

            var lesssons = await _context.Sessions
                .Where(l => sessionsIds.Contains(l.Id))
                .ToListAsync();
            
            foreach(var session in lesssons)
                session.BillingDocumentId = null;

            await _context.SaveChangesAsync();
        }
    }
}
