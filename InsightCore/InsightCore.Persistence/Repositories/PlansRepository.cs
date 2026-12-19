using InsightCore.Application.Interface.Persistence;
using InsightCore.Domain.Entities;
using InsightCore.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace InsightCore.Persistence.Repositories
{
    public class PlansRepository : IPlansRepository
    {
        private readonly ApplicationDbContext _context;

        public PlansRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Plan>> GetActivePlansAsync()
        {
            return await _context.Plans
                .AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.MonthlyPriceUsd)
                .ThenBy(p => p.Id)
                .ToListAsync();
        }

        public async Task<Plan?> GetByIdAsync(int id)
        {
            return await _context.Plans
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<Plan?> GetByCodeAsync(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;
            var normalized = code.Trim().ToLowerInvariant();
            return await _context.Plans
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Code.ToLower() == normalized);
        }
    }
}
