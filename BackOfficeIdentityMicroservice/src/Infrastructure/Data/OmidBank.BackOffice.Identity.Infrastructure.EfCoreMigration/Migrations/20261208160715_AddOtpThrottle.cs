using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OmidBank.BackOffice.Identity.Infrastructure.EfCoreMigration.Migrations
{
    /// <inheritdoc />
    public partial class AddOtpThrottle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OtpThrottle",
                schema: "admin",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BusinessId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PanelUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WrongCodes = table.Column<int>(type: "int", nullable: false),
                    WindowStartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LockedUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SmsDay = table.Column<DateTime>(type: "date", nullable: false),
                    SmsSent = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OtpThrottle", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OtpThrottle_BusinessId",
                schema: "admin",
                table: "OtpThrottle",
                column: "BusinessId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OtpThrottle_PanelUserId",
                schema: "admin",
                table: "OtpThrottle",
                column: "PanelUserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OtpThrottle",
                schema: "admin");
        }
    }
}
