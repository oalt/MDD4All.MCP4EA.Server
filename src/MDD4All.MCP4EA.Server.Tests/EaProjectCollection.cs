using Xunit;

namespace MDD4All.MCP4EA.Server.Tests
{
    [CollectionDefinition(Name)]
    public class EaProjectCollection : ICollectionFixture<EaProjectFixture>
    {
        public const string Name = "EA Project";
    }
}
