namespace Domain.Entities;

/// <summary>
/// Chi nhánh được áp dụng voucher (nhiều-nhiều). Voucher không có dòng nào ở đây = áp dụng mọi chi nhánh.
/// </summary>
public class VoucherBranch
{
    public int VoucherId { get; set; }
    public Voucher Voucher { get; set; } = null!;

    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
}
