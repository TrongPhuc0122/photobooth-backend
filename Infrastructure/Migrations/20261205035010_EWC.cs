using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EWC : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BoothHardwares",
                columns: table => new
                {
                    BoothHardwareId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BoothId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CameraCode = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    NetworkCode = table.Column<string>(type: "nvarchar(13)", maxLength: 13, nullable: false),
                    ApiCode = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    PrinterCode = table.Column<string>(type: "nvarchar(13)", maxLength: 13, nullable: false),
                    VoucherCode = table.Column<string>(type: "nvarchar(13)", maxLength: 13, nullable: false),
                    PhotoCode = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: false),
                    VideoCode = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: false),
                    UploadCode = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    InvoiceCode = table.Column<string>(type: "nvarchar(13)", maxLength: 13, nullable: false),
                    SystemCode = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BoothHardwares", x => x.BoothHardwareId);
                    table.ForeignKey(
                        name: "FK_BoothHardwares_Booths_BoothId",
                        column: x => x.BoothId,
                        principalTable: "Booths",
                        principalColumn: "BoothId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BoothHardwares_BoothId",
                table: "BoothHardwares",
                column: "BoothId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BoothHardwares");
        }
    }
}
