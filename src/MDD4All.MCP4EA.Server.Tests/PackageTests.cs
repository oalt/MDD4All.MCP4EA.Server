using System;
using MDD4All.MCP4EA.DataModels.Contracts;
using MDD4All.MCP4EA.DataModels.Contracts.Mapping;
using MDD4All.MCP4EA.EaServer.Repository;
using Xunit;

namespace MDD4All.MCP4EA.Server.Tests
{
    [Collection(EaProjectCollection.Name)]
    public class PackageTests
    {
        private readonly EaProjectFixture _fixture;

        public PackageTests(EaProjectFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public void CreatePackage_UnderRootPackage_IsListedAsSubPackage()
        {
            string packageGuid = _fixture.CreateScratchPackage("CreatePackage_" + Guid.NewGuid().ToString("N"));

            PackageInfo rootPackage = _fixture.Repository.GetPackage(_fixture.RootPackageGuid);

            Assert.Contains(rootPackage.SubPackages, reference => reference.Guid == packageGuid);
        }

        [Fact]
        public void UpdatePackage_ChangesNameAndNotes()
        {
            string packageGuid = _fixture.CreateScratchPackage("UpdatePackage_" + Guid.NewGuid().ToString("N"));

            PackageInfo updatedPackage = _fixture.Repository.UpdatePackage(packageGuid, "Renamed Package", "Some notes", null);

            Assert.Equal("Renamed Package", updatedPackage.Name);
            Assert.Equal("Some notes", updatedPackage.Notes);
        }

        [Fact]
        public void DeletePackage_RemovesPackage()
        {
            string packageGuid = _fixture.CreateScratchPackage("DeletePackage_" + Guid.NewGuid().ToString("N"));

            _fixture.Repository.DeletePackage(packageGuid);

            Assert.Throws<EaEntityNotFoundException>(() => _fixture.Repository.GetPackage(packageGuid));
        }

        [Fact]
        public void GetPackageTree_ReturnsNestedSubPackagesAndElements()
        {
            string packageGuid = _fixture.CreateScratchPackage("GetPackageTree_" + Guid.NewGuid().ToString("N"));
            _fixture.Repository.CreatePackage(packageGuid, "SubPackage");
            _fixture.Repository.CreateElement(packageGuid, "Class", "TopLevelClass", null);

            PackageTreeNode tree = _fixture.Repository.GetPackageTree(packageGuid, 5, true, true, false);

            Assert.Contains(tree.SubPackages, node => node.Name == "SubPackage");
            Assert.Contains(tree.Elements, node => node.Name == "TopLevelClass");
        }
    }
}
