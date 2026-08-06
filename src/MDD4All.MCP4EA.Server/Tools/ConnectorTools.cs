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

        [McpServerTool(Name = "update_connector", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Updates type, name and/or source role of an existing connector in place, without deleting and recreating it (which would drop its diagram placements). Omitted fields are left unchanged. For type \"Composition\" vs \"Aggregation\": EA stores both as Type=Aggregation, distinguished only by which end has the filled/hollow diamond; passing \"Composition\" here sets that marker on the connector's target (Supplier) end - the containing/whole element, per the create_connector convention where source is the contained/part element. sourceRole sets the Role of the connector's source (Client) end, e.g. for UML-correct ownership connectors where a property name belongs on the source-end role rather than on the connector's own Name.")]
        public string UpdateConnector(
            [Description("GUID of the connector to update.")] string connectorGuid,
            [Description("New connector type, e.g. Association, Aggregation, Composition, Generalization, Dependency, Realization, or omit to leave unchanged.")] string? type = null,
            [Description("New name, or omit to leave unchanged.")] string? name = null,
            [Description("New role for the connector's source (Client) end, or omit to leave unchanged.")] string? sourceRole = null)
        {
            string result;

            try
            {
                ConnectorInfo connectorInfo = _repository.UpdateConnector(connectorGuid, type, name, sourceRole);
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
