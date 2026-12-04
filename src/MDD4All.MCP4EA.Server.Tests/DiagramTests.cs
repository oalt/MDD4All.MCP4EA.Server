using System;
using System.Collections.Generic;
using MDD4All.MCP4EA.DataModels.Contracts;
using MDD4All.MCP4EA.DataModels.Contracts.Mapping;
using MDD4All.MCP4EA.EaServer.Repository;
using Xunit;

namespace MDD4All.MCP4EA.Server.Tests
{
    [Collection(EaProjectCollection.Name)]
    public class DiagramTests
    {
        private readonly EaProjectFixture _fixture;

        private readonly string _packageGuid;

        public DiagramTests(EaProjectFixture fixture)
        {
            _fixture = fixture;
            _packageGuid = fixture.CreateScratchPackage("DiagramTests_" + Guid.NewGuid().ToString("N"));
        }

        [Fact]
        public void MoveDiagram_ChangesPackage_AndKeepsPlacements_AfterReopen()
        {
            string targetPackageGuid = _fixture.CreateScratchPackage("MoveTarget_" + Guid.NewGuid().ToString("N"));
            DiagramInfo diagram = _fixture.Repository.CreateDiagram(_packageGuid, "Overview", "Logical");
            ElementInfo element = _fixture.Repository.CreateElement(_packageGuid, "Class", "Customer", null);
            _fixture.Repository.AddElementToDiagram(diagram.Guid, element.Guid, 100, -100);

            _fixture.Repository.MoveDiagram(diagram.Guid, targetPackageGuid);
            _fixture.Repository.OpenProject(_fixture.DatabasePath);

            DiagramInfo movedDiagram = _fixture.Repository.GetDiagram(diagram.Guid);
            Assert.Equal(targetPackageGuid, movedDiagram.ParentPackageGuid);
            Assert.Single(movedDiagram.Objects);
            Assert.Equal(_packageGuid, _fixture.Repository.GetElement(element.Guid).ParentPackageGuid);
        }

        [Fact]
        public void CreateDiagram_HasRequestedNameAndType()
        {
            DiagramInfo diagram = _fixture.Repository.CreateDiagram(_packageGuid, "Overview", "Logical");

            Assert.Equal("Overview", diagram.Name);
            Assert.Equal("Logical", diagram.DiagramType);
            Assert.Equal(_packageGuid, diagram.ParentPackageGuid);
        }

        [Fact]
        public void AddElementToDiagram_PlacesElement_AndIsIdempotent()
        {
            DiagramInfo diagram = _fixture.Repository.CreateDiagram(_packageGuid, "Overview", "Logical");
            ElementInfo element = _fixture.Repository.CreateElement(_packageGuid, "Class", "Customer", null);

            _fixture.Repository.AddElementToDiagram(diagram.Guid, element.Guid, 100, 100);
            DiagramInfo updatedDiagram = _fixture.Repository.AddElementToDiagram(diagram.Guid, element.Guid, 200, 200);

            List<DiagramObjectInfo> placements = updatedDiagram.Objects.FindAll(diagramObject => diagramObject.ElementGuid == element.Guid);
            Assert.Single(placements);
        }

        [Fact]
        public void RemoveElementFromDiagram_RemovesPlacementButNotElement()
        {
            DiagramInfo diagram = _fixture.Repository.CreateDiagram(_packageGuid, "Overview", "Logical");
            ElementInfo element = _fixture.Repository.CreateElement(_packageGuid, "Class", "Customer", null);
            _fixture.Repository.AddElementToDiagram(diagram.Guid, element.Guid, null, null);

            DiagramInfo updatedDiagram = _fixture.Repository.RemoveElementFromDiagram(diagram.Guid, element.Guid);

            Assert.DoesNotContain(updatedDiagram.Objects, diagramObject => diagramObject.ElementGuid == element.Guid);

            ElementInfo reloadedElement = _fixture.Repository.GetElement(element.Guid);
            Assert.Equal(element.Guid, reloadedElement.Guid);
        }

        [Fact]
        public void FindElementUsages_ReturnsDiagramShowingElement()
        {
            DiagramInfo diagram = _fixture.Repository.CreateDiagram(_packageGuid, "Overview", "Logical");
            ElementInfo element = _fixture.Repository.CreateElement(_packageGuid, "Class", "Customer", null);
            _fixture.Repository.AddElementToDiagram(diagram.Guid, element.Guid, null, null);

            IReadOnlyList<ChildReference> usages = _fixture.Repository.FindElementUsages(element.Guid);

            Assert.Contains(usages, reference => reference.Guid == diagram.Guid);
        }

        [Fact]
        public void RenderDiagramImage_ReturnsNonEmptyImageBytes()
        {
            DiagramInfo diagram = _fixture.Repository.CreateDiagram(_packageGuid, "Overview", "Logical");
            ElementInfo element = _fixture.Repository.CreateElement(_packageGuid, "Class", "Customer", null);
            _fixture.Repository.AddElementToDiagram(diagram.Guid, element.Guid, null, null);

            byte[] imageBytes = _fixture.Repository.RenderDiagramImage(diagram.Guid);

            Assert.NotEmpty(imageBytes);
        }

        [Fact]
        public void DeleteDiagram_RemovesDiagram()
        {
            DiagramInfo diagram = _fixture.Repository.CreateDiagram(_packageGuid, "Temporary", "Logical");

            _fixture.Repository.DeleteDiagram(diagram.Guid);

            Assert.Throws<EaEntityNotFoundException>(() => _fixture.Repository.GetDiagram(diagram.Guid));
        }
    }
}
