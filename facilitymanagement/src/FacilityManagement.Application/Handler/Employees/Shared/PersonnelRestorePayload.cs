using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Employees.Shared;

public sealed record PersonnelRestorePayload(long PersonnelId, PersonnelStatus Status);
