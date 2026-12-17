namespace Shared;

public static class PaymentConstants
{
    public const int ExpireMinutes = 15;

    // Số tiền tối đa cho một lần thanh toán (sau khi làm tròn lên)
    public const decimal MaxAmount = 500_000_000m;

    public static DateTime NowVn() => DateTime.UtcNow.AddHours(7);
}