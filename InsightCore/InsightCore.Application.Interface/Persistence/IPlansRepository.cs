using InsightCore.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace InsightCore.Application.Interface.Persistence
{
    public interface IPlansRepository
    {
        Task<IEnumerable<Plan>> GetActivePlansAsync();
        Task<Plan?> GetByIdAsync(int id);
        Task<Plan?> GetByCodeAsync(string code);
    }
}
