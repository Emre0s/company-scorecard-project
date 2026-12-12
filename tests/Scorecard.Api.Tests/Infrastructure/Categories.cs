namespace Scorecard.Api.Tests.Infrastructure;

/// <summary>
/// Test categories. The selector splits the profiles (docs/testing.md, Two speeds rule 4):
/// fast runs Category!=Integration, full adds Category=Integration.
/// </summary>
internal static class Categories
{
    public const string Name = "Category";
    public const string Integration = "Integration";
}
