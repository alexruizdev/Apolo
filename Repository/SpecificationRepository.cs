using Microsoft.EntityFrameworkCore;
using Models;

namespace Repository
{
    public sealed class SpecificationRepository(ApoloContext context) : ISpecificationRepository
    {
        private readonly ApoloContext _context = context;

        public async Task AddSpecificationAsync(Specification specification)
        {
            _context.Specifications.Add(specification);
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<SpecificationSummary>> GetSpecificationsAsync()
        {
            return await _context.Specifications
                .AsNoTracking()
                .OrderByDescending(sp => sp.UsageCount)
                .Select(sp => new SpecificationSummary(
                    sp.Id,
                    sp.Name,
                    sp.StudentId,
                    sp.Student.FullName,
                    sp.ServiceId,
                    sp.Service.Name,
                    sp.DurationMinutes ?? 0,
                    sp.Price,
                    sp.IsOnline,
                    sp.IsWeekendOrHoliday,
                    sp.UsageCount,
                    sp.Service.Price
                ))
                .ToListAsync();
        }

        public async Task IncrementUsageAsync(Guid id)
        {
            var entity = await _context.Specifications.FirstOrDefaultAsync(s => s.Id == id) ?? 
                throw new ArgumentNullException("Specification not found.");
            entity.UsageCount++;
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<SpecificationOption>> GetSpecificationsForStudentAsync(IEnumerable<Guid> studentsIds)
        {
            var ids = studentsIds.Distinct().ToList();
            if (ids.Count == 0) return [];

            return await _context.Specifications
                .AsNoTracking()
                .Where(sp => ids.Contains(sp.StudentId))
                .Select(sp => new SpecificationOption(
                    sp.Id,
                    $"{sp.Name} - {sp.Student.FullName}".Trim(),
                    sp.ServiceId,
                    sp.Price,
                    sp.DurationMinutes ?? 0,
                    sp.IsOnline,
                    sp.IsWeekendOrHoliday))
                .ToListAsync();

        }

        public async Task DeleteAsync(Guid id)
        {
            var entity = await _context.Specifications.FirstOrDefaultAsync(s => s.Id == id) ?? 
                throw new ArgumentNullException("Specification not found.");
            _context.Specifications.Remove(entity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Specification s)
        {
            var entity = await _context.Specifications.FirstOrDefaultAsync(sp => sp.Id == s.Id) 
                ?? throw new ArgumentNullException("Specification not found.");
            entity.ServiceId = s.ServiceId;   
            entity.Name = s.Name;
            entity.DurationMinutes = s.DurationMinutes;
            entity.Price = s.Price;
            entity.IsOnline = s.IsOnline;
            entity.IsWeekendOrHoliday = s.IsWeekendOrHoliday;

            await _context.SaveChangesAsync();
        }
    }
}
