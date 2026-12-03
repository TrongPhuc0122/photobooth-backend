using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BoothPaymentIdField1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Payments_Booths_BoothId",
                table: "Payments");

            migrationBuilder.AlterColumn<Guid>(
                name: "BoothId",
                table: "Payments",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<int>(
                name: "BoothPaymentId",
                table: "Payments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_Booths_BoothId",
                table: "Payments",
                column: "BoothId",
                principalTable: "Booths",
                principalColumn: "BoothId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Payments_Booths_BoothId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "BoothPaymentId",
                table: "Payments");

            migrationBuilder.AlterColumn<Guid>(
                name: "BoothId",
                table: "Payments",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_Booths_BoothId",
                table: "Payments",
                column: "BoothId",
                principalTable: "Booths",
                principalColumn: "BoothId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
