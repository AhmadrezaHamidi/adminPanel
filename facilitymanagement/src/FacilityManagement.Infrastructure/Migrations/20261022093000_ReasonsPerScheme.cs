using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacilityManagement.Infrastructure.Migrations
{
    /// <summary>
    /// فهرست‌های داینامیک (Reasons) به طرح تعلق می‌گیرند: ستون SchemeId، کلید خارجی به Schemes و دو ایندکس جدید.
    /// قبلاً همین تغییر فقط با Database/04_reasons_per_scheme.sql (دستی) اعمال می‌شد و Migration نداشت؛ پس دیتابیس تازه
    /// ستون را نداشت. همهٔ دستورها شرطی‌اند تا روی دیتابیسی که 04 را اجرا کرده هم بدون خطا اجرا شود
    /// (ایندکس یکتای UX_ ِ 04 به نام EF تغییرنام داده می‌شود).
    /// دلایل موجود به اولین طرح (ترجیحاً فعال) می‌روند؛ بعد از اجرا فهرست‌های هر طرح را در فرم طرح مرور کنید.
    /// </summary>
    public partial class ReasonsPerScheme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"IF COL_LENGTH(N'panel.Reasons', N'SchemeId') IS NULL
    ALTER TABLE [panel].[Reasons] ADD [SchemeId] int NOT NULL CONSTRAINT [DF_Reasons_SchemeId] DEFAULT (0);");

            migrationBuilder.Sql(@"EXEC(N'
DECLARE @scheme int = (SELECT TOP (1) [Id] FROM [panel].[Schemes] ORDER BY [IsActive] DESC, [Id]);
IF @scheme IS NOT NULL
    UPDATE [panel].[Reasons] SET [SchemeId] = @scheme WHERE [SchemeId] = 0;
IF EXISTS (SELECT 1 FROM [panel].[Reasons] WHERE [SchemeId] = 0)
    THROW 50001, N''Reasons بدون طرح ماند: هیچ ردیفی در panel.Schemes نیست.'', 1;');");

            migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM sys.default_constraints WHERE [name] = N'DF_Reasons_SchemeId' AND [parent_object_id] = OBJECT_ID(N'panel.Reasons'))
    ALTER TABLE [panel].[Reasons] DROP CONSTRAINT [DF_Reasons_SchemeId];");

            migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Reasons_Type_IsActive_SortOrder' AND [object_id] = OBJECT_ID(N'panel.Reasons'))
    DROP INDEX [IX_Reasons_Type_IsActive_SortOrder] ON [panel].[Reasons];");

            migrationBuilder.Sql(@"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Reasons_SchemeId_Type_IsActive_SortOrder' AND [object_id] = OBJECT_ID(N'panel.Reasons'))
    EXEC(N'CREATE INDEX [IX_Reasons_SchemeId_Type_IsActive_SortOrder] ON [panel].[Reasons] ([SchemeId], [Type], [IsActive], [SortOrder]);');");

            migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_Reasons_SchemeId_Type_Title' AND [object_id] = OBJECT_ID(N'panel.Reasons'))
    EXEC sp_rename N'panel.Reasons.UX_Reasons_SchemeId_Type_Title', N'IX_Reasons_SchemeId_Type_Title', N'INDEX';
ELSE IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Reasons_SchemeId_Type_Title' AND [object_id] = OBJECT_ID(N'panel.Reasons'))
    EXEC(N'CREATE UNIQUE INDEX [IX_Reasons_SchemeId_Type_Title] ON [panel].[Reasons] ([SchemeId], [Type], [Title]) WHERE [IsActive] = 1;');");

            migrationBuilder.Sql(@"IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE [name] = N'FK_Reasons_Schemes_SchemeId')
    EXEC(N'ALTER TABLE [panel].[Reasons] ADD CONSTRAINT [FK_Reasons_Schemes_SchemeId] FOREIGN KEY ([SchemeId]) REFERENCES [panel].[Schemes] ([Id]) ON DELETE NO ACTION;');");

            migrationBuilder.Sql(@"IF NOT EXISTS (SELECT 1 FROM sys.extended_properties
               WHERE [major_id] = OBJECT_ID(N'panel.Reasons') AND [name] = N'MS_Description'
                 AND [minor_id] = COLUMNPROPERTY(OBJECT_ID(N'panel.Reasons'), N'SchemeId', 'ColumnId'))
    EXEC sp_addextendedproperty 'MS_Description', N'طرحی که این مورد به آن تعلق دارد', 'SCHEMA', N'panel', 'TABLE', N'Reasons', 'COLUMN', N'SchemeId';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_Reasons_Schemes_SchemeId", schema: "panel", table: "Reasons");
            migrationBuilder.DropIndex(name: "IX_Reasons_SchemeId_Type_Title", schema: "panel", table: "Reasons");
            migrationBuilder.DropIndex(name: "IX_Reasons_SchemeId_Type_IsActive_SortOrder", schema: "panel", table: "Reasons");
            migrationBuilder.DropColumn(name: "SchemeId", schema: "panel", table: "Reasons");
            migrationBuilder.CreateIndex(
                name: "IX_Reasons_Type_IsActive_SortOrder",
                schema: "panel",
                table: "Reasons",
                columns: new[] { "Type", "IsActive", "SortOrder" });
        }
    }
}
