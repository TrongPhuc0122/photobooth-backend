using Shared;

namespace Application.Interfaces.Repositories
{
    // Đổi trạng thái payment bằng 1 lệnh UPDATE có điều kiện (nguyên tử trong DB),
    // tránh huỷ đè lên payment vừa được webhook EPAY chuyển sang Paid.
    public interface IPaymentStatusRepository
    {
        // true nếu payment đang ở trạng thái `from` và đã đổi sang `to`; false nếu trạng thái đã khác
        Task<bool> TryChangeStatusAsync(int paymentId, PaymentStatus from, PaymentStatus to);
    }
}
