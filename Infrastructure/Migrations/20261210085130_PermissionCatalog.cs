using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PermissionCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Description", "Name", "NormalizedName" },
                values: new object[] { "22222222-2222-2222-2222-222222222222", "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb", "Nhân viên vận hành booth: xem dữ liệu, xử lý lỗi booth", "Staff", "STAFF" });

            migrationBuilder.InsertData(
                table: "Permission",
                columns: new[] { "Id", "Action", "Description", "Module", "Name", "Resource" },
                values: new object[,]
                {
                    { 4, "read", "Xem booth, lỗi booth", "Booth", "booth.read", "booth" },
                    { 5, "write", "Tạo/sửa booth", "Booth", "booth.write", "booth" },
                    { 6, "delete", "Xoá booth", "Booth", "booth.delete", "booth" },
                    { 7, "secret", "Cấp lại secret kết nối của booth", "Booth", "booth.secret", "booth" },
                    { 8, "maintain", "Xử lý lỗi, đặt sức chứa giấy/ribbon", "Booth", "booth.maintain", "booth" },
                    { 9, "read", "Xem chi nhánh", "Branch", "branch.read", "branch" },
                    { 10, "write", "Tạo/sửa chi nhánh", "Branch", "branch.write", "branch" },
                    { 11, "delete", "Xoá chi nhánh", "Branch", "branch.delete", "branch" },
                    { 12, "read", "Xem hoá đơn", "Invoice", "invoice.read", "invoice" },
                    { 13, "read", "Xem giao dịch thanh toán", "Payment", "payment.read", "payment" },
                    { 14, "read", "Xem voucher", "Voucher", "voucher.read", "voucher" },
                    { 15, "write", "Tạo/sửa voucher", "Voucher", "voucher.write", "voucher" },
                    { 16, "delete", "Xoá voucher", "Voucher", "voucher.delete", "voucher" },
                    { 17, "read", "Xem frame", "Frame", "frame.read", "frame" },
                    { 18, "write", "Tạo/sửa frame", "Frame", "frame.write", "frame" },
                    { 19, "delete", "Xoá frame", "Frame", "frame.delete", "frame" },
                    { 20, "read", "Xem chủ đề", "Topic", "topic.read", "topic" },
                    { 21, "write", "Tạo/sửa chủ đề", "Topic", "topic.write", "topic" },
                    { 22, "delete", "Xoá chủ đề", "Topic", "topic.delete", "topic" },
                    { 23, "read", "Xem cấu hình booth", "Setting", "setting.read", "setting" },
                    { 24, "write", "Tạo cấu hình, đẩy cấu hình xuống booth", "Setting", "setting.write", "setting" },
                    { 25, "read", "Xem doanh thu, thống kê", "Dashboard", "dashboard.read", "dashboard" },
                    { 26, "read", "Xem ảnh khách", "Photo", "photo.read", "photo" }
                });

            migrationBuilder.InsertData(
                table: "RolePermission",
                columns: new[] { "PermissionId", "RoleId", "AssignedAt" },
                values: new object[,]
                {
                    { 4, "11111111-1111-1111-1111-111111111111", null },
                    { 5, "11111111-1111-1111-1111-111111111111", null },
                    { 6, "11111111-1111-1111-1111-111111111111", null },
                    { 7, "11111111-1111-1111-1111-111111111111", null },
                    { 8, "11111111-1111-1111-1111-111111111111", null },
                    { 9, "11111111-1111-1111-1111-111111111111", null },
                    { 10, "11111111-1111-1111-1111-111111111111", null },
                    { 11, "11111111-1111-1111-1111-111111111111", null },
                    { 12, "11111111-1111-1111-1111-111111111111", null },
                    { 13, "11111111-1111-1111-1111-111111111111", null },
                    { 14, "11111111-1111-1111-1111-111111111111", null },
                    { 15, "11111111-1111-1111-1111-111111111111", null },
                    { 16, "11111111-1111-1111-1111-111111111111", null },
                    { 17, "11111111-1111-1111-1111-111111111111", null },
                    { 18, "11111111-1111-1111-1111-111111111111", null },
                    { 19, "11111111-1111-1111-1111-111111111111", null },
                    { 20, "11111111-1111-1111-1111-111111111111", null },
                    { 21, "11111111-1111-1111-1111-111111111111", null },
                    { 22, "11111111-1111-1111-1111-111111111111", null },
                    { 23, "11111111-1111-1111-1111-111111111111", null },
                    { 24, "11111111-1111-1111-1111-111111111111", null },
                    { 25, "11111111-1111-1111-1111-111111111111", null },
                    { 26, "11111111-1111-1111-1111-111111111111", null },
                    { 4, "22222222-2222-2222-2222-222222222222", null },
                    { 8, "22222222-2222-2222-2222-222222222222", null },
                    { 9, "22222222-2222-2222-2222-222222222222", null },
                    { 12, "22222222-2222-2222-2222-222222222222", null },
                    { 13, "22222222-2222-2222-2222-222222222222", null },
                    { 14, "22222222-2222-2222-2222-222222222222", null },
                    { 17, "22222222-2222-2222-2222-222222222222", null },
                    { 20, "22222222-2222-2222-2222-222222222222", null },
                    { 23, "22222222-2222-2222-2222-222222222222", null },
                    { 26, "22222222-2222-2222-2222-222222222222", null }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 4, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 5, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 6, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 7, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 8, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 9, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 10, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 11, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 12, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 13, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 14, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 15, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 16, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 17, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 18, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 19, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 20, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 21, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 22, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 23, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 24, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 25, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 26, "11111111-1111-1111-1111-111111111111" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 4, "22222222-2222-2222-2222-222222222222" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 8, "22222222-2222-2222-2222-222222222222" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 9, "22222222-2222-2222-2222-222222222222" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 12, "22222222-2222-2222-2222-222222222222" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 13, "22222222-2222-2222-2222-222222222222" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 14, "22222222-2222-2222-2222-222222222222" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 17, "22222222-2222-2222-2222-222222222222" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 20, "22222222-2222-2222-2222-222222222222" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 23, "22222222-2222-2222-2222-222222222222" });

            migrationBuilder.DeleteData(
                table: "RolePermission",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { 26, "22222222-2222-2222-2222-222222222222" });

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "22222222-2222-2222-2222-222222222222");

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 17);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 18);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 19);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 20);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 21);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 22);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 23);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 24);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 25);

            migrationBuilder.DeleteData(
                table: "Permission",
                keyColumn: "Id",
                keyValue: 26);
        }
    }
}
