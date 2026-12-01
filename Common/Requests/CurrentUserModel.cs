using Microsoft.AspNetCore.Mvc.ModelBinding;
using Newtonsoft.Json;

namespace OmidBank.Common.Requests;

public class CurrentUserModel
{
    [BindNever][JsonIgnore] public int Id { get; set; }
    [BindNever][JsonIgnore] public required string UserName { get; set; }
    [BindNever] [JsonIgnore] public string TosanToken { get; set; } = string.Empty;
    [BindNever][JsonIgnore] public required string NationalCode { get; set; }
    [BindNever][JsonIgnore] public required DateTime? BirthDate { get; set; }
    [BindNever][JsonIgnore] public long? BankCustomerNumber { get; set; }
}
