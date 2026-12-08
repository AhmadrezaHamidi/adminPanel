namespace OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

/// <summary>One host and one pair of containers for every test class; tests keep apart by unique data.</summary>
[CollectionDefinition(Name)]
public sealed class BackOfficeIdentityCollection : ICollectionFixture<BackOfficeIdentityApiFactory>
{
    public const string Name = "BackOfficeIdentity";
}
