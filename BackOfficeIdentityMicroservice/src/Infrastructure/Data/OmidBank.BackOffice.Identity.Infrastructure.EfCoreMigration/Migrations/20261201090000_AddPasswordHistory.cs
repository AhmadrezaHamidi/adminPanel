using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OmidBank.BackOffice.Identity.Infrastructure.EfCoreMigration.Migrations
{
    /// <inheritdoc />
    public partial class AddPasswordHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PanelUserPasswordHistory",
                schema: "admin",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PanelUserId = table.Column<long>(type: "bigint", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    PasswordHash = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PanelUserPasswordHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PanelUserPasswordHistory_PanelUser_PanelUserId",
                        column: x => x.PanelUserId,
                        principalSchema: "admin",
                        principalTable: "PanelUser",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PanelUserPasswordHistory_PanelUserId_Position",
                schema: "admin",
                table: "PanelUserPasswordHistory",
                columns: new[] { "PanelUserId", "Position" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PanelUserPasswordHistory",
                schema: "admin");
        }
    }
}
