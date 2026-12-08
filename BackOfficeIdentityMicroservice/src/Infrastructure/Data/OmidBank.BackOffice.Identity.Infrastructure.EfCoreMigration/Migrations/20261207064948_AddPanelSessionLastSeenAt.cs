using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OmidBank.BackOffice.Identity.Infrastructure.EfCoreMigration.Migrations
{
    /// <inheritdoc />
    public partial class AddPanelSessionLastSeenAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastSeenAt",
                schema: "admin",
                table: "PanelSession",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            // نشست‌های قبلی: آخرین فعالیت نامعلوم است، پس زمان ورود حساب می‌شود (وگرنه همه فوراً idle می‌شوند).
            migrationBuilder.Sql("UPDATE [admin].[PanelSession] SET [LastSeenAt] = [StartedAt];");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastSeenAt",
                schema: "admin",
                table: "PanelSession");
        }
    }
}
