using Application.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Context.Repositories
{
    public class VoucherUsageRepository : IVoucherUsageRepository
    {
        private readonly AppDbContext _context;

        public VoucherUsageRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<bool> TryConsumeAsync(int voucherId, DateTime nowUtc)
        {
            // UPDATE Vouchers SET UsageCount = UsageCount + 1
            // WHERE VoucherId = @id AND StartDate <= @now AND (EndDate IS NULL OR EndDate >= @now)
            //   AND (UsageLimit IS NULL OR UsageCount < UsageLimit)
            var affected = await _context.Vouchers
                .Where(v => v.VoucherId == voucherId
                            && v.StartDate <= nowUtc
                            && (v.EndDate == null || v.EndDate >= nowUtc)
                            && (v.UsageLimit == null || v.UsageCount < v.UsageLimit))
                .ExecuteUpdateAsync(s => s.SetProperty(v => v.UsageCount, v => v.UsageCount + 1));
            return affected == 1;
        }

        public Task ReleaseAsync(int voucherId)
            => _context.Vouchers
                .Where(v => v.VoucherId == voucherId && v.UsageCount > 0)
                .ExecuteUpdateAsync(s => s.SetProperty(v => v.UsageCount, v => v.UsageCount - 1));
    }
}
