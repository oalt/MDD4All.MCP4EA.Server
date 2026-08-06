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
                result = JsonSerializer.Serialize(connectorInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "update_connector", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Updates type, name, stereotype and/or direction of an existing connector in place, without deleting and recreating it (which would drop its diagram placements). Omitted fields are left unchanged. For type \"Composition\" vs \"Aggregation\": EA stores both as Type=Aggregation, distinguished only by which end has the filled/hollow diamond; passing \"Composition\" here sets that marker on the connector's target (Supplier) end - the containing/whole element, per the create_connector convention where source is the contained/part element. To change a connector end's own properties (e.g. its Role), use update_connector_end instead.")]
        public string UpdateConnector(
            [Description("GUID of the connector to update.")] string connectorGuid,
            [Description("New connector type, e.g. Association, Aggregation, Composition, Generalization, Dependency, Realization, or omit to leave unchanged.")] string? type = null,
            [Description("New name, or omit to leave unchanged.")] string? name = null,
            [Description("New stereotype, or omit to leave unchanged.")] string? stereotype = null,
            [Description("New direction, e.g. \"Source -> Destination\", \"Destination -> Source\", \"Bi-Directional\", \"Unspecified\", or omit to leave unchanged.")] string? direction = null)
        {
            string result;

            try
            {
                ConnectorInfo connectorInfo = _repository.UpdateConnector(connectorGuid, type, name, stereotype, direction);
                result = JsonSerializer.Serialize(connectorInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "update_connector_end", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Updates properties of one end (Source or Target) of an existing connector, as opposed to update_connector which only covers properties of the connector itself. \"Source\" is the connector's Client end (per the create_connector convention, the contained/part element), \"Target\" is its Supplier end (the containing/whole element). Omitted fields are left unchanged. Role is e.g. for UML-correct ownership connectors where a property name belongs on the role of the end being navigated to rather than on the connector's own Name. Aggregation is 0 = None, 1 = Shared (hollow diamond), 2 = Composite (filled diamond) - update_connector's type=\"Composition\" already sets this on the Target end, so only use it directly for finer control.")]
        public string UpdateConnectorEnd(
            [Description("GUID of the connector whose end is being updated.")] string connectorGuid,
            [Description("Which end to update: \"Source\" or \"Target\".")] string end,
            [Description("New role for that end, or omit to leave unchanged.")] string? role = null,
            [Description("New aggregation kind for that end: 0 = None, 1 = Shared, 2 = Composite, or omit to leave unchanged.")] int? aggregation = null,
            [Description("New cardinality for that end, e.g. \"1\", \"0..*\", or omit to leave unchanged.")] string? cardinality = null,
            [Description("New visibility for that end, e.g. \"Public\", \"Private\", or omit to leave unchanged.")] string? visibility = null)
        {
            string result;

            try
            {
                ConnectorEndInfo connectorEndInfo = _repository.UpdateConnectorEnd(connectorGuid, end, role, aggregation, cardinality, visibility);
                result = JsonSerializer.Serialize(connectorEndInfo, EaComRepository.SerializerOptions);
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
