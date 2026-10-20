using System.Text.Json.Serialization;
using MediatR;
using OmidBank.Common.Interface;
using OmidBank.Common.Models;

namespace OmidBank.Common.Base.MediatR;

public abstract record BaseCommand<TResponse> : IRequest<TResponse>
{
    [JsonIgnore] public RequestInfo RequestInfo { get; set; } = new();
    [JsonIgnore] public CurrentUserModel CurrentUser { get; set; }
}
