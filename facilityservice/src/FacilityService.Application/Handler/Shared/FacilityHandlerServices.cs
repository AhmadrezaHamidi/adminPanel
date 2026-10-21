using FacilityService.Contracts.Transaction;
using FacilityService.Domain.Services.BasicInfo;
using FacilityService.Domain.Services.ChangeLogs;
using FacilityService.Domain.Services.Common;
using FacilityService.Domain.Services.Companies;
using FacilityService.Domain.Services.Employees;
using FacilityService.Domain.Services.Loans;

namespace FacilityService.Application.Handler.Shared;

/// <summary>
/// وابستگی‌های مشترک همهٔ Handlerهای پنل (کاربر جاری، زمان، Repositoryها و IUnitOfWork) در یک سرویس Scoped،
/// تا سازندهٔ هر Handler فقط همین و وابستگی خاص خودش (مثل ذخیره‌ساز فایل) را بگیرد.
/// ثبت: DependencyInjection.AddApplicationService.
/// </summary>
public sealed class FacilityHandlerServices
{
    public FacilityHandlerServices(
        IFacilityCurrentUser currentUser,
        TimeProvider time,
        ISchemeRepository schemeRepository,
        ICompanyRepository companyRepository,
        IPersonnelRepository personnelRepository,
        ILoanRepository loanRepository,
        IChangeLogRepository changeLogRepository,
        IStoredFileRepository fileRepository,
        IUnitOfWork unitOfWork)
    {
        CurrentUser = currentUser;
        Time = time;
        SchemeRepository = schemeRepository;
        CompanyRepository = companyRepository;
        PersonnelRepository = personnelRepository;
        LoanRepository = loanRepository;
        ChangeLogRepository = changeLogRepository;
        FileRepository = fileRepository;
        UnitOfWork = unitOfWork;
    }

    public IFacilityCurrentUser CurrentUser { get; }

    public TimeProvider Time { get; }

    public ISchemeRepository SchemeRepository { get; }

    public ICompanyRepository CompanyRepository { get; }

    public IPersonnelRepository PersonnelRepository { get; }

    public ILoanRepository LoanRepository { get; }

    public IChangeLogRepository ChangeLogRepository { get; }

    public IStoredFileRepository FileRepository { get; }

    public IUnitOfWork UnitOfWork { get; }
}
