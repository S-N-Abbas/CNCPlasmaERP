using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CNCPlasmaERP.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExpenseCorrections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExpenseCorrections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExpenseId = table.Column<int>(type: "int", nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PreviousExpenseDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NewExpenseDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PreviousCategory = table.Column<int>(type: "int", nullable: false),
                    NewCategory = table.Column<int>(type: "int", nullable: false),
                    PreviousAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NewAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PreviousPaidTo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewPaidTo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PreviousDescription = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewDescription = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PreviousMethod = table.Column<int>(type: "int", nullable: false),
                    NewMethod = table.Column<int>(type: "int", nullable: false),
                    PreviousReferenceNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewReferenceNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ChangedByUserId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpenseCorrections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExpenseCorrections_Expenses_ExpenseId",
                        column: x => x.ExpenseId,
                        principalTable: "Expenses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExpenseCorrections_Users_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseCorrections_ChangedByUserId",
                table: "ExpenseCorrections",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseCorrections_ExpenseId_ChangedAt",
                table: "ExpenseCorrections",
                columns: new[] { "ExpenseId", "ChangedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExpenseCorrections");
        }
    }
}
