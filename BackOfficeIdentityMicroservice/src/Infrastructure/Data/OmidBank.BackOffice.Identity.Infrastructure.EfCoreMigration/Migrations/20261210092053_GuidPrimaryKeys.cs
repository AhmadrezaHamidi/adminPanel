using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OmidBank.BackOffice.Identity.Infrastructure.EfCoreMigration.Migrations
{
    /// <inheritdoc />
    public partial class GuidPrimaryKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The scaffolded AlterColumn/DropColumn steps would have thrown the existing Guids away, so Up is written by hand:
// each root table's Guid BusinessId becomes its primary key Id (same values, API ids do not change) and the
// four child tables get their parent's Guid in place of the old bigint.

            migrationBuilder.DropForeignKey(name: "FK_PanelUserRole_PanelUser_PanelUserId", schema: "admin", table: "PanelUserRole");
            migrationBuilder.DropIndex(name: "IX_PanelUserRole_PanelUserId_RoleId", schema: "admin", table: "PanelUserRole");
            migrationBuilder.AddColumn<Guid>(name: "PanelUserIdNew", schema: "admin", table: "PanelUserRole", type: "uniqueidentifier", nullable: true);
            migrationBuilder.Sql("UPDATE c SET c.[PanelUserIdNew] = p.[BusinessId] FROM [admin].[PanelUserRole] c JOIN [admin].[PanelUser] p ON p.[Id] = c.[PanelUserId];");
            migrationBuilder.DropColumn(name: "PanelUserId", schema: "admin", table: "PanelUserRole");
            migrationBuilder.RenameColumn(name: "PanelUserIdNew", schema: "admin", table: "PanelUserRole", newName: "PanelUserId");
            migrationBuilder.AlterColumn<Guid>(name: "PanelUserId", schema: "admin", table: "PanelUserRole", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);

            migrationBuilder.DropForeignKey(name: "FK_PanelUserPasswordHistory_PanelUser_PanelUserId", schema: "admin", table: "PanelUserPasswordHistory");
            migrationBuilder.DropIndex(name: "IX_PanelUserPasswordHistory_PanelUserId_Position", schema: "admin", table: "PanelUserPasswordHistory");
            migrationBuilder.AddColumn<Guid>(name: "PanelUserIdNew", schema: "admin", table: "PanelUserPasswordHistory", type: "uniqueidentifier", nullable: true);
            migrationBuilder.Sql("UPDATE c SET c.[PanelUserIdNew] = p.[BusinessId] FROM [admin].[PanelUserPasswordHistory] c JOIN [admin].[PanelUser] p ON p.[Id] = c.[PanelUserId];");
            migrationBuilder.DropColumn(name: "PanelUserId", schema: "admin", table: "PanelUserPasswordHistory");
            migrationBuilder.RenameColumn(name: "PanelUserIdNew", schema: "admin", table: "PanelUserPasswordHistory", newName: "PanelUserId");
            migrationBuilder.AlterColumn<Guid>(name: "PanelUserId", schema: "admin", table: "PanelUserPasswordHistory", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);

            migrationBuilder.DropForeignKey(name: "FK_RolePermission_Role_RoleId", schema: "admin", table: "RolePermission");
            migrationBuilder.DropIndex(name: "IX_RolePermission_RoleId_PermissionId", schema: "admin", table: "RolePermission");
            migrationBuilder.AddColumn<Guid>(name: "RoleIdNew", schema: "admin", table: "RolePermission", type: "uniqueidentifier", nullable: true);
            migrationBuilder.Sql("UPDATE c SET c.[RoleIdNew] = p.[BusinessId] FROM [admin].[RolePermission] c JOIN [admin].[Role] p ON p.[Id] = c.[RoleId];");
            migrationBuilder.DropColumn(name: "RoleId", schema: "admin", table: "RolePermission");
            migrationBuilder.RenameColumn(name: "RoleIdNew", schema: "admin", table: "RolePermission", newName: "RoleId");
            migrationBuilder.AlterColumn<Guid>(name: "RoleId", schema: "admin", table: "RolePermission", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);

            migrationBuilder.DropForeignKey(name: "FK_AccessReviewItem_AccessReview_AccessReviewId", schema: "admin", table: "AccessReviewItem");
            migrationBuilder.DropIndex(name: "IX_AccessReviewItem_AccessReviewId_PanelUserId_RoleId", schema: "admin", table: "AccessReviewItem");
            migrationBuilder.AddColumn<Guid>(name: "AccessReviewIdNew", schema: "admin", table: "AccessReviewItem", type: "uniqueidentifier", nullable: true);
            migrationBuilder.Sql("UPDATE c SET c.[AccessReviewIdNew] = p.[BusinessId] FROM [admin].[AccessReviewItem] c JOIN [admin].[AccessReview] p ON p.[Id] = c.[AccessReviewId];");
            migrationBuilder.DropColumn(name: "AccessReviewId", schema: "admin", table: "AccessReviewItem");
            migrationBuilder.RenameColumn(name: "AccessReviewIdNew", schema: "admin", table: "AccessReviewItem", newName: "AccessReviewId");
            migrationBuilder.AlterColumn<Guid>(name: "AccessReviewId", schema: "admin", table: "AccessReviewItem", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);

            migrationBuilder.DropPrimaryKey(name: "PK_SecurityEvent", schema: "admin", table: "SecurityEvent");
            migrationBuilder.DropIndex(name: "IX_SecurityEvent_BusinessId", schema: "admin", table: "SecurityEvent");
            migrationBuilder.DropColumn(name: "Id", schema: "admin", table: "SecurityEvent");
            migrationBuilder.RenameColumn(name: "BusinessId", schema: "admin", table: "SecurityEvent", newName: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_SecurityEvent", schema: "admin", table: "SecurityEvent", column: "Id");

            migrationBuilder.DropPrimaryKey(name: "PK_Role", schema: "admin", table: "Role");
            migrationBuilder.DropIndex(name: "IX_Role_BusinessId", schema: "admin", table: "Role");
            migrationBuilder.DropColumn(name: "Id", schema: "admin", table: "Role");
            migrationBuilder.RenameColumn(name: "BusinessId", schema: "admin", table: "Role", newName: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_Role", schema: "admin", table: "Role", column: "Id");

            migrationBuilder.DropPrimaryKey(name: "PK_Permission", schema: "admin", table: "Permission");
            migrationBuilder.DropIndex(name: "IX_Permission_BusinessId", schema: "admin", table: "Permission");
            migrationBuilder.DropColumn(name: "Id", schema: "admin", table: "Permission");
            migrationBuilder.RenameColumn(name: "BusinessId", schema: "admin", table: "Permission", newName: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_Permission", schema: "admin", table: "Permission", column: "Id");

            migrationBuilder.DropPrimaryKey(name: "PK_PanelUser", schema: "admin", table: "PanelUser");
            migrationBuilder.DropIndex(name: "IX_PanelUser_BusinessId", schema: "admin", table: "PanelUser");
            migrationBuilder.DropColumn(name: "Id", schema: "admin", table: "PanelUser");
            migrationBuilder.RenameColumn(name: "BusinessId", schema: "admin", table: "PanelUser", newName: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_PanelUser", schema: "admin", table: "PanelUser", column: "Id");

            migrationBuilder.DropPrimaryKey(name: "PK_PanelSession", schema: "admin", table: "PanelSession");
            migrationBuilder.DropIndex(name: "IX_PanelSession_BusinessId", schema: "admin", table: "PanelSession");
            migrationBuilder.DropColumn(name: "Id", schema: "admin", table: "PanelSession");
            migrationBuilder.RenameColumn(name: "BusinessId", schema: "admin", table: "PanelSession", newName: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_PanelSession", schema: "admin", table: "PanelSession", column: "Id");

            migrationBuilder.DropPrimaryKey(name: "PK_OtpThrottle", schema: "admin", table: "OtpThrottle");
            migrationBuilder.DropIndex(name: "IX_OtpThrottle_BusinessId", schema: "admin", table: "OtpThrottle");
            migrationBuilder.DropColumn(name: "Id", schema: "admin", table: "OtpThrottle");
            migrationBuilder.RenameColumn(name: "BusinessId", schema: "admin", table: "OtpThrottle", newName: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_OtpThrottle", schema: "admin", table: "OtpThrottle", column: "Id");

            migrationBuilder.DropPrimaryKey(name: "PK_LoginThrottle", schema: "admin", table: "LoginThrottle");
            migrationBuilder.DropIndex(name: "IX_LoginThrottle_BusinessId", schema: "admin", table: "LoginThrottle");
            migrationBuilder.DropColumn(name: "Id", schema: "admin", table: "LoginThrottle");
            migrationBuilder.RenameColumn(name: "BusinessId", schema: "admin", table: "LoginThrottle", newName: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_LoginThrottle", schema: "admin", table: "LoginThrottle", column: "Id");

            migrationBuilder.DropPrimaryKey(name: "PK_LoginChallenge", schema: "admin", table: "LoginChallenge");
            migrationBuilder.DropIndex(name: "IX_LoginChallenge_BusinessId", schema: "admin", table: "LoginChallenge");
            migrationBuilder.DropColumn(name: "Id", schema: "admin", table: "LoginChallenge");
            migrationBuilder.RenameColumn(name: "BusinessId", schema: "admin", table: "LoginChallenge", newName: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_LoginChallenge", schema: "admin", table: "LoginChallenge", column: "Id");

            migrationBuilder.DropPrimaryKey(name: "PK_Branch", schema: "admin", table: "Branch");
            migrationBuilder.DropIndex(name: "IX_Branch_BusinessId", schema: "admin", table: "Branch");
            migrationBuilder.DropColumn(name: "Id", schema: "admin", table: "Branch");
            migrationBuilder.RenameColumn(name: "BusinessId", schema: "admin", table: "Branch", newName: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_Branch", schema: "admin", table: "Branch", column: "Id");

            migrationBuilder.DropPrimaryKey(name: "PK_Application", schema: "admin", table: "Application");
            migrationBuilder.DropIndex(name: "IX_Application_BusinessId", schema: "admin", table: "Application");
            migrationBuilder.DropColumn(name: "Id", schema: "admin", table: "Application");
            migrationBuilder.RenameColumn(name: "BusinessId", schema: "admin", table: "Application", newName: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_Application", schema: "admin", table: "Application", column: "Id");

            migrationBuilder.DropPrimaryKey(name: "PK_AccessReview", schema: "admin", table: "AccessReview");
            migrationBuilder.DropIndex(name: "IX_AccessReview_BusinessId", schema: "admin", table: "AccessReview");
            migrationBuilder.DropColumn(name: "Id", schema: "admin", table: "AccessReview");
            migrationBuilder.RenameColumn(name: "BusinessId", schema: "admin", table: "AccessReview", newName: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_AccessReview", schema: "admin", table: "AccessReview", column: "Id");

            migrationBuilder.CreateIndex(name: "IX_PanelUserRole_PanelUserId_RoleId", schema: "admin", table: "PanelUserRole", columns: new[] { "PanelUserId", "RoleId" }, unique: true);
            migrationBuilder.AddForeignKey(name: "FK_PanelUserRole_PanelUser_PanelUserId", schema: "admin", table: "PanelUserRole", column: "PanelUserId", principalSchema: "admin", principalTable: "PanelUser", principalColumn: "Id", onDelete: ReferentialAction.Cascade);

            migrationBuilder.CreateIndex(name: "IX_PanelUserPasswordHistory_PanelUserId_Position", schema: "admin", table: "PanelUserPasswordHistory", columns: new[] { "PanelUserId", "Position" }, unique: true);
            migrationBuilder.AddForeignKey(name: "FK_PanelUserPasswordHistory_PanelUser_PanelUserId", schema: "admin", table: "PanelUserPasswordHistory", column: "PanelUserId", principalSchema: "admin", principalTable: "PanelUser", principalColumn: "Id", onDelete: ReferentialAction.Cascade);

            migrationBuilder.CreateIndex(name: "IX_RolePermission_RoleId_PermissionId", schema: "admin", table: "RolePermission", columns: new[] { "RoleId", "PermissionId" }, unique: true);
            migrationBuilder.AddForeignKey(name: "FK_RolePermission_Role_RoleId", schema: "admin", table: "RolePermission", column: "RoleId", principalSchema: "admin", principalTable: "Role", principalColumn: "Id", onDelete: ReferentialAction.Cascade);

            migrationBuilder.CreateIndex(name: "IX_AccessReviewItem_AccessReviewId_PanelUserId_RoleId", schema: "admin", table: "AccessReviewItem", columns: new[] { "AccessReviewId", "PanelUserId", "RoleId" }, unique: true);
            migrationBuilder.AddForeignKey(name: "FK_AccessReviewItem_AccessReview_AccessReviewId", schema: "admin", table: "AccessReviewItem", column: "AccessReviewId", principalSchema: "admin", principalTable: "AccessReview", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            throw new NotSupportedException("GuidPrimaryKeys cannot be reversed: the bigint identity keys are gone; restore a backup instead.");
    }
}
