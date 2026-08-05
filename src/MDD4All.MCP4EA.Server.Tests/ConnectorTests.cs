using System;
using MDD4All.MCP4EA.DataModels.Contracts;
using MDD4All.MCP4EA.DataModels.Contracts.Mapping;
using MDD4All.MCP4EA.EaServer.Repository;
using Xunit;

namespace MDD4All.MCP4EA.Server.Tests
{
    [Collection(EaProjectCollection.Name)]
    public class ConnectorTests
    {
        private readonly EaProjectFixture _fixture;

        private readonly string _packageGuid;

        public ConnectorTests(EaProjectFixture fixture)
        {
            _fixture = fixture;
            _packageGuid = fixture.CreateScratchPackage("ConnectorTests_" + Guid.NewGuid().ToString("N"));
        }

        [Fact]
        public void CreateConnector_LinksSourceAndTargetElements()
        {
            ElementInfo sourceElement = _fixture.Repository.CreateElement(_packageGuid, "Class", "Order", null);
            ElementInfo targetElement = _fixture.Repository.CreateElement(_packageGuid, "Class", "Customer", null);

            ConnectorInfo connector = _fixture.Repository.CreateConnector(sourceElement.Guid, targetElement.Guid, "Association", "places");

            Assert.Equal("Association", connector.Type);
            Assert.Equal("places", connector.Name);
            Assert.Equal(sourceElement.Guid, connector.SourceElementGuid);
            Assert.Equal(targetElement.Guid, connector.TargetElementGuid);

            ElementInfo reloadedSourceElement = _fixture.Repository.GetElement(sourceElement.Guid);
            Assert.Contains(reloadedSourceElement.Connectors, reference => reference.Guid == connector.Guid);
        }

        [Fact]
        public void DeleteConnector_RemovesConnectorFromModel()
        {
            ElementInfo sourceElement = _fixture.Repository.CreateElement(_packageGuid, "Class", "Order", null);
            ElementInfo targetElement = _fixture.Repository.CreateElement(_packageGuid, "Class", "Customer", null);
            ConnectorInfo connector = _fixture.Repository.CreateConnector(sourceElement.Guid, targetElement.Guid, "Association", null);

            _fixture.Repository.DeleteConnector(connector.Guid);

            Assert.Throws<EaEntityNotFoundException>(() => _fixture.Repository.GetConnector(connector.Guid));
        }
    }
}
