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
                result = JsonSerializer.Serialize(diagramInfo);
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
                result = JsonSerializer.Serialize(diagramInfo);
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
                result = JsonSerializer.Serialize(diagramInfo);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }
    }
}
