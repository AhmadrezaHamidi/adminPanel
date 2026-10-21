using FacilityManagement.Contracts.Services.Storage;
using FacilityManagement.Infrastructure.Seed;
using Microsoft.Extensions.DependencyInjection;

namespace FacilityManagement.Infrastructure.Contexts;

/// <summary>
/// آماده‌سازی دیتابیس هنگام شروع (مثل ApplicationDBContextInitialiser در Identity).
/// اسکریپت همین Migrationها برای DBA: Database/facility_panel_migrations.sql
/// </summary>
public sealed class FacilityDBContextInitialiser
{
    private readonly FacilityDBContext _db;
    private readonly IServiceProvider _services;

    public FacilityDBContextInitialiser(FacilityDBContext db, IServiceProvider services)
    {
        _db = db;
        _services = services;
    }

    public async Task InitialiseAsync(CancellationToken ct = default)
    {
        if (_db.Database.IsSqlite())
        {
            await _db.Database.EnsureCreatedAsync(ct);
            await FacilityPanelSeed.EnsureSeedAsync(_db, ct);
            return;
        }
        await _db.Database.MigrateAsync(ct);
    }

    /// <summary>
    /// فقط توسعه: اگر شرکتی ثبت نشده، دادهٔ نمونهٔ فرانت را می‌سازد و فایل‌های تفاهم‌نامه را در ذخیره‌ساز (Minio) می‌گذارد؛
    /// بعد بقیهٔ وضعیت‌ها (تأییدشده، ردشده، لغوشده، پرسنل بتا) را اضافه می‌کند.
    /// </summary>
    public async Task SeedSampleDataAsync(CancellationToken ct = default)
    {
        if (await _db.Companies.AnyAsync(ct)) return;
        var time = _services.GetService<TimeProvider>() ?? TimeProvider.System;
        var today = FacilityClock.Today(time);
        var now = time.GetUtcNow().UtcDateTime;
        var ids = await FacilityPanelSampleData.SeedAsync(_db, today, now, _services.GetRequiredService<IFacilityFileStorage>(), ct);
        await FacilityPanelSampleData.SeedShowcaseAsync(_db, ids, today, now, ct);
    }
}
