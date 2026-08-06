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
            [Description("Diagram type, e.g. Class, Sequence, UseCase.")] string diagramType)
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
        [Description("Updates name and/or notes of an existing diagram. Omitted fields are left unchanged.")]
        public string UpdateDiagram(
            [Description("GUID of the diagram to update.")] string diagramGuid,
            [Description("New name, or omit to leave unchanged.")] string? name = null,
            [Description("New notes, or omit to leave unchanged.")] string? notes = null)
        {
            string result;

            try
            {
                DiagramInfo diagramInfo = _repository.UpdateDiagram(diagramGuid, name, notes);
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
        [Description("Places an element on a diagram (creates a DiagramObject reference). Only affects the view; the element itself is unchanged. Calling this again for an already placed element has no additional effect.")]
        public string AddElementToDiagram(
            [Description("GUID of the diagram.")] string diagramGuid,
            [Description("GUID of the element to place.")] string elementGuid,
            [Description("Optional horizontal position.")] double? left = null,
            [Description("Optional vertical position.")] double? top = null)
        {
            string result;

            try
            {
                DiagramInfo diagramInfo = _repository.AddElementToDiagram(diagramGuid, elementGuid, left, top);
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
        [Description("Updates the position and/or size of an element already placed on a diagram (its DiagramObject), without removing and re-adding it. The element must already be on the diagram - use add_element_to_diagram first if not. Omitted fields are left unchanged.")]
        public string UpdateDiagramObject(
            [Description("GUID of the diagram.")] string diagramGuid,
            [Description("GUID of the element whose placement is being updated.")] string elementGuid,
            [Description("New horizontal position, or omit to leave unchanged.")] double? left = null,
            [Description("New vertical position, or omit to leave unchanged.")] double? top = null,
            [Description("New width, or omit to leave unchanged.")] double? width = null,
            [Description("New height, or omit to leave unchanged.")] double? height = null)
        {
            string result;

            try
            {
                DiagramInfo diagramInfo = _repository.UpdateDiagramObject(diagramGuid, elementGuid, left, top, width, height);
                result = JsonSerializer.Serialize(diagramInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "update_diagram_link", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Updates how an existing connector is shown on a diagram (its DiagramLink), without removing and re-adding it. EA creates the DiagramLink automatically once both the connector's source and target elements are placed on the diagram; this only changes its appearance there. Omitted fields are left unchanged.")]
        public string UpdateDiagramLink(
            [Description("GUID of the diagram.")] string diagramGuid,
            [Description("GUID of the connector whose diagram appearance is being updated.")] string connectorGuid,
            [Description("Whether to hide the connector on this diagram, or omit to leave unchanged.")] bool? hidden = null)
        {
            string result;

            try
            {
                DiagramInfo diagramInfo = _repository.UpdateDiagramLink(diagramGuid, connectorGuid, hidden);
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
