using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacilityService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLoanBatchIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LoanBatches_CompanyId",
                schema: "panel",
                table: "LoanBatches");

            migrationBuilder.AddColumn<string>(
                name: "IdempotencyHash",
                schema: "panel",
                table: "LoanBatches",
                type: "char(64)",
                unicode: false,
                fixedLength: true,
                maxLength: 64,
                nullable: true,
                comment: "SHA-256 محتوای درخواست ثبت؛ برای رد کلید تکراری با محتوای متفاوت");

            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                schema: "panel",
                table: "LoanBatches",
                type: "varchar(128)",
                unicode: false,
                maxLength: 128,
                nullable: true,
                comment: "کلید Idempotency به شکل «شناسهٔ کاربر:کلید» (هدر Idempotency-Key)؛ یکتا در هر شرکت، خالی = بدون کلید");

            migrationBuilder.CreateIndex(
                name: "IX_LoanBatches_CompanyId_IdempotencyKey",
                schema: "panel",
                table: "LoanBatches",
                columns: new[] { "CompanyId", "IdempotencyKey" },
                unique: true,
                filter: "[IdempotencyKey] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LoanBatches_CompanyId_IdempotencyKey",
                schema: "panel",
                table: "LoanBatches");

            migrationBuilder.DropColumn(
                name: "IdempotencyHash",
                schema: "panel",
                table: "LoanBatches");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                schema: "panel",
                table: "LoanBatches");

            migrationBuilder.CreateIndex(
                name: "IX_LoanBatches_CompanyId",
                schema: "panel",
                table: "LoanBatches",
                column: "CompanyId");
        }
    }
}
