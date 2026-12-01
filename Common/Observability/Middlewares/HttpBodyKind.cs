// این فایل در کدهای ارسالی نبود؛ از OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs) بازنویسی شد تا پروژه Build شود.
namespace OmidBank.Common.Observability.Middlewares;

public enum HttpBodyKind
{
    None,
    Json,
    Text,
    Xml,
    Form,
    Multipart,
    Binary,
    Grpc
}
