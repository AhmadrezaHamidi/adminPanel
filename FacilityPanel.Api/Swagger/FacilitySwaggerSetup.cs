using System.Reflection;
using FacilityPanel.Api.Attributes;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace FacilityPanel.Api.Swagger;

/// <summary>
/// Swagger پنل Facility با راهنمای Flowها (Facility-Flows.md، EmbeddedResource) بالای صفحه.
/// Program.cs:  builder.Services.AddFacilitySwagger();  …  app.UseFacilitySwagger();
/// </summary>
public static class FacilitySwaggerSetup
{
    public const string DocumentName = "v2";

    public static IServiceCollection AddFacilitySwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc(DocumentName, new OpenApiInfo
            {
                Title = "Facility Panel API — تسهیلات سازمانی (نگین میثاق)",
                Version = DocumentName,
                Description = LoadFlowsMarkdown(),
            });
            c.EnableAnnotations();
            c.SupportNonNullableReferenceTypes();
            c.CustomSchemaIds(SchemaId);
            c.OperationFilter<HideIgnoredParametersFilter>();
            c.MapType<DateOnly>(() => new OpenApiSchema { Type = "string", Format = "date" });

            c.AddSecurityDefinition("cookie", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Cookie,
                Name = FacilityPermissionFilter.TokenCookie,
                Description = "همان کوکی ورود پنل (Admin.Api → Authentication/Login).",
            });
            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "cookie" } }] = [],
            });

            foreach (var xml in Directory.GetFiles(AppContext.BaseDirectory, "*.xml"))
                if (File.Exists(Path.ChangeExtension(xml, ".dll")))
                    c.IncludeXmlComments(xml, includeControllerXmlComments: true);
        });
        return services;
    }

    public static WebApplication UseFacilitySwagger(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(o =>
        {
            o.SwaggerEndpoint($"/swagger/{DocumentName}/swagger.json", "Facility Panel v2");
            o.DocumentTitle = "Facility Panel API";
            o.DisplayRequestDuration();
            o.DisplayOperationId();
            o.EnableFilter();
            o.DefaultModelsExpandDepth(0);
        });
        return app;
    }

    private static string SchemaId(Type type)
    {
        static string Name(Type t) => t.IsGenericType
            ? $"{t.Name[..t.Name.IndexOf('`')]}Of{string.Join("And", t.GetGenericArguments().Select(Name))}"
            : t.Name;
        var ns = type.Namespace ?? string.Empty;
        var area = ns.Contains(".Contracts.") ? ns[(ns.LastIndexOf('.') + 1)..] : string.Empty;
        return string.IsNullOrEmpty(area) ? Name(type) : $"{area}.{Name(type)}";
    }

    private static string LoadFlowsMarkdown()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var name = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("Facility-Flows.md", StringComparison.OrdinalIgnoreCase));
        if (name is null) return "راهنمای Flowها پیدا نشد (Swagger/Facility-Flows.md باید EmbeddedResource باشد).";
        using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd();
    }
}
