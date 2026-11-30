using IdentityService.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdentityService.Infrastructure.Migrations;

/// <summary>
/// پنتست WSTG-CONF-12 / LOG-01..05: جدول PanelSecurityEvent.
/// LOG-03: trigger «TR_PanelSecurityEvent_NoUpdateDelete» هر UPDATE و DELETE روی این جدول را رد می‌کند
/// (حتی از SSMS یا «بازگردانی» ChangeLog). برای پاکسازی دوره‌ای باید DBA موقتاً trigger را DISABLE کند.
/// </summary>
[DbContext(typeof(ApplicationDBContext))]
[Migration("20261129120000_AddPanelSecurityEvent")]
public partial class AddPanelSecurityEvent : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PanelSecurityEvent",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                EventType = table.Column<byte>(type: "tinyint", nullable: false),
                Success = table.Column<bool>(type: "bit", nullable: false),
                PanelUserId = table.Column<int>(type: "int", nullable: true),
                UserName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                ActorUserId = table.Column<int>(type: "int", nullable: true),
                IpAddress = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                UserAgent = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                Path = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: true),
                Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PanelSecurityEvent", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PanelSecurityEvent_PanelUserId_CreatedAt",
            table: "PanelSecurityEvent",
            columns: new[] { "PanelUserId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_PanelSecurityEvent_EventType_CreatedAt",
            table: "PanelSecurityEvent",
            columns: new[] { "EventType", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_PanelSecurityEvent_CreatedAt",
            table: "PanelSecurityEvent",
            column: "CreatedAt");

        // LOG-03: لاگ امنیتی قابل ویرایش/حذف نباشد
        migrationBuilder.Sql(@"
CREATE TRIGGER [dbo].[TR_PanelSecurityEvent_NoUpdateDelete]
ON [dbo].[PanelSecurityEvent]
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 51000, N'PanelSecurityEvent is append-only (pentest LOG-03).', 1;
END");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS [dbo].[TR_PanelSecurityEvent_NoUpdateDelete];");
        migrationBuilder.DropTable(name: "PanelSecurityEvent");
    }
}
