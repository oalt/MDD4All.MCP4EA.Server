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
        public void MovePackage_ChangesParent_AndKeepsContent_AfterReopen()
        {
            string sourcePackageGuid = _fixture.CreateScratchPackage("MovePackageSource_" + Guid.NewGuid().ToString("N"));
            string targetPackageGuid = _fixture.CreateScratchPackage("MovePackageTarget_" + Guid.NewGuid().ToString("N"));
            PackageInfo package = _fixture.Repository.CreatePackage(sourcePackageGuid, "Moved");
            ElementInfo element = _fixture.Repository.CreateElement(package.Guid, "Class", "Customer", null);

            PackageInfo movedPackage = _fixture.Repository.MovePackage(package.Guid, targetPackageGuid);

            // Without reopening, so that the cached model is checked as well.
            Assert.Equal(targetPackageGuid, movedPackage.ParentPackageGuid);
            Assert.Empty(_fixture.Repository.GetPackage(sourcePackageGuid).SubPackages);
            Assert.Empty(_fixture.Repository.GetPackage(sourcePackageGuid).Elements);

            _fixture.Repository.OpenProject(_fixture.DatabasePath);

            Assert.Empty(_fixture.Repository.GetPackage(sourcePackageGuid).SubPackages);
            Assert.Empty(_fixture.Repository.GetPackage(sourcePackageGuid).Elements);
            Assert.Contains(_fixture.Repository.GetPackage(targetPackageGuid).SubPackages, reference => reference.Guid == package.Guid);
            Assert.Equal(package.Guid, _fixture.Repository.GetElement(element.Guid).ParentPackageGuid);
        }

        [Fact]
        public void MovePackage_IntoOwnSubPackage_Throws()
        {
            string packageGuid = _fixture.CreateScratchPackage("MovePackageCycle_" + Guid.NewGuid().ToString("N"));
            PackageInfo subPackage = _fixture.Repository.CreatePackage(packageGuid, "SubPackage");

            Assert.Throws<InvalidOperationException>(() => _fixture.Repository.MovePackage(packageGuid, subPackage.Guid));
            Assert.Throws<InvalidOperationException>(() => _fixture.Repository.MovePackage(packageGuid, packageGuid));
        }

        [Fact]
        public void MovePackage_RootPackage_Throws()
        {
            string targetPackageGuid = _fixture.CreateScratchPackage("MovePackageRoot_" + Guid.NewGuid().ToString("N"));

            Assert.Throws<InvalidOperationException>(() => _fixture.Repository.MovePackage(_fixture.RootPackageGuid, targetPackageGuid));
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

        [Fact]
        public void GetPackageTree_DoesNotListSubPackagesAsElements()
        {
            string packageGuid = _fixture.CreateScratchPackage("TreeNoDuplicate_" + Guid.NewGuid().ToString("N"));
            PackageInfo subPackage = _fixture.Repository.CreatePackage(packageGuid, "SubPackage");
            _fixture.Repository.CreateElement(packageGuid, "Class", "TopLevelClass", null);

            PackageTreeNode tree = _fixture.Repository.GetPackageTree(packageGuid, 5, true, true, false);

            Assert.Equal(subPackage.Guid, Assert.Single(tree.SubPackages).Guid);
            Assert.Equal("TopLevelClass", Assert.Single(tree.Elements).Name);
            Assert.Null(tree.SubPackages[0].ContentOmitted);
        }

        [Fact]
        public void GetPackageTree_BelowMaxDepth_ListsSubPackagesWithoutContent()
        {
            string packageGuid = _fixture.CreateScratchPackage("TreeDepth_" + Guid.NewGuid().ToString("N"));
            PackageInfo subPackage = _fixture.Repository.CreatePackage(packageGuid, "SubPackage");
            _fixture.Repository.CreateElement(subPackage.Guid, "Class", "HiddenClass", null);

            PackageTreeNode tree = _fixture.Repository.GetPackageTree(packageGuid, 0, true, true, false);

            PackageTreeNode omitted = Assert.Single(tree.SubPackages);
            Assert.Equal(subPackage.Guid, omitted.Guid);
            Assert.True(omitted.ContentOmitted);
            Assert.Empty(omitted.Elements);
            Assert.Empty(tree.Elements);
        }

        [Fact]
        public void GetPackageTree_WithConnectors_ReturnsPackageConnectors()
        {
            string packageGuid = _fixture.CreateScratchPackage("TreeConnectors_" + Guid.NewGuid().ToString("N"));
            PackageInfo source = _fixture.Repository.CreatePackage(packageGuid, "Source");
            PackageInfo target = _fixture.Repository.CreatePackage(packageGuid, "Target");
            ConnectorInfo connector = _fixture.Repository.CreateConnector(source.Guid, target.Guid, "Dependency", null);

            PackageTreeNode tree = _fixture.Repository.GetPackageTree(packageGuid, 5, true, true, true);

            PackageTreeNode sourceNode = Assert.Single(tree.SubPackages, node => node.Guid == source.Guid);
            Assert.Contains(sourceNode.Connectors, reference => reference.Guid == connector.Guid);
        }
    }
}
