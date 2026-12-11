namespace Application.DTOs.Identites;

public class CreateVoucherDto
{
    /// <summary>Mã các chi nhánh áp dụng. Rỗng/null = mọi chi nhánh.</summary>
    public List<string>? BranchCodes { get; set; }
    /// <summary>Tương thích client cũ (1 chi nhánh); bị bỏ qua nếu có BranchCodes.</summary>
    public string? BranchCode { get; set; }
    public required string VoucherCode { get; set; }
    public required float DiscountPercent { get; set; }
    public required string Purpose { get; set; }
    public required DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int? UsageLimit { get; set; }
    public int UsageCount { get; set; }
    public required string Creator { get; set; }
}