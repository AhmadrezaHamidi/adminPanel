using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using FacilityManagement.Contracts.Common;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FacilityManagement.Application.Handler.Shared;

/// <summary>پایهٔ Queryهای صفحه‌بندی‌شده.</summary>
public abstract record FacilityPagedQuery<TResponse> : BaseQuery<TResponse>
{
    [StringLength(50)] public string? Term { get; init; }
    [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 20;
}
