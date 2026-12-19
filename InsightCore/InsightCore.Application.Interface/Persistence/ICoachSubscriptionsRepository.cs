using InsightCore.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace InsightCore.Application.Interface.Persistence
{
    public interface ICoachSubscriptionsRepository
    {
        Task<CoachSubscription?> GetByIdAsync(int id);
        Task<CoachSubscription?> GetCurrentForCoachAsync(int coachId);
        Task<CoachSubscription?> GetLatestForCoachAsync(int coachId);
        Task<IEnumerable<CoachSubscription>> GetHistoryForCoachAsync(int coachId);
        Task<CoachSubscription> InsertAsync(CoachSubscription subscription);
        Task<bool> UpdateAsync(CoachSubscription subscription);
    }
}
