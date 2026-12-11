using Shared;

namespace Application.DTOs.Identites;

public class VoucherDto
{
    public VoucherBasicInfor Infor { get; set; } = new();
    /// <summary>Chi nhánh áp dụng; rỗng = mọi chi nhánh.</summary>
    public List<VoucherBranchDto> Branches { get; set; } = new();
    public List<string> BranchCodes => Branches.Select(b => b.BranchCode).ToList();
    public string Purpose {get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int? UsageLimit { get; set; }
    public int UsageCount { get; set; }
    public string Creator { get; set; } = string.Empty;
    public UsedStatus BeUsed { get; set; }
}
public class VoucherBranchDto
{
    public string BranchCode { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
}
public class VoucherBasicInfor
{
    public int VoucherId { get; set; }
    public string VoucherCode {get; set; } = string.Empty;
    public float DiscountPercent { get; set; }
}