using Application.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Shared;

namespace Infrastructure.Context.Repositories
{
    public class PaymentStatusRepository : IPaymentStatusRepository
    {
        private readonly AppDbContext _context;

        public PaymentStatusRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<bool> TryChangeStatusAsync(int paymentId, PaymentStatus from, PaymentStatus to)
        {
            // UPDATE Payments SET Status = @to WHERE PaymentId = @id AND Status = @from
            var affected = await _context.Payments
                .Where(p => p.PaymentId == paymentId && p.Status == from)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, to));
            return affected == 1;
        }
    }
}
