using InsightCore.Application.Interface.Persistence;
using InsightCore.Domain.Entities;
using InsightCore.Domain.Enums;
using InsightCore.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace InsightCore.Persistence.Repositories
{
    public class CoachSubscriptionsRepository : ICoachSubscriptionsRepository
    {
        private readonly ApplicationDbContext _context;

        public CoachSubscriptionsRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<CoachSubscription?> GetByIdAsync(int id)
        {
            return await _context.CoachSubscriptions
                .Include(s => s.Plan)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task<CoachSubscription?> GetCurrentForCoachAsync(int coachId)
        {
            return await _context.CoachSubscriptions
                .Include(s => s.Plan)
                .AsNoTracking()
                .Where(s => s.CoachId == coachId &&
                           (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.GracePeriod))
                .OrderByDescending(s => s.EndsAt)
                .FirstOrDefaultAsync();
        }

        public async Task<CoachSubscription?> GetLatestForCoachAsync(int coachId)
        {
            return await _context.CoachSubscriptions
                .Include(s => s.Plan)
                .AsNoTracking()
                .Where(s => s.CoachId == coachId)
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<CoachSubscription>> GetHistoryForCoachAsync(int coachId)
        {
            return await _context.CoachSubscriptions
                .Include(s => s.Plan)
                .AsNoTracking()
                .Where(s => s.CoachId == coachId)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();
        }

        public async Task<CoachSubscription> InsertAsync(CoachSubscription subscription)
        {
            await _context.CoachSubscriptions.AddAsync(subscription);
            await _context.SaveChangesAsync();
            return subscription;
        }

        public async Task<bool> UpdateAsync(CoachSubscription subscription)
        {
            _context.CoachSubscriptions.Update(subscription);
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
