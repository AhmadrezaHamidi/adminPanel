-- جداول پنل Facility (طرح نگین میثاق). تولیدشده از مدل EF (FacilityPanelModel) — دستی ویرایش نکن.
-- به‌روزرسانی: UPDATE_SQL=1 dotnet test --filter SqlScriptTests

IF SCHEMA_ID(N'panel') IS NULL EXEC(N'CREATE SCHEMA [panel];');
GO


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
GO


CREATE TABLE [panel].[Reasons] (
    [Id] int NOT NULL IDENTITY,
    [Type] tinyint NOT NULL,
    [Title] nvarchar(100) NOT NULL,
    [IsActive] bit NOT NULL,
    [SortOrder] int NOT NULL,
    CONSTRAINT [PK_Reasons] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [panel].[Schemes] (
    [Id] int NOT NULL IDENTITY,
    [Code] nvarchar(30) NOT NULL,
    [Title] nvarchar(100) NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_Schemes] PRIMARY KEY ([Id])
);
GO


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
GO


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
GO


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
GO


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
GO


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
GO


CREATE TABLE [panel].[MonthlyBalances] (
    [CompanyId] bigint NOT NULL,
    [Month] varchar(7) NOT NULL,
    [Amount] bigint NOT NULL,
    [EditedBy] nvarchar(400) NOT NULL,
    [EditedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_MonthlyBalances] PRIMARY KEY ([CompanyId], [Month]),
    CONSTRAINT [FK_MonthlyBalances_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [panel].[Companies] ([Id]) ON DELETE CASCADE
);
GO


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
GO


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
GO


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
GO


CREATE TABLE [panel].[CompanyPlans] (
    [CompanyId] bigint NOT NULL,
    [PlanId] int NOT NULL,
    CONSTRAINT [PK_CompanyPlans] PRIMARY KEY ([CompanyId], [PlanId]),
    CONSTRAINT [FK_CompanyPlans_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [panel].[Companies] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_CompanyPlans_SchemePlans_PlanId] FOREIGN KEY ([PlanId]) REFERENCES [panel].[SchemePlans] ([Id]) ON DELETE NO ACTION
);
GO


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
GO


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
GO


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
GO


CREATE TABLE [panel].[LoanRequestDocuments] (
    [RequestId] bigint NOT NULL,
    [FileId] bigint NOT NULL,
    CONSTRAINT [PK_LoanRequestDocuments] PRIMARY KEY ([RequestId], [FileId]),
    CONSTRAINT [FK_LoanRequestDocuments_Files_FileId] FOREIGN KEY ([FileId]) REFERENCES [panel].[Files] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LoanRequestDocuments_LoanRequests_RequestId] FOREIGN KEY ([RequestId]) REFERENCES [panel].[LoanRequests] ([Id]) ON DELETE CASCADE
);
GO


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
GO


CREATE INDEX [IX_BalanceDocuments_CompanyId_Month] ON [panel].[BalanceDocuments] ([CompanyId], [Month]);
GO


CREATE INDEX [IX_BalanceDocuments_DocumentTypeId] ON [panel].[BalanceDocuments] ([DocumentTypeId]);
GO


CREATE INDEX [IX_BalanceDocuments_FileId] ON [panel].[BalanceDocuments] ([FileId]);
GO


CREATE INDEX [IX_ChangeLogs_At] ON [panel].[ChangeLogs] ([At]);
GO


CREATE INDEX [IX_ChangeLogs_BranchCode_Id] ON [panel].[ChangeLogs] ([BranchCode], [Id]);
GO


CREATE INDEX [IX_ChangeLogs_CompanyId_Id] ON [panel].[ChangeLogs] ([CompanyId], [Id]);
GO


CREATE INDEX [IX_Companies_AgreementFileId] ON [panel].[Companies] ([AgreementFileId]);
GO


CREATE INDEX [IX_Companies_BranchCode] ON [panel].[Companies] ([BranchCode]);
GO


CREATE INDEX [IX_Companies_NationalId] ON [panel].[Companies] ([NationalId]);
GO


CREATE INDEX [IX_Companies_SchemeId] ON [panel].[Companies] ([SchemeId]);
GO


CREATE INDEX [IX_CompanyCancellations_LetterFileId] ON [panel].[CompanyCancellations] ([LetterFileId]);
GO


CREATE INDEX [IX_CompanyCancellations_ReasonId] ON [panel].[CompanyCancellations] ([ReasonId]);
GO


CREATE INDEX [IX_CompanyPlans_PlanId] ON [panel].[CompanyPlans] ([PlanId]);
GO


CREATE INDEX [IX_LoanBatches_CompanyId] ON [panel].[LoanBatches] ([CompanyId]);
GO


CREATE INDEX [IX_LoanBatches_PlanId] ON [panel].[LoanBatches] ([PlanId]);
GO


CREATE INDEX [IX_LoanRequestDocuments_FileId] ON [panel].[LoanRequestDocuments] ([FileId]);
GO


CREATE INDEX [IX_LoanRequestHistory_RequestId] ON [panel].[LoanRequestHistory] ([RequestId]);
GO


CREATE INDEX [IX_LoanRequests_BatchId] ON [panel].[LoanRequests] ([BatchId]);
GO


CREATE INDEX [IX_LoanRequests_CompanyId_Status_PlanId] ON [panel].[LoanRequests] ([CompanyId], [Status], [PlanId]);
GO


CREATE INDEX [IX_LoanRequests_PersonnelId_Status] ON [panel].[LoanRequests] ([PersonnelId], [Status]);
GO


CREATE INDEX [IX_LoanRequests_PlanId] ON [panel].[LoanRequests] ([PlanId]);
GO


CREATE INDEX [IX_LoanRequests_Status_BranchCode] ON [panel].[LoanRequests] ([Status], [BranchCode]);
GO


CREATE INDEX [IX_Personnel_CompanyId_NationalCode] ON [panel].[Personnel] ([CompanyId], [NationalCode]);
GO


CREATE INDEX [IX_Personnel_CompanyId_Status_Priority] ON [panel].[Personnel] ([CompanyId], [Status], [Priority]);
GO


CREATE INDEX [IX_Personnel_DeleteFileId] ON [panel].[Personnel] ([DeleteFileId]);
GO


CREATE INDEX [IX_Personnel_ImportBatchId] ON [panel].[Personnel] ([ImportBatchId]);
GO


CREATE INDEX [IX_PersonnelHistory_PersonnelId] ON [panel].[PersonnelHistory] ([PersonnelId]);
GO


CREATE INDEX [IX_PersonnelImports_CompanyId] ON [panel].[PersonnelImports] ([CompanyId]);
GO


CREATE INDEX [IX_Reasons_Type_IsActive_SortOrder] ON [panel].[Reasons] ([Type], [IsActive], [SortOrder]);
GO


CREATE UNIQUE INDEX [IX_SchemePlans_SchemeId_ContractType_Rate_TermMonths] ON [panel].[SchemePlans] ([SchemeId], [ContractType], [Rate], [TermMonths]);
GO


CREATE UNIQUE INDEX [IX_Schemes_Code] ON [panel].[Schemes] ([Code]);
GO
