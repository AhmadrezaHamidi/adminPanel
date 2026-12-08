using OmidBank.BackOffice.Identity.Core.Domain.Permissions.Exceptions;
using OmidBank.BackOffice.Identity.Core.DomainService.Permissions;

namespace OmidBank.BackOffice.Identity.UnitTest.DomainService;

/// <summary>Domain fix 6: the permission (menu) tree has no cycles.</summary>
public class PermissionHierarchyPolicyTests
{
    private readonly PermissionHierarchyPolicy _policy = new();

    // root ─┬─ a ── a1 ── a2
    //       └─ b
    private static readonly Guid Root = Guid.NewGuid();
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid A1 = Guid.NewGuid();
    private static readonly Guid A2 = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();

    private static readonly IReadOnlyDictionary<Guid, Guid?> Tree = new Dictionary<Guid, Guid?>
    {
        [Root] = null,
        [A] = Root,
        [A1] = A,
        [A2] = A1,
        [B] = Root
    };

    [Fact]
    public void no_parent_is_always_allowed()
    {
        var act = () => _policy.EnsureParentAllowed(A, null, Tree);

        act.Should().NotThrow();
    }

    [Fact]
    public void a_permission_cannot_be_its_own_parent()
    {
        var act = () => _policy.EnsureParentAllowed(A, A, Tree);

        act.Should().Throw<PermissionParentCycleException>();
    }

    [Fact]
    public void a_permission_cannot_move_under_its_child()
    {
        var act = () => _policy.EnsureParentAllowed(A, A1, Tree);

        act.Should().Throw<PermissionParentCycleException>();
    }

    [Fact]
    public void a_permission_cannot_move_under_a_deeper_descendant()
    {
        var act = () => _policy.EnsureParentAllowed(Root, A2, Tree);

        act.Should().Throw<PermissionParentCycleException>();
    }

    [Theory]
    [MemberData(nameof(AllowedMoves))]
    public void a_parent_outside_the_subtree_is_allowed(Guid permission, Guid parent)
    {
        var act = () => _policy.EnsureParentAllowed(permission, parent, Tree);

        act.Should().NotThrow();
    }

    public static TheoryData<Guid, Guid> AllowedMoves() => new()
    {
        { A, B },      // to a sibling
        { A2, A },     // up to a grandparent
        { B, A2 },     // under a leaf of another branch
        { A1, Root }   // to the top
    };

    [Fact]
    public void a_new_parent_that_is_not_stored_yet_is_allowed()
    {
        var act = () => _policy.EnsureParentAllowed(A, Guid.NewGuid(), Tree);

        act.Should().NotThrow();
    }

    [Fact]
    public void a_permission_that_is_not_stored_yet_can_take_any_parent()
    {
        var act = () => _policy.EnsureParentAllowed(Guid.NewGuid(), A2, Tree);

        act.Should().NotThrow();
    }

    [Fact]
    public void a_cycle_already_in_the_data_does_not_loop_forever()
    {
        var x = Guid.NewGuid();
        var y = Guid.NewGuid();
        var broken = new Dictionary<Guid, Guid?> { [x] = y, [y] = x, [A] = null };

        var act = () => _policy.EnsureParentAllowed(A, x, broken);

        act.ExecutionTime().Should().BeLessThan(TimeSpan.FromSeconds(1));
        act.Should().NotThrow();
    }

    [Fact]
    public void a_permission_inside_an_existing_cycle_is_still_refused()
    {
        var x = Guid.NewGuid();
        var y = Guid.NewGuid();
        var broken = new Dictionary<Guid, Guid?> { [x] = y, [y] = x };

        var act = () => _policy.EnsureParentAllowed(x, y, broken);

        act.Should().Throw<PermissionParentCycleException>();
    }

    [Fact]
    public void the_tree_is_required()
    {
        var act = () => _policy.EnsureParentAllowed(A, B, null!);

        act.Should().Throw<ArgumentNullException>();
    }
}
