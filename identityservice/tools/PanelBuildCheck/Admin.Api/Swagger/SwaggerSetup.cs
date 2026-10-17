using System.Reflection;
using Microsoft.OpenApi.Models;
using OmidBank.Common.Cookie;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Admin.Api.Swagger;

/// <summary>
/// Swagger پنل مدیریت:
///   - توضیح کوتاه بالای Swagger + راهنمای کامل Flowها و Endpointها روی /guide (guide.html، Embedded Resource؛ ساخته‌شده با tools/build-api-guide.py)
///   - Annotationها (SwaggerOperation / SwaggerResponse / SwaggerTag)
///   - احراز هویت با کوکی
///   - SchemaId کامل تا کلاس‌های هم‌نام (قرارداد قدیمی و جدید) تداخل نکنند
/// Program.cs:  builder.Services.AddAdminSwagger();  …  app.UseAdminSwagger();
/// </summary>
public static class SwaggerSetup
{
    public const string DocumentName = "v2";

    public static IServiceCollection AddAdminSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc(DocumentName, new OpenApiInfo
            {
                Title = "Admin Panel API — مدیریت کاربران و دسترسی",
                Version = DocumentName,
                Description = Summary,
            });

            c.EnableAnnotations();
            c.SupportNonNullableReferenceTypes();
            c.CustomSchemaIds(type => SchemaId(type));
            c.DocumentFilter<TagDescriptionsDocumentFilter>();
            c.OperationFilter<HideIgnoredParametersFilter>();

            c.AddSecurityDefinition("cookie", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Cookie,
                Name = CookieKey.Token,
                Description = "بعد از Login کوکی خودکار ست می‌شود. در Swagger UI روی همان دامنه، Try it out بعد از Login کار می‌کند.",
            });
            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "cookie" } }] = [],
            });

            // XML Comments (اگر GenerateDocumentationFile روشن است)
            foreach (var xml in Directory.GetFiles(AppContext.BaseDirectory, "*.xml"))
                if (File.Exists(Path.ChangeExtension(xml, ".dll")))
                    c.IncludeXmlComments(xml, includeControllerXmlComments: true);
        });
        return services;
    }

    public static WebApplication UseAdminSwagger(this WebApplication app)
    {
        app.MapGet("/guide", () => Results.Content(LoadGuideHtml(), "text/html; charset=utf-8")).ExcludeFromDescription();
        app.UseSwagger();
        app.UseSwaggerUI(o =>
        {
            o.SwaggerEndpoint($"/swagger/{DocumentName}/swagger.json", "Admin Panel v2");
            o.DocumentTitle = "Admin Panel API";
            o.DisplayRequestDuration();
            o.DisplayOperationId();
            o.EnableFilter();
            o.DefaultModelsExpandDepth(0);
        });
        return app;
    }

    /// <summary>«Namespace.Type» بدون پیشوند پروژه؛ جنریک‌ها خوانا.</summary>
    private static string SchemaId(Type type)
    {
        static string Name(Type t) => t.IsGenericType
            ? $"{t.Name[..t.Name.IndexOf('`')]}Of{string.Join("And", t.GetGenericArguments().Select(Name))}"
            : t.Name;

        var ns = type.Namespace ?? string.Empty;
        var area = ns.Contains(".Contracts.") ? ns[(ns.LastIndexOf('.') + 1)..] : ns.Replace("IdentityService.", "").Replace('.', '_');
        return string.IsNullOrEmpty(area) ? Name(type) : $"{area}.{Name(type)}";
    }

    /// <summary>توضیح کوتاه بالای Swagger؛ شرح کامل Flowها در /guide است.</summary>
    private const string Summary = """
        مدیریت کاربران پنل، نقش‌ها و دسترسی‌ها (Identity).

        **[راهنمای کامل: Flowها، ترتیب صدا زدن و فهرست Endpointها ←](/guide)**

        - احراز هویت با کوکی HttpOnly (در فرانت `credentials: 'include'`)؛ توکن در بدنه نیست.
        - `401` ← صفحهٔ ورود · `403` ← دکمه نباید نمایش داده شود · `RowVersion` قدیمی ← دوباره GET.
        """;

    private static string LoadGuideHtml()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var name = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("guide.html", StringComparison.OrdinalIgnoreCase));
        if (name is null) return "<p>راهنما پیدا نشد (Swagger/guide.html باید EmbeddedResource باشد؛ python3 tools/build-api-guide.py).</p>";
        using var stream = assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

/// <summary>توضیح کوتاه هر Tag با ارجاع به Flowها.</summary>
public sealed class TagDescriptionsDocumentFilter : IDocumentFilter
{
    private static readonly Dictionary<string, string> Descriptions = new()
    {
        ["احراز هویت پنل مدیریت"] = "Flowهای F1 تا F3: ورود، Me، منو، تغییر رمز، خروج.",
        ["مدیریت کاربران — دسترسی‌ها"] = "کاتالوگ مجوزها؛ Tree برای چک‌باکس‌ها (F4، F5، F11).",
        ["مدیریت کاربران — نقش‌ها"] = "F4 تا F6: تعریف نقش، چک‌باکس مجوزها، غیرفعال‌سازی، ماتریس.",
        ["مدیریت کاربران — گروه‌ها"] = "مثل نقش‌ها (تصمیم D1 باز است).",
        ["مدیریت کاربران — کاربران پنل"] = "F7 تا F13: تعریف کاربر، نقش و دامنه، استثنای مجوز، غیرفعال‌سازی، رمز، خروج اجباری.",
        ["مدیریت کاربران — لاگ امنیتی"] = "F15: گزارش تغییرات کاربران و دسترسی‌ها.",
        ["مدیریت کاربران — Lookup"] = "Dropdownهای فرم کاربر (F7، F8، F10).",
    };

    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        swaggerDoc.Tags ??= new List<OpenApiTag>();
        foreach (var (name, description) in Descriptions)
        {
            var tag = swaggerDoc.Tags.FirstOrDefault(t => t.Name == name);
            if (tag is null) swaggerDoc.Tags.Add(new OpenApiTag { Name = name, Description = description });
            else tag.Description ??= description;
        }
    }
}
