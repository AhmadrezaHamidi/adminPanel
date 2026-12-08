using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using OmidBank.Common.Controllers;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.Common.Idempotency;

/// <summary>
/// Marks an action as safe to retry under an <c>Idempotency-Key</c> header. Place it after the authentication
/// filters (give it a higher <c>Order</c>) so the caller is known when the key is scoped.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class IdempotentAttribute : TypeFilterAttribute
{
    public IdempotentAttribute()
        : base(typeof(IdempotencyFilter))
    {
        Order = 100;
    }
}
