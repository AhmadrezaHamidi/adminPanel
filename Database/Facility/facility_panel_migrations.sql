-- جداول و دادهٔ اولیهٔ پنل Facility (طرح نگین میثاق) — اسکریپت idempotent همهٔ Migrationها؛ اجرای دوباره بی‌اثر است.
-- تولید: UPDATE_SQL=1 dotnet test --filter SqlScriptTests  (دستی ویرایش نکن)

IF OBJECT_ID(N'[panel].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'panel') IS NULL EXEC(N'CREATE SCHEMA [panel];');
    CREATE TABLE [panel].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    IF SCHEMA_ID(N'panel') IS NULL EXEC(N'CREATE SCHEMA [panel];');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[Files] (
        [Id] bigint NOT NULL IDENTITY,
        [FileName] nvarchar(260) NOT NULL,
        [ContentType] nvarchar(150) NOT NULL,
        [Size] bigint NOT NULL,
        [StorageKey] nvarchar(300) NOT NULL,
        [UploadedAt] datetime2 NOT NULL,
        [UploadedBy] nvarchar(150) NOT NULL,
        CONSTRAINT [PK_Files] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[Reasons] (
        [Id] int NOT NULL IDENTITY,
        [Type] tinyint NOT NULL,
        [Title] nvarchar(100) NOT NULL,
        [IsActive] bit NOT NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_Reasons] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[Schemes] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(30) NOT NULL,
        [Title] nvarchar(100) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Schemes] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[Companies] (
        [Id] bigint NOT NULL IDENTITY,
        [SchemeId] int NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [NationalId] varchar(11) NOT NULL,
        [AgreementNumber] nvarchar(50) NOT NULL,
        [AccountNumber] varchar(24) NOT NULL,
        [ContractDate] date NOT NULL,
        [AccountOpeningDate] date NOT NULL,
        [SalaryFromSepah] bit NOT NULL,
        [BranchCode] varchar(50) NOT NULL,
        [Status] tinyint NOT NULL,
        [Registrar] nvarchar(400) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [AgreementFileId] bigint NULL,
        [DeletedAt] datetime2 NULL,
        [DeleteDescription] nvarchar(500) NULL,
        [BalancesVersion] int NOT NULL,
        [Version] int NOT NULL,
        CONSTRAINT [PK_Companies] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Companies_Files_AgreementFileId] FOREIGN KEY ([AgreementFileId]) REFERENCES [panel].[Files] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Companies_Schemes_SchemeId] FOREIGN KEY ([SchemeId]) REFERENCES [panel].[Schemes] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[SchemeSettings] (
        [SchemeId] int NOT NULL,
        [ContractTypes] varchar(50) NOT NULL,
        [QardHasanRate] decimal(5,2) NOT NULL,
        [MurabahaRates] varchar(200) NOT NULL,
        [RepaymentTermsMonths] varchar(200) NOT NULL,
        [SalaryFromSepahMultiplierYes] decimal(5,2) NOT NULL,
        [SalaryFromSepahMultiplierNo] decimal(5,2) NOT NULL,
        [ContractDurationMonths] int NOT NULL,
        [GraceMonthsAfterExpiry] int NOT NULL,
        [MaxPlansPerCompany] int NOT NULL,
        [PersonnelIntroductionDelayMonths] int NOT NULL,
        [WaitingPeriodDays] int NOT NULL,
        [DigitalApprovalEnabled] bit NOT NULL,
        [Version] int NOT NULL,
        CONSTRAINT [PK_SchemeSettings] PRIMARY KEY ([SchemeId]),
        CONSTRAINT [FK_SchemeSettings_Schemes_SchemeId] FOREIGN KEY ([SchemeId]) REFERENCES [panel].[Schemes] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[BalanceDocuments] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] bigint NOT NULL,
        [Month] varchar(7) NULL,
        [DocumentTypeId] int NOT NULL,
        [Description] nvarchar(500) NULL,
        [FileId] bigint NOT NULL,
        CONSTRAINT [PK_BalanceDocuments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BalanceDocuments_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [panel].[Companies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BalanceDocuments_Files_FileId] FOREIGN KEY ([FileId]) REFERENCES [panel].[Files] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BalanceDocuments_Reasons_DocumentTypeId] FOREIGN KEY ([DocumentTypeId]) REFERENCES [panel].[Reasons] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[ChangeLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [At] datetime2 NOT NULL,
        [UserId] int NOT NULL,
        [User] nvarchar(400) NOT NULL,
        [Category] tinyint NOT NULL,
        [Action] nvarchar(100) NOT NULL,
        [Details] nvarchar(2000) NOT NULL,
        [Before] nvarchar(max) NULL,
        [After] nvarchar(max) NULL,
        [CompanyId] bigint NULL,
        [BranchCode] varchar(50) NULL,
        [RestoreKind] varchar(50) NULL,
        [RestorePayload] nvarchar(max) NULL,
        [RestoredAt] datetime2 NULL,
        CONSTRAINT [PK_ChangeLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ChangeLogs_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [panel].[Companies] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[CompanyCancellations] (
        [CompanyId] bigint NOT NULL,
        [CancelDate] date NOT NULL,
        [ReasonId] int NOT NULL,
        [ReasonTitle] nvarchar(100) NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [LetterFileId] bigint NOT NULL,
        [CancelledBy] nvarchar(400) NOT NULL,
        [CancelledAt] datetime2 NOT NULL,
        CONSTRAINT [PK_CompanyCancellations] PRIMARY KEY ([CompanyId]),
        CONSTRAINT [FK_CompanyCancellations_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [panel].[Companies] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CompanyCancellations_Files_LetterFileId] FOREIGN KEY ([LetterFileId]) REFERENCES [panel].[Files] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CompanyCancellations_Reasons_ReasonId] FOREIGN KEY ([ReasonId]) REFERENCES [panel].[Reasons] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[MonthlyBalances] (
        [CompanyId] bigint NOT NULL,
        [Month] varchar(7) NOT NULL,
        [Amount] bigint NOT NULL,
        [EditedBy] nvarchar(400) NOT NULL,
        [EditedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_MonthlyBalances] PRIMARY KEY ([CompanyId], [Month]),
        CONSTRAINT [FK_MonthlyBalances_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [panel].[Companies] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[PersonnelImports] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] bigint NOT NULL,
        [FileName] nvarchar(260) NOT NULL,
        [TotalRows] int NOT NULL,
        [Accepted] int NOT NULL,
        [Rejected] int NOT NULL,
        [ErrorsJson] nvarchar(max) NOT NULL,
        [Registrar] nvarchar(400) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PersonnelImports] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PersonnelImports_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [panel].[Companies] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[SchemePlans] (
        [Id] int NOT NULL IDENTITY,
        [SchemeId] int NOT NULL,
        [ContractType] tinyint NOT NULL,
        [Rate] decimal(5,2) NOT NULL,
        [TermMonths] int NOT NULL,
        [UsablePercent] decimal(5,2) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_SchemePlans] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SchemePlans_SchemeSettings_SchemeId] FOREIGN KEY ([SchemeId]) REFERENCES [panel].[SchemeSettings] ([SchemeId]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[Personnel] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] bigint NOT NULL,
        [Priority] int NOT NULL,
        [FullName] nvarchar(60) NOT NULL,
        [NationalCode] varchar(10) NOT NULL,
        [Mobile] varchar(11) NOT NULL,
        [PersonnelCode] varchar(20) NOT NULL,
        [HireDate] date NOT NULL,
        [Status] tinyint NOT NULL,
        [RejectReason] nvarchar(200) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [DecidedAt] datetime2 NULL,
        [Registrar] nvarchar(400) NOT NULL,
        [ImportBatchId] bigint NULL,
        [DeleteDescription] nvarchar(500) NULL,
        [DeleteFileId] bigint NULL,
        [Version] int NOT NULL,
        CONSTRAINT [PK_Personnel] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Personnel_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [panel].[Companies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Personnel_Files_DeleteFileId] FOREIGN KEY ([DeleteFileId]) REFERENCES [panel].[Files] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Personnel_PersonnelImports_ImportBatchId] FOREIGN KEY ([ImportBatchId]) REFERENCES [panel].[PersonnelImports] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[CompanyPlans] (
        [CompanyId] bigint NOT NULL,
        [PlanId] int NOT NULL,
        CONSTRAINT [PK_CompanyPlans] PRIMARY KEY ([CompanyId], [PlanId]),
        CONSTRAINT [FK_CompanyPlans_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [panel].[Companies] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CompanyPlans_SchemePlans_PlanId] FOREIGN KEY ([PlanId]) REFERENCES [panel].[SchemePlans] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[LoanBatches] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] bigint NOT NULL,
        [PlanId] int NOT NULL,
        [Mode] tinyint NOT NULL,
        [BaseDate] date NOT NULL,
        [Description] nvarchar(1000) NULL,
        [Registrar] nvarchar(400) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [BranchCode] varchar(50) NOT NULL,
        CONSTRAINT [PK_LoanBatches] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LoanBatches_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [panel].[Companies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LoanBatches_SchemePlans_PlanId] FOREIGN KEY ([PlanId]) REFERENCES [panel].[SchemePlans] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[PersonnelHistory] (
        [Id] bigint NOT NULL IDENTITY,
        [PersonnelId] bigint NOT NULL,
        [From] tinyint NULL,
        [To] tinyint NOT NULL,
        [Reason] nvarchar(200) NULL,
        [Description] nvarchar(1000) NULL,
        [By] nvarchar(400) NOT NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_PersonnelHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PersonnelHistory_Personnel_PersonnelId] FOREIGN KEY ([PersonnelId]) REFERENCES [panel].[Personnel] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[LoanRequests] (
        [Id] bigint NOT NULL IDENTITY,
        [BatchId] bigint NOT NULL,
        [CompanyId] bigint NOT NULL,
        [BranchCode] varchar(50) NOT NULL,
        [PersonnelId] bigint NOT NULL,
        [PlanId] int NOT NULL,
        [Amount] bigint NOT NULL,
        [PaymentOrder] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [DecidedAt] datetime2 NULL,
        [Status] tinyint NOT NULL,
        [PostStage] tinyint NULL,
        [Description] nvarchar(1200) NULL,
        [Registrar] nvarchar(400) NOT NULL,
        [Version] int NOT NULL,
        CONSTRAINT [PK_LoanRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LoanRequests_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [panel].[Companies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LoanRequests_LoanBatches_BatchId] FOREIGN KEY ([BatchId]) REFERENCES [panel].[LoanBatches] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_LoanRequests_Personnel_PersonnelId] FOREIGN KEY ([PersonnelId]) REFERENCES [panel].[Personnel] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LoanRequests_SchemePlans_PlanId] FOREIGN KEY ([PlanId]) REFERENCES [panel].[SchemePlans] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[LoanRequestDocuments] (
        [RequestId] bigint NOT NULL,
        [FileId] bigint NOT NULL,
        CONSTRAINT [PK_LoanRequestDocuments] PRIMARY KEY ([RequestId], [FileId]),
        CONSTRAINT [FK_LoanRequestDocuments_Files_FileId] FOREIGN KEY ([FileId]) REFERENCES [panel].[Files] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LoanRequestDocuments_LoanRequests_RequestId] FOREIGN KEY ([RequestId]) REFERENCES [panel].[LoanRequests] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE TABLE [panel].[LoanRequestHistory] (
        [Id] bigint NOT NULL IDENTITY,
        [RequestId] bigint NOT NULL,
        [From] tinyint NULL,
        [To] tinyint NOT NULL,
        [Stage] tinyint NULL,
        [Reason] nvarchar(200) NULL,
        [Description] nvarchar(1000) NULL,
        [By] nvarchar(400) NOT NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_LoanRequestHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LoanRequestHistory_LoanRequests_RequestId] FOREIGN KEY ([RequestId]) REFERENCES [panel].[LoanRequests] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_BalanceDocuments_CompanyId_Month] ON [panel].[BalanceDocuments] ([CompanyId], [Month]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_BalanceDocuments_DocumentTypeId] ON [panel].[BalanceDocuments] ([DocumentTypeId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_BalanceDocuments_FileId] ON [panel].[BalanceDocuments] ([FileId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_ChangeLogs_At] ON [panel].[ChangeLogs] ([At]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_ChangeLogs_BranchCode_Id] ON [panel].[ChangeLogs] ([BranchCode], [Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_ChangeLogs_CompanyId_Id] ON [panel].[ChangeLogs] ([CompanyId], [Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_Companies_AgreementFileId] ON [panel].[Companies] ([AgreementFileId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_Companies_BranchCode] ON [panel].[Companies] ([BranchCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_Companies_NationalId] ON [panel].[Companies] ([NationalId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_Companies_SchemeId] ON [panel].[Companies] ([SchemeId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_CompanyCancellations_LetterFileId] ON [panel].[CompanyCancellations] ([LetterFileId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_CompanyCancellations_ReasonId] ON [panel].[CompanyCancellations] ([ReasonId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_CompanyPlans_PlanId] ON [panel].[CompanyPlans] ([PlanId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_LoanBatches_CompanyId] ON [panel].[LoanBatches] ([CompanyId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_LoanBatches_PlanId] ON [panel].[LoanBatches] ([PlanId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_LoanRequestDocuments_FileId] ON [panel].[LoanRequestDocuments] ([FileId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_LoanRequestHistory_RequestId] ON [panel].[LoanRequestHistory] ([RequestId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_LoanRequests_BatchId] ON [panel].[LoanRequests] ([BatchId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_LoanRequests_CompanyId_Status_PlanId] ON [panel].[LoanRequests] ([CompanyId], [Status], [PlanId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_LoanRequests_PersonnelId_Status] ON [panel].[LoanRequests] ([PersonnelId], [Status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_LoanRequests_PlanId] ON [panel].[LoanRequests] ([PlanId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_LoanRequests_Status_BranchCode] ON [panel].[LoanRequests] ([Status], [BranchCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_Personnel_CompanyId_NationalCode] ON [panel].[Personnel] ([CompanyId], [NationalCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_Personnel_CompanyId_Status_Priority] ON [panel].[Personnel] ([CompanyId], [Status], [Priority]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_Personnel_DeleteFileId] ON [panel].[Personnel] ([DeleteFileId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_Personnel_ImportBatchId] ON [panel].[Personnel] ([ImportBatchId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_PersonnelHistory_PersonnelId] ON [panel].[PersonnelHistory] ([PersonnelId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_PersonnelImports_CompanyId] ON [panel].[PersonnelImports] ([CompanyId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE INDEX [IX_Reasons_Type_IsActive_SortOrder] ON [panel].[Reasons] ([Type], [IsActive], [SortOrder]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SchemePlans_SchemeId_ContractType_Rate_TermMonths] ON [panel].[SchemePlans] ([SchemeId], [ContractType], [Rate], [TermMonths]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Schemes_Code] ON [panel].[Schemes] ([Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044702_InitialFacilityPanel'
)
BEGIN
    INSERT INTO [panel].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261013044702_InitialFacilityPanel', N'8.0.10');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044718_SeedNeginMisaghScheme'
)
BEGIN

    IF NOT EXISTS (SELECT 1 FROM [panel].[Schemes] WHERE [Code] = N'NEGIN')
    BEGIN
        DECLARE @scheme int;
        INSERT INTO [panel].[Schemes] ([Code], [Title], [IsActive]) VALUES (N'NEGIN', N'نگین میثاق', 1);
        SET @scheme = SCOPE_IDENTITY();

        INSERT INTO [panel].[SchemeSettings] ([SchemeId], [ContractTypes], [QardHasanRate], [MurabahaRates], [RepaymentTermsMonths],
            [SalaryFromSepahMultiplierYes], [SalaryFromSepahMultiplierNo], [ContractDurationMonths], [GraceMonthsAfterExpiry],
            [MaxPlansPerCompany], [PersonnelIntroductionDelayMonths], [WaitingPeriodDays], [DigitalApprovalEnabled], [Version])
        VALUES (@scheme, '[1,2]', 4, '[5,10,15,20,23]', '[12,24,36,48,60]', 1.10, 1.00, 12, 4, 5, 1, 0, 0, 1);

        INSERT INTO [panel].[SchemePlans] ([SchemeId], [ContractType], [Rate], [TermMonths], [UsablePercent], [IsActive]) VALUES
        (@scheme, 1, 4, 12, 8, 1),
        (@scheme, 1, 4, 24, 6, 1),
        (@scheme, 1, 4, 36, 5, 1),
        (@scheme, 1, 4, 48, 4, 1),
        (@scheme, 1, 4, 60, 3, 1),
        (@scheme, 2, 5, 12, 10, 1),
        (@scheme, 2, 5, 24, 8, 1),
        (@scheme, 2, 5, 36, 6, 1),
        (@scheme, 2, 5, 48, 4, 1),
        (@scheme, 2, 5, 60, 3, 1),
        (@scheme, 2, 10, 12, 15, 1),
        (@scheme, 2, 10, 24, 10, 1),
        (@scheme, 2, 10, 36, 8, 1),
        (@scheme, 2, 10, 48, 6, 1),
        (@scheme, 2, 10, 60, 5, 1),
        (@scheme, 2, 15, 12, 25, 1),
        (@scheme, 2, 15, 24, 15, 1),
        (@scheme, 2, 15, 36, 10, 1),
        (@scheme, 2, 15, 48, 8, 1),
        (@scheme, 2, 15, 60, 6, 1),
        (@scheme, 2, 20, 12, 35, 1),
        (@scheme, 2, 20, 24, 20, 1),
        (@scheme, 2, 20, 36, 15, 1),
        (@scheme, 2, 20, 48, 10, 1),
        (@scheme, 2, 20, 60, 8, 1),
        (@scheme, 2, 23, 12, 45, 1),
        (@scheme, 2, 23, 24, 25, 1),
        (@scheme, 2, 23, 36, 20, 1),
        (@scheme, 2, 23, 48, 15, 1),
        (@scheme, 2, 23, 60, 10, 1);
    END;

    IF NOT EXISTS (SELECT 1 FROM [panel].[Reasons])
        INSERT INTO [panel].[Reasons] ([Type], [Title], [IsActive], [SortOrder]) VALUES
        (1, N'عدم تمدید به درخواست شرکت', 1, 0),
        (1, N'لغو قرارداد توسط مدیریت شعب منطقه', 1, 1),
        (2, N'عدم کنترل سقف فردی', 1, 0),
        (2, N'پایین بودن رتبه اعتباری', 1, 1),
        (3, N'رتبه اعتباری غیرمجاز', 1, 0),
        (3, N'عدم کفایت سقف تسهیلات بر اساس اعتبارسنجی', 1, 1),
        (4, N'انصراف متقاضی', 1, 0),
        (4, N'ترک خدمت', 1, 1),
        (5, N'اطلاعات نادرست', 1, 0),
        (5, N'عدم احراز شرایط', 1, 1),
        (6, N'تصویر بنکو', 1, 0),
        (6, N'نامه', 1, 1),
        (6, N'گردش حساب', 1, 2);

END;
GO

IF NOT EXISTS (
    SELECT * FROM [panel].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261013044718_SeedNeginMisaghScheme'
)
BEGIN
    INSERT INTO [panel].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261013044718_SeedNeginMisaghScheme', N'8.0.10');
END;
GO

COMMIT;
GO
