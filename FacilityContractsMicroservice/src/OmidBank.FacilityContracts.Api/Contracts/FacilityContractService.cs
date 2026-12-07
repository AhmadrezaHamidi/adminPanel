using System.IO.Compression;
using Microsoft.Extensions.Options;

namespace OmidBank.FacilityContracts.Api.Contracts;

/// <summary>فیلترهای صفحه، همان‌طور که از Query String می‌آیند.</summary>
public sealed record ContractFilter(
    string? FacilityType,
    string? BranchCode,
    string? NationalCode,
    string? Mobile,
    string? FacilityNumber,
    int? Page,
    int? PageSize);

public sealed record ArchiveRefusal(string Message);

/// <summary>یک zip آماده برای stream: فهرست قراردادها و نام فایل خروجی.</summary>
public sealed record ContractArchive(IReadOnlyList<FacilityContract> Contracts, string FileName);

public sealed class FacilityContractService(
    IFacilityContractSource source,
    IOptions<ContractDownloadOptions> options,
    ILogger<FacilityContractService> logger)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public async Task<ContractPage> SearchAsync(ContractScope scope, ContractFilter filter, CancellationToken ct)
    {
        var page = Math.Max(filter.Page ?? 1, 1);
        var size = Math.Clamp(filter.PageSize ?? DefaultPageSize, 1, MaxPageSize);
        if (!scope.TryBranchFilter(filter.BranchCode, out var branch))
            return new ContractPage([], 0, page, size);

        return await source.SearchAsync(new ContractQuery(
            ContractScope.Clean(filter.FacilityType), branch, ContractScope.Clean(filter.NationalCode),
            ContractScope.Clean(filter.Mobile), ContractScope.Clean(filter.FacilityNumber), page, size), ct);
    }

    /// <summary>قرارداد خارج از محدوده «یافت نشد» است تا وجودش لو نرود (IDOR).</summary>
    public async Task<(FacilityContract Contract, Stream File)?> OpenAsync(ContractScope scope, string id, Guid userId,
        CancellationToken ct)
    {
        var contract = await source.FindAsync(id, ct);
        if (contract is null || !scope.CanSee(contract))
            return null;

        var file = await source.OpenFileAsync(contract.Id, ct);
        if (file is null)
            return null;

        logger.LogInformation("Facility contract {ContractNumber} ({ContractId}) downloaded by panel user {UserId}",
            contract.ContractNumber, contract.Id, userId);
        return (contract, file);
    }

    /// <summary>
    /// «دانلود همه»: فقط همهٔ قراردادهای یک نفر (کد ملی الزامی)، داخل محدودهٔ کاربر و زیر سقف تعداد و حجم.
    /// </summary>
    public async Task<(ContractArchive? Archive, ArchiveRefusal? Refusal)> PrepareArchiveAsync(ContractScope scope,
        ContractFilter filter, Guid userId, CancellationToken ct)
    {
        var nationalCode = ContractScope.Clean(filter.NationalCode);
        if (nationalCode is null)
            return (null, new ArchiveRefusal("برای دانلود همه، کد ملی را وارد کنید."));

        var o = options.Value;
        if (!scope.TryBranchFilter(filter.BranchCode, out var branch))
            return (null, new ArchiveRefusal("قراردادی برای دانلود پیدا نشد."));

        var found = await source.SearchAsync(new ContractQuery(ContractScope.Clean(filter.FacilityType), branch,
            nationalCode, ContractScope.Clean(filter.Mobile), ContractScope.Clean(filter.FacilityNumber), 1,
            o.MaxFilesPerArchive + 1), ct);
        var contracts = found.Items.Where(scope.CanSee).ToList();

        if (contracts.Count == 0)
            return (null, new ArchiveRefusal("قراردادی برای دانلود پیدا نشد."));
        if (found.Total > o.MaxFilesPerArchive)
            return (null, new ArchiveRefusal($"بیش از {o.MaxFilesPerArchive} قرارداد است؛ فیلتر را محدودتر کنید."));
        if (contracts.Sum(c => c.FileSize ?? 0) > o.MaxArchiveBytes)
            return (null, new ArchiveRefusal("حجم قراردادها از سقف دانلود یک‌جا بیشتر است؛ تکی دانلود کنید."));

        logger.LogInformation("Facility contracts archive of {Count} files downloaded by panel user {UserId}",
            contracts.Count, userId);
        return (new ContractArchive(contracts, $"contracts-{nationalCode}.zip"), null);
    }

    /// <summary>
    /// zip در یک فایل موقت (نه در حافظه) ساخته و بعد stream می‌شود؛ ZipArchive حتی در حالت async بخشی را همزمان
    /// می‌نویسد که Kestrel روی Response.Body اجازه نمی‌دهد. فایل موقت با بسته‌شدن stream پاک می‌شود.
    /// </summary>
    public async Task<Stream> BuildArchiveAsync(ContractArchive archive, CancellationToken ct)
    {
        var temp = new FileStream(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None,
            81920, FileOptions.Asynchronous | FileOptions.DeleteOnClose);
        try
        {
            await using (var zip = await ZipArchive.CreateAsync(temp, ZipArchiveMode.Create, leaveOpen: true,
                             entryNameEncoding: null, ct))
            {
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var contract in archive.Contracts)
                {
                    await using var file = await source.OpenFileAsync(contract.Id, ct);
                    if (file is null)
                        continue;

                    var entry = zip.CreateEntry(UniqueName(names, contract.ContractNumber), CompressionLevel.Fastest);
                    await using var target = await entry.OpenAsync(ct);
                    await file.CopyToAsync(target, ct);
                }
            }

            temp.Position = 0;
            return temp;
        }
        catch
        {
            await temp.DisposeAsync();
            throw;
        }
    }

    /// <summary>نام امن برای فایل: فقط کاراکترهای مجاز، بدون مسیر، با پسوند pdf.</summary>
    internal static string SafeFileName(string contractNumber)
    {
        var invalid = Path.GetInvalidFileNameChars().Concat(['/', '\\', ':']).ToHashSet();
        var name = new string(contractNumber.Select(c => invalid.Contains(c) || char.IsControl(c) ? '_' : c).ToArray()).Trim('.', ' ');
        return (string.IsNullOrEmpty(name) ? "contract" : name) + ".pdf";
    }

    private static string UniqueName(HashSet<string> used, string contractNumber)
    {
        var name = SafeFileName(contractNumber);
        for (var i = 2; !used.Add(name); i++)
            name = $"{Path.GetFileNameWithoutExtension(SafeFileName(contractNumber))}-{i}.pdf";
        return name;
    }
}
