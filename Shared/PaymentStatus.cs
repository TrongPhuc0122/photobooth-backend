namespace Shared;

public enum PaymentStatus
{
    Created=1,
    Pending,
    Paid,
    Failed,
    Expired,
    // Booth huỷ giao dịch, đã huỷ mapping VA bên EPAY (pcode 9002)
    Cancelled
}
