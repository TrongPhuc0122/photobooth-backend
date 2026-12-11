using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class VoucherBranches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VoucherBranches",
                columns: table => new
                {
                    VoucherId = table.Column<int>(type: "int", nullable: false),
                    BranchId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VoucherBranches", x => new { x.VoucherId, x.BranchId });
                    table.ForeignKey(
                        name: "FK_VoucherBranches_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "BranchId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VoucherBranches_Vouchers_VoucherId",
                        column: x => x.VoucherId,
                        principalTable: "Vouchers",
                        principalColumn: "VoucherId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VoucherBranches_BranchId",
                table: "VoucherBranches",
                column: "BranchId");

            // Chuyển dữ liệu cũ (1 BranchCode / voucher) sang bảng mới trước khi xoá cột.
            // BranchCode không unique: trùng mã thì lấy chi nhánh có BranchId nhỏ nhất.
            migrationBuilder.Sql(@"
INSERT INTO VoucherBranches (VoucherId, BranchId)
SELECT v.VoucherId, MIN(b.BranchId)
FROM Vouchers v
JOIN Branches b ON b.BranchCode = v.BranchCode
WHERE v.BranchCode IS NOT NULL AND LTRIM(RTRIM(v.BranchCode)) <> ''
GROUP BY v.VoucherId;");

            migrationBuilder.DropColumn(
                name: "BranchCode",
                table: "Vouchers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BranchCode",
                table: "Vouchers",
                type: "nvarchar(max)",
                nullable: true);

            // Giữ lại 1 chi nhánh (mã nhỏ nhất) cho mỗi voucher khi quay về cấu trúc cũ
            migrationBuilder.Sql(@"
UPDATE v SET v.BranchCode = x.BranchCode
FROM Vouchers v
JOIN (
    SELECT vb.VoucherId, MIN(b.BranchCode) AS BranchCode
    FROM VoucherBranches vb JOIN Branches b ON b.BranchId = vb.BranchId
    GROUP BY vb.VoucherId
) x ON x.VoucherId = v.VoucherId;");

            migrationBuilder.DropTable(
                name: "VoucherBranches");
        }
    }
}
