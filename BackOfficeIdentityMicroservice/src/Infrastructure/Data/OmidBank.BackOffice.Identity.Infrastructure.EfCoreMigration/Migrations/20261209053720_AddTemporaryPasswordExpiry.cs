using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OmidBank.BackOffice.Identity.Infrastructure.EfCoreMigration.Migrations
{
    /// <inheritdoc />
    public partial class AddTemporaryPasswordExpiry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "IdentityChangedAt",
                schema: "admin",
                table: "PanelUser",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdentityChangedBy",
                schema: "admin",
                table: "PanelUser",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TemporaryPasswordExpiresAt",
                schema: "admin",
                table: "PanelUser",
                type: "datetime2",
                nullable: true);

            // Users who already wait for a temporary password get the default 48 hours from now, not an instant lock.
            migrationBuilder.Sql(
                "UPDATE [admin].[PanelUser] SET [TemporaryPasswordExpiresAt] = DATEADD(HOUR, 48, SYSDATETIME()) WHERE [MustChangePassword] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IdentityChangedAt",
                schema: "admin",
                table: "PanelUser");

            migrationBuilder.DropColumn(
                name: "IdentityChangedBy",
                schema: "admin",
                table: "PanelUser");

            migrationBuilder.DropColumn(
                name: "TemporaryPasswordExpiresAt",
                schema: "admin",
                table: "PanelUser");
        }
    }
}
