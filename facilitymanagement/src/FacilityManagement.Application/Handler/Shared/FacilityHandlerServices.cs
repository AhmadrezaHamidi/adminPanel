using FacilityManagement.Contracts.Transaction;
using FacilityManagement.Domain.Services.BasicInfo;
using FacilityManagement.Domain.Services.ChangeLogs;
using FacilityManagement.Domain.Services.Common;
using FacilityManagement.Domain.Services.Companies;
using FacilityManagement.Domain.Services.Employees;
using FacilityManagement.Domain.Services.Loans;

namespace FacilityManagement.Application.Handler.Shared;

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
