using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CNCPlasmaERP.Data.Migrations
{
    /// <inheritdoc />
    public partial class InvoiceEditDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal?>(
                name: "NewCarriageCharges",
                table: "InvoiceAdjustments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal?>(
                name: "NewPaidAmount",
                table: "InvoiceAdjustments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal?>(
                name: "NewServiceCharges",
                table: "InvoiceAdjustments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal?>(
                name: "PreviousCarriageCharges",
                table: "InvoiceAdjustments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal?>(
                name: "PreviousPaidAmount",
                table: "InvoiceAdjustments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal?>(
                name: "PreviousServiceCharges",
                table: "InvoiceAdjustments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NewCarriageCharges",
                table: "InvoiceAdjustments");

            migrationBuilder.DropColumn(
                name: "NewPaidAmount",
                table: "InvoiceAdjustments");

            migrationBuilder.DropColumn(
                name: "NewServiceCharges",
                table: "InvoiceAdjustments");

            migrationBuilder.DropColumn(
                name: "PreviousCarriageCharges",
                table: "InvoiceAdjustments");

            migrationBuilder.DropColumn(
                name: "PreviousPaidAmount",
                table: "InvoiceAdjustments");

            migrationBuilder.DropColumn(
                name: "PreviousServiceCharges",
                table: "InvoiceAdjustments");
        }
    }
}
