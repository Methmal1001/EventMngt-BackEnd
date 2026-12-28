using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventMngt.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PaymentProofs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Plan",
                table: "Invoices",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PaymentSubmissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    VendorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Plan = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    BillingCycle = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Method = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    PaidOn = table.Column<DateOnly>(type: "date", nullable: false),
                    BankReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PayerName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PayerNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ProofStoragePath = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    ProofFileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProofContentType = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    ProofSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    ProofSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewDueUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReviewerName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActiveStatus = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeactivatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeactivatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeactivationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentSubmissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaymentSubmissions_Invoices_InvoiceId",
                        column: x => x.InvoiceId,
                        principalTable: "Invoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentSubmissions_Vendors_VendorId",
                        column: x => x.VendorId,
                        principalTable: "Vendors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSubmissions_InvoiceId",
                table: "PaymentSubmissions",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSubmissions_IsActiveStatus",
                table: "PaymentSubmissions",
                column: "IsActiveStatus");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSubmissions_Reference",
                table: "PaymentSubmissions",
                column: "Reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSubmissions_Status_ReviewDueUtc",
                table: "PaymentSubmissions",
                columns: new[] { "Status", "ReviewDueUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSubmissions_VendorId_Status",
                table: "PaymentSubmissions",
                columns: new[] { "VendorId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaymentSubmissions");

            migrationBuilder.DropColumn(
                name: "Plan",
                table: "Invoices");
        }
    }
}
