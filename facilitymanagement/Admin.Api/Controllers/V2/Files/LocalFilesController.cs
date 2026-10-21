using FacilityManagement.Contracts.Services.Storage;
using FacilityManagement.Infrastructure.Services.Storage;

namespace Admin.Api.Controllers.V2.Files;

/// <summary>
/// فقط توسعه (بدون Minio): سرو لینک‌های امضاشدهٔ LocalFacilityFileStorage. مجوز هنگام ساختن لینک بررسی شده؛
/// این‌جا فقط امضا و زمان انقضا چک می‌شود، مثل presigned URL در Minio. با Minio این مسیر همیشه 404 است.
/// </summary>
[ApiController]
[Route("Files/Local")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class LocalFilesController : ControllerBase
{
    private readonly IFacilityFileStorage _storage;

    public LocalFilesController(IFacilityFileStorage storage)
    {
        _storage = storage;
    }

    [HttpGet]
    public IActionResult Get([FromQuery] string key, [FromQuery] string name, [FromQuery] string type, [FromQuery] string exp, [FromQuery] string sig)
    {
        if (_storage is not LocalFacilityFileStorage local) return NotFound();
        var path = local.ResolveSigned(key ?? "", name ?? "", type ?? "", exp ?? "", sig ?? "");
        return path == null ? NotFound() : PhysicalFile(path, type!, name);
    }
}
