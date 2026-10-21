using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.Handler.Employees.Shared;

public sealed record PersonnelRestorePayload(long PersonnelId, PersonnelStatus Status);
