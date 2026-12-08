using Xunit;

namespace PracticeManager.Staff.IntegrationTests;

/// <summary>
/// All integration test classes share one fixture and therefore one freshly created database.
/// xUnit must not run this collection in parallel with other collections.
/// </summary>
[CollectionDefinition("Staff API", DisableParallelization = true)]
public sealed class StaffApiCollection : ICollectionFixture<StaffApiFixture>
{
    public const string Name = "Staff API";
}
