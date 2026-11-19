using Xunit;

namespace Broiler.UI.Standard.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class GlobalThemeCollection
{
    public const string Name = "Global theme";
}
