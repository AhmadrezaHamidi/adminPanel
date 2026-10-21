using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Loans.Queries.GetLoanRequest;

public sealed record GetLoanRequestQuery(long Id) : BaseQuery<BaseMessageResponse<LoanRequestDetailsDto>>;
