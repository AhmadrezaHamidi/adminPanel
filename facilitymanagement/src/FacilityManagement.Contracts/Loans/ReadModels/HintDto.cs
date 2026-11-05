using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FacilityManagement.Contracts.Loans.ReadModels;

public sealed record HintDto(HintLevel Level, string Text);
