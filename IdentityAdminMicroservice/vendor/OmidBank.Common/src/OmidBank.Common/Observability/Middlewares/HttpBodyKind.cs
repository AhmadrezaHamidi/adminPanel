#nullable enable
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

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
