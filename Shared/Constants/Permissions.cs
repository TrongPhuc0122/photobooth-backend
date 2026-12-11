namespace Shared.Constants;

// Danh mục quyền. Tên quyền cũng là tên policy: [Authorize(Policy = Permissions.BoothRead)].
// Id khớp dữ liệu seed trong Infrastructure/Context/SeedData.cs: thêm quyền mới thì thêm cả 2 nơi + migration.
public static class Permissions
{
    // Claim BoothId trong token HMAC của booth (API/Security/BoothAuthenticationHandler)
    public const string BoothIdClaim = "booth_id";

    public const string UserRead = "user.read";
    public const string UserWrite = "user.write";
    public const string UserDelete = "user.delete";

    public const string BoothRead = "booth.read";
    public const string BoothWrite = "booth.write";
    public const string BoothDelete = "booth.delete";
    public const string BoothSecret = "booth.secret";     // cấp lại secret HMAC: chỉ Admin
    public const string BoothMaintain = "booth.maintain"; // đánh dấu lỗi đã sửa, đặt sức chứa giấy/ribbon

    public const string BranchRead = "branch.read";
    public const string BranchWrite = "branch.write";
    public const string BranchDelete = "branch.delete";

    public const string InvoiceRead = "invoice.read";
    public const string PaymentRead = "payment.read";

    public const string VoucherRead = "voucher.read";
    public const string VoucherWrite = "voucher.write";
    public const string VoucherDelete = "voucher.delete";

    public const string FrameRead = "frame.read";
    public const string FrameWrite = "frame.write";
    public const string FrameDelete = "frame.delete";

    public const string TopicRead = "topic.read";
    public const string TopicWrite = "topic.write";
    public const string TopicDelete = "topic.delete";

    public const string SettingRead = "setting.read";
    public const string SettingWrite = "setting.write";   // tạo cấu hình + đẩy cấu hình xuống booth

    public const string DashboardRead = "dashboard.read"; // doanh thu, thống kê
    public const string PhotoRead = "photo.read";

    // (Id, Name, Module, Description). Id 1-3 đã seed từ trước.
    public static readonly (int Id, string Name, string Module, string Description)[] All =
    {
        (1, UserRead, "User", "Get user"),
        (2, UserWrite, "User", "Create/ update user"),
        (3, UserDelete, "User", "Delete user"),
        (4, BoothRead, "Booth", "Xem booth, lỗi booth"),
        (5, BoothWrite, "Booth", "Tạo/sửa booth"),
        (6, BoothDelete, "Booth", "Xoá booth"),
        (7, BoothSecret, "Booth", "Cấp lại secret kết nối của booth"),
        (8, BoothMaintain, "Booth", "Xử lý lỗi, đặt sức chứa giấy/ribbon"),
        (9, BranchRead, "Branch", "Xem chi nhánh"),
        (10, BranchWrite, "Branch", "Tạo/sửa chi nhánh"),
        (11, BranchDelete, "Branch", "Xoá chi nhánh"),
        (12, InvoiceRead, "Invoice", "Xem hoá đơn"),
        (13, PaymentRead, "Payment", "Xem giao dịch thanh toán"),
        (14, VoucherRead, "Voucher", "Xem voucher"),
        (15, VoucherWrite, "Voucher", "Tạo/sửa voucher"),
        (16, VoucherDelete, "Voucher", "Xoá voucher"),
        (17, FrameRead, "Frame", "Xem frame"),
        (18, FrameWrite, "Frame", "Tạo/sửa frame"),
        (19, FrameDelete, "Frame", "Xoá frame"),
        (20, TopicRead, "Topic", "Xem chủ đề"),
        (21, TopicWrite, "Topic", "Tạo/sửa chủ đề"),
        (22, TopicDelete, "Topic", "Xoá chủ đề"),
        (23, SettingRead, "Setting", "Xem cấu hình booth"),
        (24, SettingWrite, "Setting", "Tạo cấu hình, đẩy cấu hình xuống booth"),
        (25, DashboardRead, "Dashboard", "Xem doanh thu, thống kê"),
        (26, PhotoRead, "Photo", "Xem ảnh khách"),
    };

    // Booth (token HMAC) được gọi các endpoint đọc dùng chung có các quyền này, không cần tài khoản
    public static readonly HashSet<string> BoothAllowed = new()
    {
        FrameRead, TopicRead, SettingRead, VoucherRead
    };

    // Vai trò "Staff" (dưới Admin): vận hành booth, chỉ xem dữ liệu, không sửa cấu hình/giá/tài khoản, không xem doanh thu
    public static readonly string[] StaffDefaults =
    {
        BoothRead, BoothMaintain, BranchRead, InvoiceRead, PaymentRead,
        VoucherRead, FrameRead, TopicRead, SettingRead, PhotoRead
    };
}
