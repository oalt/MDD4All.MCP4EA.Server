using System;
using System.Collections.Generic;
using MDD4All.MCP4EA.DataModels.Contracts.Mapping;
using Xunit;

namespace MDD4All.MCP4EA.Server.Tests
{
    [Collection(EaProjectCollection.Name)]
    public class SearchTests
    {
        private readonly EaProjectFixture _fixture;

        private readonly string _packageGuid;

        public SearchTests(EaProjectFixture fixture)
        {
            _fixture = fixture;
            _packageGuid = fixture.CreateScratchPackage("SearchTests_" + Guid.NewGuid().ToString("N"));
        }

        [Fact]
        public void SearchElements_FindsElementByNameSubstring()
        {
            string uniqueMarker = Guid.NewGuid().ToString("N");
            ElementInfo element = _fixture.Repository.CreateElement(_packageGuid, "Class", "Search" + uniqueMarker + "Target", null);

            IReadOnlyList<SearchResultItem> results = _fixture.Repository.SearchElements(uniqueMarker, null, null);

            Assert.Contains(results, item => item.Guid == element.Guid);
        }

        [Fact]
        public void SearchElements_ScopedToPackage_ExcludesElementsOutsideScope()
        {
            string uniqueMarker = Guid.NewGuid().ToString("N");
            string otherPackageGuid = _fixture.CreateScratchPackage("OtherScope_" + uniqueMarker);

            ElementInfo insideElement = _fixture.Repository.CreateElement(_packageGuid, "Class", uniqueMarker + "Inside", null);
            ElementInfo outsideElement = _fixture.Repository.CreateElement(otherPackageGuid, "Class", uniqueMarker + "Outside", null);

            IReadOnlyList<SearchResultItem> results = _fixture.Repository.SearchElements(uniqueMarker, null, _packageGuid);

            Assert.Contains(results, item => item.Guid == insideElement.Guid);
            Assert.DoesNotContain(results, item => item.Guid == outsideElement.Guid);
        }
    }
}
