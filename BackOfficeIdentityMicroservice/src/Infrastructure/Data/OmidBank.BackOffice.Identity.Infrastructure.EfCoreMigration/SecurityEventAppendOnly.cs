namespace OmidBank.BackOffice.Identity.Infrastructure.EfCoreMigration;

/// <summary>
/// Pentest LOG-03: SQL Server refuses UPDATE and DELETE on the security log, also for a DBA or a script.
/// The application side has the same rule (repository insert-only, <c>AppDbContext</c> guard).
/// </summary>
public static class SecurityEventAppendOnly
{
    public const string CreateTrigger = """
        CREATE TRIGGER [admin].[TR_SecurityEvent_AppendOnly]
        ON [admin].[SecurityEvent]
        INSTEAD OF UPDATE, DELETE
        AS
        BEGIN
            SET NOCOUNT ON;
            THROW 51000, N'SecurityEvent is append-only: UPDATE and DELETE are not allowed.', 1;
        END
        """;

    public const string DropTrigger = "DROP TRIGGER IF EXISTS [admin].[TR_SecurityEvent_AppendOnly];";
}
