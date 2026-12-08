using Microsoft.Extensions.DependencyInjection;
using OmidBank.Common.Exceptions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.Common.Data.Abstraction;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Security;

/// <summary>Optimistic concurrency on SQL Server's RowVersion: of two writers that read the same row, the second loses.</summary>
public class ConcurrencyTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Second_writer_of_a_stale_panel_user_gets_a_conflict()
    {
        var created = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        await using var first = Factory.Services.CreateAsyncScope();
        await using var second = Factory.Services.CreateAsyncScope();
        var mine = await Users(first).RetrieveAsync(created.Id);
        var theirs = await Users(second).RetrieveAsync(created.Id);

        mine!.Deactivate(DateTime.Now);
        await SaveAsync(first, mine);
        theirs!.Deactivate(DateTime.Now);

        await FluentActions.Awaiting(() => SaveAsync(second, theirs)).Should().ThrowAsync<ConcurrencyConflictException>();
    }

    private static IPanelUsersCommandRepository Users(AsyncServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<IPanelUsersCommandRepository>();

    private static async Task SaveAsync(AsyncServiceScope scope, Core.Domain.PanelUsers.PanelUser user)
    {
        await Users(scope).UpdateAsync(user);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken.None);
    }
}
