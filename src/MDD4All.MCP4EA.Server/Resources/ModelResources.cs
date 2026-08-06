using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text.Json;
using MDD4All.MCP4EA.DataModels.Contracts.Mapping;
using MDD4All.MCP4EA.Server.Repository;
using Microsoft.Extensions.AI;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace MDD4All.MCP4EA.Server.Resources
{
    // Read-only, addressable view of the EA model tree (packages, elements,
    // diagrams, connectors). Every method here only reads through
    // EaComRepository; anything that changes the model belongs in Tools instead.
    [McpServerResourceType]
    public class ModelResources
    {
        private readonly EaComRepository _repository;

        public ModelResources(EaComRepository repository)
        {
            _repository = repository;
        }

        [McpServerResource(UriTemplate = "ea://model", Name = "model", MimeType = "application/json")]
        [Description("Lists the root packages of the EA model. Entry point for navigating the package tree.")]
        public string GetModel()
        {
            string result;

            IReadOnlyList<ChildReference> rootPackages = _repository.GetRootPackages();
            result = JsonSerializer.Serialize(rootPackages, EaComRepository.SerializerOptions);

            return result;
        }

        [McpServerResource(UriTemplate = "ea://package/{guid}", Name = "package", MimeType = "application/json")]
        [Description("Package metadata plus its direct sub-packages, elements and diagrams.")]
        public string GetPackage(string guid)
        {
            string result;

            try
            {
                PackageInfo packageInfo = _repository.GetPackage(guid);
                result = JsonSerializer.Serialize(packageInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerResource(UriTemplate = "ea://element/{guid}", Name = "element", MimeType = "application/json")]
        [Description("Element details: type, attributes, operations, tagged values, connectors and the diagrams it is shown on.")]
        public string GetElement(string guid)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.GetElement(guid);
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerResource(UriTemplate = "ea://diagram/{guid}", Name = "diagram", MimeType = "application/json")]
        [Description("Diagram metadata plus the elements and connectors referenced on it (DiagramObjects/DiagramLinks).")]
        public string GetDiagram(string guid)
        {
            string result;

            try
            {
                DiagramInfo diagramInfo = _repository.GetDiagram(guid);
                result = JsonSerializer.Serialize(diagramInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerResource(UriTemplate = "ea://diagram/{guid}/image", Name = "diagram-image", MimeType = "image/png")]
        [Description("Rendered image of the diagram, useful to visually verify changes made through tools.")]
        public DataContent GetDiagramImage(string guid)
        {
            DataContent result;

            try
            {
                byte[] imageBytes = _repository.RenderDiagramImage(guid);
                result = new DataContent(imageBytes, "image/png");
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerResource(UriTemplate = "ea://connector/{guid}", Name = "connector", MimeType = "application/json")]
        [Description("Connector (relationship) details: type, source/target element, and the diagrams it is shown on, if any.")]
        public string GetConnector(string guid)
        {
            string result;

            try
            {
                ConnectorInfo connectorInfo = _repository.GetConnector(guid);
                result = JsonSerializer.Serialize(connectorInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }
    }
}
