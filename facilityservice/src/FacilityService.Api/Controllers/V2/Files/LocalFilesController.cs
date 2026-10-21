using FacilityService.Contracts.Persistence;
using FacilityService.Infrastructure.Services.Storage;
using Microsoft.AspNetCore.Mvc;

namespace FacilityService.Api.Controllers.V2.Files;

/// <summary>
/// فقط توسعه (بدون Minio): سرو لینک‌های امضاشدهٔ LocalFacilityFileStorage. مجوز هنگام ساختن لینک بررسی شده؛
/// این‌جا فقط امضا و زمان انقضا چک می‌شود، مثل presigned URL در Minio. با Minio این مسیر همیشه 404 است.
/// </summary>
[ApiController]
[Route("Files/Local")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class LocalFilesController(IFacilityFileStorage storage) : ControllerBase
{
    [HttpGet]
    public IActionResult Get([FromQuery] string key, [FromQuery] string name, [FromQuery] string type, [FromQuery] string exp, [FromQuery] string sig)
    {
        if (storage is not LocalFacilityFileStorage local) return NotFound();
        var path = local.ResolveSigned(key ?? "", name ?? "", type ?? "", exp ?? "", sig ?? "");
        return path == null ? NotFound() : PhysicalFile(path, type!, name);
    }
}
