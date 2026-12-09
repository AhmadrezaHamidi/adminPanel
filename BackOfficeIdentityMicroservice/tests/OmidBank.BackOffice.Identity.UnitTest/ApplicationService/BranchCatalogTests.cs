using OmidBank.BackOffice.Identity.Core.Contracts.Services.Notices;
using Microsoft.Extensions.Options;
using OmidBank.Common.Data.Abstraction;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelSessions;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Applications;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Branches;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.Branches;
using OmidBank.BackOffice.Identity.Core.Domain.Branches.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Core.DomainService.Policies;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>فهرست مرجع شعب، و اینکه کد شعبهٔ کاربر پنل از همین فهرست باشد و نامش از آن پر شود.</summary>
public class BranchCatalogTests
{
    private readonly IPanelUsersCommandRepository _users = Substitute.For<IPanelUsersCommandRepository>();
    private readonly IBranchesCommandRepository _branches = Substitute.For<IBranchesCommandRepository>();
    private readonly PanelUserService _service;

    public BranchCatalogTests()
    {
        var roles = Substitute.For<IRolesCommandRepository>();
        roles.RetrieveManyAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Role>());
        _service = new PanelUserService(_users, Substitute.For<IPanelUsersQueryRepository>(), roles,
            Substitute.For<IPanelSessionRevoker>(), Substitute.For<IIdentityVerifier>(), Make.Hasher, Make.Sms(),
            Substitute.For<ISecurityEventLog>(), Options.Create(new PanelUserOptions()), Substitute.For<IUnitOfWork>(),
            new FixedTimeProvider(Make.Now.AddMinutes(10)), new SegregationOfDutiesPolicy<Guid>([]),
            Substitute.For<IApplicationsCommandRepository>(), _branches, Make.SignedInAdmin(_users, roles), Substitute.For<IUserNotifier>());
    }

    [Fact]
    public void a_branch_is_shown_as_code_and_title()
    {
        var branch = Branch.Register(" 001 ", " شعبه مرکزی ", Make.Now);

        branch.Code.Value.Should().Be("001");
        branch.Display.Should().Be("001 شعبه مرکزی");
        branch.IsActive.Should().BeTrue();
    }

    [Fact]
    public void code_and_title_are_required()
    {
        ((Action)(() => Branch.Register(" ", "شعبه", Make.Now))).Should().Throw<BranchCodeRequiredException>();
        ((Action)(() => Branch.Register("001", " ", Make.Now))).Should().Throw<BranchTitleInvalidException>();
    }

    [Fact]
    public async Task the_branch_name_comes_from_the_catalog_not_the_request()
    {
        var user = StoredUser(branchCode: null);
        Stored(Branch.Register("001", "شعبه مرکزی", Make.Now));

        var result = await _service.Update(Edit(user, "001", "نام دلخواه"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        user.BranchCode!.Value.Should().Be("001");
        user.BranchName.Should().Be("شعبه مرکزی");
    }

    [Fact]
    public async Task an_unknown_branch_code_is_refused()
    {
        var user = StoredUser(branchCode: null);

        var result = await _service.Update(Edit(user, "999", null), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Code.Should().Be(BackOfficeIdentityErrorCodes.BranchNotFound);
        user.BranchCode.Should().BeNull();
    }

    [Fact]
    public async Task an_inactive_branch_takes_no_new_user()
    {
        var user = StoredUser(branchCode: null);
        var branch = Branch.Register("002", "شعبه ونک", Make.Now);
        branch.Deactivate(Make.Now);
        Stored(branch);

        var result = await _service.Update(Edit(user, "002", null), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        user.BranchCode.Should().BeNull();
    }

    [Fact]
    public async Task an_old_user_whose_code_is_not_in_the_catalog_yet_can_still_be_edited()
    {
        var user = StoredUser(branchCode: "101");

        var result = await _service.Update(Edit(user, "101", "شعبه مرکزی"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    private PanelUser StoredUser(string? branchCode)
    {
        var user = Make.User(branchCode);
        _users.RetrieveAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        return user;
    }

    private void Stored(Branch branch) =>
        _branches.RetrieveByCodeAsync(branch.Code.Value, Arg.Any<CancellationToken>()).Returns(branch);

    private static UpdatePanelUserRequest Edit(PanelUser user, string? branchCode, string? branchName) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        NationalCode = user.NationalCode.Value,
        MobileNumber = user.Mobile.Value,
        BranchCode = branchCode,
        BranchName = branchName
    };
}
