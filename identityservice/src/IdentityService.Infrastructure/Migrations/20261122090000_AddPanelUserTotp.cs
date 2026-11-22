using IdentityService.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdentityService.Infrastructure.Migrations;

/// <summary>پنتست WSTG-AUTH-06: ستون‌های PanelUser.TotpSecret (رمزشده) و PanelUser.TotpEnabled (پیش‌فرض 0).</summary>
[DbContext(typeof(ApplicationDBContext))]
[Migration("20261122090000_AddPanelUserTotp")]
public partial class AddPanelUserTotp : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "TotpSecret",
            table: "PanelUser",
            type: "varchar(200)",
            unicode: false,
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "TotpEnabled",
            table: "PanelUser",
            type: "bit",
            nullable: false,
            defaultValue: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "TotpEnabled",
            table: "PanelUser");

        migrationBuilder.DropColumn(
            name: "TotpSecret",
            table: "PanelUser");
    }
}
