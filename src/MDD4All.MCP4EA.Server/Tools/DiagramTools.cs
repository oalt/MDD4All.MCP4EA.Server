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
    public class DiagramTools
    {
        private readonly EaComRepository _repository;

        public DiagramTools(EaComRepository repository)
        {
            _repository = repository;
        }

        [McpServerTool(Name = "create_diagram", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
        [Description("Creates a new, empty diagram under the given parent package.")]
        public string CreateDiagram(
            [Description("GUID of the parent package.")] string parentPackageGuid,
            [Description("Name of the new diagram.")] string name,
            [Description("Diagram type, e.g. Sequence, UseCase, Activity, Component, Deployment, Statechart. For a Class diagram, EA's Automation API expects 'Logical', not 'Class'.")] string diagramType)
        {
            string result;

            try
            {
                DiagramInfo diagramInfo = _repository.CreateDiagram(parentPackageGuid, name, diagramType);
                result = JsonSerializer.Serialize(diagramInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "update_diagram", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Updates name, notes and/or stereotype of an existing diagram. Omitted fields are left unchanged. The diagram's type (e.g. Logical for Class diagrams, Sequence) cannot be changed after creation - that is a fixed property in Enterprise Architect's Automation API; create a new diagram of the desired type instead.")]
        public string UpdateDiagram(
            [Description("GUID of the diagram to update.")] string diagramGuid,
            [Description("New name, or omit to leave unchanged.")] string? name = null,
            [Description("New notes, or omit to leave unchanged.")] string? notes = null,
            [Description("New stereotype, or omit to leave unchanged.")] string? stereotype = null)
        {
            string result;

            try
            {
                DiagramInfo diagramInfo = _repository.UpdateDiagram(diagramGuid, name, notes, stereotype);
                result = JsonSerializer.Serialize(diagramInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "move_diagram", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Moves an existing diagram into another package. GUID, content and layout are preserved; the elements shown on it stay in their packages. The target cannot be a root package.")]
        public string MoveDiagram(
            [Description("GUID of the diagram to move.")] string diagramGuid,
            [Description("GUID of the target package.")] string targetPackageGuid)
        {
            string result;

            try
            {
                DiagramInfo diagramInfo = _repository.MoveDiagram(diagramGuid, targetPackageGuid);
                result = JsonSerializer.Serialize(diagramInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "delete_diagram", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
        [Description("Deletes a diagram. Only the view is removed; the elements and connectors that were shown on it remain in the model. This cannot be undone.")]
        public string DeleteDiagram([Description("GUID of the diagram to delete.")] string diagramGuid)
        {
            string result;

            try
            {
                _repository.DeleteDiagram(diagramGuid);
                result = $"Diagram '{diagramGuid}' was deleted.";
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "add_element_to_diagram", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Places an element on a diagram (creates a DiagramObject reference), optionally with position and size in one call. Only affects the view; the element itself is unchanged. Calling this again for an already placed element has no additional effect.")]
        public string AddElementToDiagram(
            [Description("GUID of the diagram.")] string diagramGuid,
            [Description("GUID of the element to place.")] string elementGuid,
            [Description("Optional horizontal position.")] double? left = null,
            [Description("Optional vertical position.")] double? top = null,
            [Description("Optional width; a newly placed element gets 90 if omitted while a position is given.")] double? width = null,
            [Description("Optional height; a newly placed element gets 70 if omitted while a position is given.")] double? height = null)
        {
            string result;

            try
            {
                DiagramInfo diagramInfo = _repository.AddElementToDiagram(diagramGuid, elementGuid, left, top, width, height);
                result = JsonSerializer.Serialize(diagramInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "remove_element_from_diagram", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Removes an element's placement from a diagram (removes the DiagramObject reference). Only affects the view; the element itself is not deleted from the model.")]
        public string RemoveElementFromDiagram(
            [Description("GUID of the diagram.")] string diagramGuid,
            [Description("GUID of the element to remove from the diagram.")] string elementGuid)
        {
            string result;

            try
            {
                DiagramInfo diagramInfo = _repository.RemoveElementFromDiagram(diagramGuid, elementGuid);
                result = JsonSerializer.Serialize(diagramInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "update_diagram_object", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Updates the position, size and/or display order of an element already placed on a diagram (its DiagramObject), without removing and re-adding it. The element must already be on the diagram - use add_element_to_diagram first if not. Omitted fields are left unchanged.")]
        public string UpdateDiagramObject(
            [Description("GUID of the diagram.")] string diagramGuid,
            [Description("GUID of the element whose placement is being updated.")] string elementGuid,
            [Description("New horizontal position, or omit to leave unchanged.")] double? left = null,
            [Description("New vertical position, or omit to leave unchanged.")] double? top = null,
            [Description("New width, or omit to leave unchanged.")] double? width = null,
            [Description("New height, or omit to leave unchanged.")] double? height = null,
            [Description("New display/tab order among the diagram's other elements, or omit to leave unchanged.")] int? sequence = null)
        {
            string result;

            try
            {
                DiagramInfo diagramInfo = _repository.UpdateDiagramObject(diagramGuid, elementGuid, left, top, width, height, sequence);
                result = JsonSerializer.Serialize(diagramInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "create_diagram_link", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Explicitly shows an existing connector on a diagram (creates a DiagramLink reference), instead of relying on EA to link it automatically once both the connector's source and target elements are placed there. Only affects the view; the connector itself is unchanged. Calling this again for an already shown connector has no additional effect.")]
        public string CreateDiagramLink(
            [Description("GUID of the diagram.")] string diagramGuid,
            [Description("GUID of the connector to show.")] string connectorGuid)
        {
            string result;

            try
            {
                DiagramInfo diagramInfo = _repository.CreateDiagramLink(diagramGuid, connectorGuid);
                result = JsonSerializer.Serialize(diagramInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "update_diagram_link", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Updates how an existing connector is shown on a diagram (its DiagramLink), without removing and re-adding it. The connector must already be shown on the diagram - use create_diagram_link first if not (EA also creates the DiagramLink automatically once both the connector's source and target elements are placed on the diagram). Omitted fields are left unchanged.")]
        public string UpdateDiagramLink(
            [Description("GUID of the diagram.")] string diagramGuid,
            [Description("GUID of the connector whose diagram appearance is being updated.")] string connectorGuid,
            [Description("Whether to hide the connector on this diagram, or omit to leave unchanged.")] bool? hidden = null,
            [Description("New path (custom bend points), or omit to leave unchanged.")] string? path = null,
            [Description("New geometry string, or omit to leave unchanged.")] string? geometry = null,
            [Description("New style string, or omit to leave unchanged.")] string? style = null,
            [Description("New instance ID, or omit to leave unchanged.")] int? instanceId = null)
        {
            string result;

            try
            {
                DiagramInfo diagramInfo = _repository.UpdateDiagramLink(diagramGuid, connectorGuid, hidden, path, geometry, style, instanceId);
                result = JsonSerializer.Serialize(diagramInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }
    }
}
