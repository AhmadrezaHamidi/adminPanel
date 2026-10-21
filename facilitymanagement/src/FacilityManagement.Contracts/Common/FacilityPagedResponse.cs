using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FacilityManagement.Contracts.Common;

public sealed record FacilityPagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
