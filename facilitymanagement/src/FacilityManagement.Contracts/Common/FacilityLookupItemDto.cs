using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FacilityManagement.Contracts.Common;

/// <summary>آیتم Dropdown. Id عدد (int64) است، مثل companyId در بقیهٔ سرویس‌ها.</summary>
public sealed record FacilityLookupItemDto(long Id, string Title);
