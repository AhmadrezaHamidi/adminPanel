Commit 149dfa0  2026-10-24 22:22
Remove domain events from Facility (revert of cce4cbb): change log is written explicitly in the handlers again

Changed (13):
  facilitymanagement/src/FacilityManagement.Application/DependencyInjection.cs
  facilitymanagement/src/FacilityManagement.Application/Handler/Approvals/Commands/DecideLoanRequests/DecideLoanRequestsCommandHandler.cs
  facilitymanagement/src/FacilityManagement.Application/Handler/Approvals/Commands/SetPostApprovalStage/SetPostApprovalStageCommandHandler.cs
  facilitymanagement/src/FacilityManagement.Application/Handler/Loans/Commands/AddLoanBatchMember/AddLoanBatchMemberCommandHandler.cs
  facilitymanagement/src/FacilityManagement.Application/Handler/Loans/Commands/CancelLoanRequest/CancelLoanRequestCommandHandler.cs
  facilitymanagement/src/FacilityManagement.Application/Handler/Loans/Commands/CreateLoanRequests/CreateLoanRequestsCommandHandler.cs
  facilitymanagement/src/FacilityManagement.Application/Handler/Loans/Commands/RemoveLoanBatchMember/RemoveLoanBatchMemberCommandHandler.cs
  facilitymanagement/src/FacilityManagement.Domain/Entity/Common/VersionedEntity.cs
  facilitymanagement/src/FacilityManagement.Domain/Entity/Loans/LoanBatchEntity.cs
  facilitymanagement/src/FacilityManagement.Domain/Rules/Loans/LoanBatchRules.cs
  facilitymanagement/src/FacilityManagement.Domain/Rules/Loans/LoanRequestRules.cs
  facilitymanagement/src/FacilityManagement.Infrastructure/Repositories/Transactions/EfUnitOfWork.cs
  facilitymanagement/test/FacilityManagement.Tests/Handlers/FacilityTestHost.cs
Deleted (7):
  facilitymanagement/src/FacilityManagement.Application/Handler/ChangeLogs/EventHandlers/LoanChangeLogEventHandlers.cs
  facilitymanagement/src/FacilityManagement.Contracts/Transaction/IDomainEventHandler.cs
  facilitymanagement/src/FacilityManagement.Domain/Entity/Common/DomainEntity.cs
  facilitymanagement/src/FacilityManagement.Domain/Events/DomainEvent.cs
  facilitymanagement/src/FacilityManagement.Domain/Events/Loans/LoanEvents.cs
  facilitymanagement/src/FacilityManagement.Infrastructure/DBContext/DomainEventDispatcher.cs
  facilitymanagement/test/FacilityManagement.Tests/Handlers/LoanDomainEventTests.cs

Run Apply.cmd (double-click) or: powershell -ExecutionPolicy Bypass -File Apply.ps1 -IdentityRoot <path> -FacilityRoot <path>
