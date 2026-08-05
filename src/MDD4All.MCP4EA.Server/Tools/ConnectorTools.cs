using System;
using System.ComponentModel;
using System.Text.Json;
using MDD4All.MCP4EA.DataModels.Contracts.Mapping;
using MDD4All.MCP4EA.Server.Repository;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace MDD4All.MCP4EA.Server.Tools
{
    [McpServerToolType]
    public class ConnectorTools
    {
        private readonly EaComRepository _repository;

        public ConnectorTools(EaComRepository repository)
        {
            _repository = repository;
        }

        [McpServerTool(Name = "create_connector", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
        [Description("Creates a connector (relationship) between two elements, e.g. Association, Generalization, Dependency or Realization. The connector exists in the model independently of any diagram.")]
        public string CreateConnector(
            [Description("GUID of the source element.")] string sourceElementGuid,
            [Description("GUID of the target element.")] string targetElementGuid,
            [Description("Connector type, e.g. Association, Generalization, Dependency, Realization.")] string type,
            [Description("Optional connector name, e.g. a role or label.")] string? name = null)
        {
            string result;

            try
            {
                ConnectorInfo connectorInfo = _repository.CreateConnector(sourceElementGuid, targetElementGuid, type, name);
                result = JsonSerializer.Serialize(connectorInfo);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "delete_connector", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
        [Description("Deletes a connector from the model, including its placements on any diagrams. This cannot be undone.")]
        public string DeleteConnector([Description("GUID of the connector to delete.")] string connectorGuid)
        {
            string result;

            try
            {
                _repository.DeleteConnector(connectorGuid);
                result = $"Connector '{connectorGuid}' was deleted.";
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }
    }
}
