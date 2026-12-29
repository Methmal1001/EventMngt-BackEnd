using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventMngt.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PaymentProofPdfStorage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ProofOriginalContentType",
                table: "PaymentSubmissions",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProofUrl",
                table: "PaymentSubmissions",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            // Slips sent before this change were stored as uploaded: their original type is the stored type
            migrationBuilder.Sql("UPDATE PaymentSubmissions SET ProofOriginalContentType = ProofContentType WHERE ProofOriginalContentType = N''");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProofOriginalContentType",
                table: "PaymentSubmissions");

            migrationBuilder.DropColumn(
                name: "ProofUrl",
                table: "PaymentSubmissions");
        }
    }
}
