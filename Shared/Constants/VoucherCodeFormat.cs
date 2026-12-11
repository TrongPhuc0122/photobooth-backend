using System.Text.RegularExpressions;

namespace Shared.Constants;

// Mã voucher chỉ gồm chữ số (giữ kiểu string để không mất số 0 ở đầu).
public static partial class VoucherCodeFormat
{
    public const int MaxLength = 20;

    // Ràng buộc route: [[ ]] là cách viết [ ] trong route template
    public const string RouteConstraint = "maxlength(20):regex(^[[0-9]]+$)";

    [GeneratedRegex("^[0-9]+$")]
    private static partial Regex Digits();

    public static bool IsValid(string? code) =>
        !string.IsNullOrEmpty(code) && code.Length <= MaxLength && Digits().IsMatch(code);
}
