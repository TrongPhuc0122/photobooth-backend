using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Payment5 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PaymentId",
                table: "Booths",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Booths_PaymentId",
                table: "Booths",
                column: "PaymentId");

            migrationBuilder.AddForeignKey(
                name: "FK_Booths_Payments_PaymentId",
                table: "Booths",
                column: "PaymentId",
                principalTable: "Payments",
                principalColumn: "PaymentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Booths_Payments_PaymentId",
                table: "Booths");

            migrationBuilder.DropIndex(
                name: "IX_Booths_PaymentId",
                table: "Booths");

            migrationBuilder.DropColumn(
                name: "PaymentId",
                table: "Booths");
        }
    }
}
