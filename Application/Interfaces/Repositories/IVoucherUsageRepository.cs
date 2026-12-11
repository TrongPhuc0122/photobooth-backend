namespace Application.Interfaces.Repositories
{
    // Tang / giam luot dung voucher bang 1 lenh UPDATE co dieu kien (nguyen tu trong DB),
    // tranh nhieu booth cung doc UsageCount roi cung ++ lam vuot UsageLimit.
    public interface IVoucherUsageRepository
    {
        // true neu da giu duoc 1 luot (voucher con hieu luc va chua het luot); false neu het luot / het han
        Task<bool> TryConsumeAsync(int voucherId, DateTime nowUtc);

        // Tra lai luot da giu khi tao hoa don that bai
        Task ReleaseAsync(int voucherId);
    }
}
