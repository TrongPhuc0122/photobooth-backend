namespace Shared;

public static class PaymentConstants
{
    public const int ExpireMinutes = 15;

    public static DateTime NowVn() => DateTime.UtcNow.AddHours(7);
}