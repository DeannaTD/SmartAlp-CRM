using NewGenBridge.Data;
using NewGenBridge.Models;
using Microsoft.EntityFrameworkCore;

namespace NewGenBridge.Repositories
{
    public class PriceRepository : BaseRepository<Price>
    {
        public PriceRepository(ApplicationDbContext context) : base(context)
        {
        }

        public Task<List<Price>> GetForBranchesAsync(int[] branchIds) =>
            _dbSet.Where(p => branchIds.Contains(p.BranchId)).ToListAsync();
    }
}
