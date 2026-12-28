using Microsoft.EntityFrameworkCore;
using Models;

namespace Repository
{
    public sealed class ClientRepository : IClientRepository
    {
        private readonly ApoloContext _context;

        public ClientRepository(ApoloContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ClientSummary>> GetSudentsAsync()
        {
            return await _context.Clients
                .AsNoTracking()
                .OrderBy(s => s.FirstName)
                .ThenBy(s => s.LastName)
                .Select(s => new ClientSummary(
                    s.Id,
                    s.FirstName,
                    s.LastName,
                    s.PayerId,
                    s.Payer != null ? s.Payer.FullName : "No Payer Assigned")) // Null safety
                .ToListAsync();
        }

        public async Task AddAsync(Client client)
        {
            // A client must have a valid Payer
            var payerExists = await _context.Payers.AnyAsync(p => p.Id == client.PayerId);
            if (!payerExists)
            {
                throw new InvalidOperationException($"Cannot save client: Payer with ID {client.PayerId} does not exist.");
            }

            try
            {
                _context.Clients.Add(client);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                // SQLite Error 19 is "Constraint Violation"
                throw new InvalidDataException($"This client already exists: {client.FullName}.", ex);
            }
        }

        public async Task DeleteAsync(Guid id)
        {
            var entity = await _context.Clients.FirstOrDefaultAsync(s => s.Id == id);

            if (entity is null)
            {
                throw new ArgumentNullException("Client not found.");
            }

            _context.Clients.Remove(entity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Guid clientId, Guid payerId, string firstName, string lastName)
        {
            var entity = await _context.Clients.FirstOrDefaultAsync(s => s.Id == clientId);

            if (entity is null)
            {
                throw new ArgumentNullException("Client not found.");
            }

            entity.FirstName = firstName;
            entity.LastName = lastName;
            entity.PayerId = payerId;

            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<ClientOption>> GetClientOptionsAsync()
        {
            return await _context.Clients
                 .AsNoTracking()
                 .OrderBy(s => s.FirstName)
                 .ThenBy(s => s.LastName)
                 .Select(p => new ClientOption(
                     p.Id,
                     p.FullName))
                 .ToListAsync();
        }
    }
}
