namespace OmidBank.AdminPanel.IntegrationTest.Infrastructure;

/// <summary>One host and one pair of containers for every test class; tests keep apart by unique data.</summary>
[CollectionDefinition(Name)]
public sealed class AdminPanelCollection : ICollectionFixture<AdminPanelApiFactory>
{
    public const string Name = "AdminPanel";
}
