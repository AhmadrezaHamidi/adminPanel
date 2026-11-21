using IdentityService.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdentityService.Infrastructure.Migrations;

/// <summary>پنتست WSTG-AUTH-03: ستون PanelUser.MustChangePassword (پیش‌فرض 0).</summary>
[DbContext(typeof(ApplicationDBContext))]
[Migration("20261121140000_AddPanelUserMustChangePassword")]
public partial class AddPanelUserMustChangePassword : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "MustChangePassword",
            table: "PanelUser",
            type: "bit",
            nullable: false,
            defaultValue: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "MustChangePassword",
            table: "PanelUser");
    }
}
