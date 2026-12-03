namespace PayLedger.IntegrationTests.TestSupport;

/// <summary>All test classes in this collection share ONE ApiFactory (one SQL container).</summary>
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}