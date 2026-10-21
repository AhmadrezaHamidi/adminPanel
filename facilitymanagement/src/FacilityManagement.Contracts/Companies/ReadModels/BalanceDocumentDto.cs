using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FacilityManagement.Contracts.Companies.ReadModels;

public sealed record BalanceDocumentDto(long Id, string? Month, string DocumentType, string? Description, StoredFileDto File);
