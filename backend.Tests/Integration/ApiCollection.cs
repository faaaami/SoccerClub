using Xunit;

namespace backend.Tests.Integration;

// Every integration test class marked [Collection(ApiCollection.Name)] shares ONE running API
// (one ApiTestFactory). Classes in the same collection run one after another, not in parallel,
// so they never race each other on the shared test database.
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiTestFactory>
{
    public const string Name = "API";
}
