using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Request;
using OmidBank.BackOffice.Identity.Core.Domain.Permissions;
using OmidBank.BackOffice.Identity.Core.DomainService.Permissions;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>Domain fix 6: PermissionService.Update refuses a parent that would make a cycle, before anything changes.</summary>
public class PermissionServiceHierarchyTests
{
    private readonly IPermissionsCommandRepository _permissions = Substitute.For<IPermissionsCommandRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly PermissionService _service;

    // parent ── child
    private readonly Permission _parent = Permission.Register(null, "مدیریت کاربران", null, null, null, null, null, false, true, Make.Now);
    private readonly Permission _child;

    public PermissionServiceHierarchyTests()
    {
        _child = Permission.Register(null, "فهرست کاربران", null, null, null, _parent.BusinessId, null, false, true, Make.Now);
        foreach (var permission in new[] { _parent, _child })
            _permissions.RetrieveAsync(permission.BusinessId, Arg.Any<CancellationToken>()).Returns(permission);
        _permissions.RetrieveParentsAsync(Arg.Any<CancellationToken>()).Returns(new Dictionary<Guid, Guid?>
        {
            [_parent.BusinessId] = null,
            [_child.BusinessId] = _parent.BusinessId
        });

        _service = new PermissionService(_permissions, Substitute.For<IPermissionsQueryRepository>(),
            new PermissionHierarchyPolicy(), _unitOfWork, new FixedTimeProvider(Make.Now.AddMinutes(1)));
    }

    private static UpdatePermissionRequest MoveUnder(Permission permission, Guid? parentId) => new()
    {
        Id = permission.BusinessId,
        Title = permission.Title,
        ParentId = parentId
    };

    [Fact]
    public async Task moving_a_parent_under_its_child_is_refused_and_nothing_is_saved()
    {
        var result = await _service.Update(MoveUnder(_parent, _child.BusinessId), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Category.Should().Be(EErrorCategory.Validation);
        result.Error.Code.Should().Be(BackOfficeIdentityErrorCodes.RequestInvalid);
        _parent.ParentId.Should().BeNull();
        await _permissions.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task an_allowed_parent_is_saved()
    {
        var other = Permission.Register(null, "گزارش‌ها", null, null, null, null, null, false, true, Make.Now);
        _permissions.RetrieveAsync(other.BusinessId, Arg.Any<CancellationToken>()).Returns(other);

        var result = await _service.Update(MoveUnder(_child, other.BusinessId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _child.ParentId.Should().Be(other.BusinessId);
        await _permissions.Received(1).UpdateAsync(_child, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task removing_the_parent_is_saved()
    {
        var result = await _service.Update(MoveUnder(_child, null), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _child.ParentId.Should().BeNull();
    }
}
