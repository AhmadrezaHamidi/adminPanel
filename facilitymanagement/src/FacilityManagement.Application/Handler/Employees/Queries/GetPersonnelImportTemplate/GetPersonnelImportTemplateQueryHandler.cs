using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Employees.Queries.GetPersonnelImportTemplate;

public sealed class GetPersonnelImportTemplateQueryHandler : PersonnelHandlerBase, IBaseHandler<GetPersonnelImportTemplateQuery, BaseMessageResponse<FileContentDto>>
{
    /// <summary>
    /// فایل ثابت قالب در Admin.Api/wwwroot/templates/personnel-sample.xlsx که با بیلد و Publish کنار برنامه کپی می‌شود
    /// (در کانتینر: /app/wwwroot/templates/personnel-sample.xlsx). روی لینوکس نام فایل به حروف بزرگ و کوچک حساس است.
    /// </summary>
    public const string TemplateFileName = "personnel-sample.xlsx";
    private static readonly string TemplatePath = Path.Combine(AppContext.BaseDirectory, "wwwroot", "templates", TemplateFileName);

    public GetPersonnelImportTemplateQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public Task<BaseMessageResponse<FileContentDto>> Handle(GetPersonnelImportTemplateQuery request, CancellationToken ct)
    {
        if (!File.Exists(TemplatePath)) throw FacilityDomainException.NotFound("فایل نمونهٔ اکسل پرسنل یافت نشد.");
        Stream content = File.OpenRead(TemplatePath);
        return Task.FromResult(Ok(new FileContentDto(content, TemplateFileName, Xlsx.ContentType)));
    }
}
