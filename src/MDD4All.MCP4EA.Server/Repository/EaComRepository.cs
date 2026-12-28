using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MDD4All.MCP4EA.DataModels.Contracts;
using MDD4All.MCP4EA.DataModels.Contracts.Mapping;
using MDD4All.MCP4EA.DataModels.Contracts.Requests;

namespace MDD4All.MCP4EA.Server.Repository
{
    // Thin HTTP proxy to MDD4All.MCP4EA.EaServer, the separate process that actually talks to
    // Enterprise Architect's COM automation interface. This class keeps the exact same public
    // method surface the previous, directly-COM-backed EaComRepository had, so Tools/*.cs and
    // Resources/ModelResources.cs did not need to change at all - only this implementation did.
    // This class only ever communicates with the EA server over HTTP, never touches EA's COM API
    // directly. Starting a missing EA server is up to the message handler passed in.
    public class EaComRepository
    {
        // Kept identical to the EaServer-side JsonOptions (see Program.cs there) so both sides
        // of the HTTP boundary agree on the wire format: enums as readable names instead of
        // numbers, and null properties omitted instead of serialized as "null". Also reused by
        // Tools/*.cs and Resources/ModelResources.cs for the final MCP-facing JSON, so enum
        // fields (e.g. ChildReference.Kind) come out as readable text there too instead of the
        // default numeric serialization.
        internal static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly HttpClient _httpClient;

        public EaComRepository(string eaServerUrl,
                               HttpMessageHandler messageHandler)
        {
            _httpClient = new HttpClient(messageHandler) { BaseAddress = new Uri(eaServerUrl) };
        }

        public void OpenProject(string projectSource, string? username = null, string? password = null)
        {
            OpenProjectRequest request = new OpenProjectRequest { ProjectSource = projectSource, Username = username, Password = password };

            PostVoid("/api/projects/open", request);
        }

        public void CloseProject()
        {
            PostVoid("/api/projects/close", new { });
        }

        public IReadOnlyList<string> ListAvailableProjects(string directory)
        {
            List<string> result = GetJson<List<string>>($"/api/projects?directory={Uri.EscapeDataString(directory)}");

            return result;
        }

        public IReadOnlyList<ChildReference> GetRootPackages()
        {
            List<ChildReference> result = GetJson<List<ChildReference>>("/api/packages/root");

            return result;
        }

        public PackageInfo GetPackage(string packageGuid)
        {
            PackageInfo result = GetJson<PackageInfo>($"/api/packages/{Uri.EscapeDataString(packageGuid)}");

            return result;
        }

        public ElementInfo GetElement(string elementGuid)
        {
            ElementInfo result = GetJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}");

            return result;
        }

        public DiagramInfo GetDiagram(string diagramGuid)
        {
            DiagramInfo result = GetJson<DiagramInfo>($"/api/diagrams/{Uri.EscapeDataString(diagramGuid)}");

            return result;
        }

        public ConnectorInfo GetConnector(string connectorGuid)
        {
            ConnectorInfo result = GetJson<ConnectorInfo>($"/api/connectors/{Uri.EscapeDataString(connectorGuid)}");

            return result;
        }

        public byte[] RenderDiagramImage(string diagramGuid)
        {
            byte[] result = GetBytes($"/api/diagrams/{Uri.EscapeDataString(diagramGuid)}/image");

            return result;
        }

        public PackageTreeNode GetPackageTree(string packageGuid, int maxDepth, bool includeElements, bool includeDiagrams, bool includeConnectors)
        {
            string path = $"/api/packages/{Uri.EscapeDataString(packageGuid)}/tree?maxDepth={maxDepth}&includeElements={includeElements}&includeDiagrams={includeDiagrams}&includeConnectors={includeConnectors}";
            PackageTreeNode result = GetJson<PackageTreeNode>(path);

            return result;
        }

        public IReadOnlyList<SearchResultItem> SearchElements(string query, string? type, string? scopePackageGuid)
        {
            string path = $"/api/search?query={Uri.EscapeDataString(query)}";

            if (type is not null)
            {
                path += $"&type={Uri.EscapeDataString(type)}";
            }

            if (scopePackageGuid is not null)
            {
                path += $"&scopePackageGuid={Uri.EscapeDataString(scopePackageGuid)}";
            }

            List<SearchResultItem> result = GetJson<List<SearchResultItem>>(path);

            return result;
        }

        public IReadOnlyList<ChildReference> FindElementUsages(string elementGuid)
        {
            List<ChildReference> result = GetJson<List<ChildReference>>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/usages");

            return result;
        }

        public PackageInfo CreatePackage(string parentPackageGuid, string name)
        {
            CreatePackageRequest request = new CreatePackageRequest { ParentPackageGuid = parentPackageGuid, Name = name };
            PackageInfo result = PostJson<PackageInfo>("/api/packages", request);

            return result;
        }

        public PackageInfo UpdatePackage(string packageGuid, string? name, string? notes, string? stereotype)
        {
            UpdatePackageRequest request = new UpdatePackageRequest { Name = name, Notes = notes, Stereotype = stereotype };
            PackageInfo result = PutJson<PackageInfo>($"/api/packages/{Uri.EscapeDataString(packageGuid)}", request);

            return result;
        }

        public PackageInfo MovePackage(string packageGuid, string targetPackageGuid)
        {
            MoveToPackageRequest request = new MoveToPackageRequest { TargetPackageGuid = targetPackageGuid };
            PackageInfo result = PutJson<PackageInfo>($"/api/packages/{Uri.EscapeDataString(packageGuid)}/package", request);

            return result;
        }

        public void DeletePackage(string packageGuid)
        {
            DeleteVoid($"/api/packages/{Uri.EscapeDataString(packageGuid)}");
        }

        public ElementInfo CreateElement(string parentGuid, string type, string name, string? stereotype, int? subType = null)
        {
            CreateElementRequest request = new CreateElementRequest { ParentGuid = parentGuid, Type = type, Name = name, Stereotype = stereotype, SubType = subType };
            ElementInfo result = PostJson<ElementInfo>("/api/elements", request);

            return result;
        }

        public ElementInfo UpdateElement(string elementGuid, string? name, string? stereotype, string? notes, int? classifierId, int? parentId, int? subType = null)
        {
            UpdateElementRequest request = new UpdateElementRequest { Name = name, Stereotype = stereotype, Notes = notes, ClassifierId = classifierId, ParentId = parentId, SubType = subType };
            ElementInfo result = PutJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}", request);

            return result;
        }

        public ElementInfo MoveElement(string elementGuid, string targetPackageGuid)
        {
            MoveToPackageRequest request = new MoveToPackageRequest { TargetPackageGuid = targetPackageGuid };
            ElementInfo result = PutJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/package", request);

            return result;
        }

        public void DeleteElement(string elementGuid)
        {
            DeleteVoid($"/api/elements/{Uri.EscapeDataString(elementGuid)}");
        }

        public ElementInfo AddAttribute(string elementGuid, string name, string type)
        {
            AddAttributeRequest request = new AddAttributeRequest { Name = name, Type = type };
            ElementInfo result = PostJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/attributes", request);

            return result;
        }

        public ElementInfo AddEmbeddedElement(string elementGuid, string name, string type)
        {
            AddEmbeddedElementRequest request = new AddEmbeddedElementRequest { Name = name, Type = type };
            ElementInfo result = PostJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/embedded-elements", request);

            return result;
        }

        public ElementInfo AddOperation(string elementGuid, string name, string? returnType, IReadOnlyList<OperationParameterInfo>? parameters)
        {
            AddOperationRequest request = new AddOperationRequest
            {
                Name = name,
                ReturnType = returnType,
                Parameters = parameters is null ? null : new List<OperationParameterInfo>(parameters)
            };
            ElementInfo result = PostJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/operations", request);

            return result;
        }

        public ElementInfo SetTaggedValue(string elementGuid, string tag, string value)
        {
            SetTaggedValueRequest request = new SetTaggedValueRequest { Tag = tag, Value = value };
            ElementInfo result = PostJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/tagged-values", request);

            return result;
        }

        public ElementInfo DeleteTaggedValue(string elementGuid, string tag)
        {
            ElementInfo result = DeleteJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/tagged-values/{Uri.EscapeDataString(tag)}");

            return result;
        }

        public ElementInfo SetRunStateValue(string elementGuid, string variableName, string value, string operation)
        {
            SetRunStateValueRequest request = new SetRunStateValueRequest { Variable = variableName, Value = value, Operator = operation };
            ElementInfo result = PostJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/run-state", request);

            return result;
        }

        public ElementInfo DeleteRunStateValue(string elementGuid, string variableName)
        {
            ElementInfo result = DeleteJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/run-state/{Uri.EscapeDataString(variableName)}");

            return result;
        }

        public ElementInfo UpdateAttribute(
            string elementGuid,
            string attributeGuid,
            string? name,
            string? type,
            string? stereotype,
            int? classifierId,
            string? visibility,
            bool? isStatic,
            string? lowerBound,
            string? upperBound,
            bool? isCollection,
            int? pos,
            string? defaultValue)
        {
            UpdateAttributeRequest request = new UpdateAttributeRequest
            {
                Name = name,
                Type = type,
                Stereotype = stereotype,
                ClassifierId = classifierId,
                Visibility = visibility,
                IsStatic = isStatic,
                LowerBound = lowerBound,
                UpperBound = upperBound,
                IsCollection = isCollection,
                Pos = pos,
                Default = defaultValue
            };
            ElementInfo result = PutJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/attributes/{Uri.EscapeDataString(attributeGuid)}", request);

            return result;
        }

        public ElementInfo DeleteAttribute(string elementGuid, string attributeGuid)
        {
            ElementInfo result = DeleteJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/attributes/{Uri.EscapeDataString(attributeGuid)}");

            return result;
        }

        public ElementInfo UpdateOperation(string elementGuid, string operationGuid, string? name, string? returnType, string? stereotype, string? classifierId, IReadOnlyList<OperationParameterInfo>? parameters)
        {
            UpdateOperationRequest request = new UpdateOperationRequest
            {
                Name = name,
                ReturnType = returnType,
                Stereotype = stereotype,
                ClassifierId = classifierId,
                Parameters = parameters is null ? null : new List<OperationParameterInfo>(parameters)
            };
            ElementInfo result = PutJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/operations/{Uri.EscapeDataString(operationGuid)}", request);

            return result;
        }

        public ElementInfo DeleteOperation(string elementGuid, string operationGuid)
        {
            ElementInfo result = DeleteJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/operations/{Uri.EscapeDataString(operationGuid)}");

            return result;
        }

        public ElementInfo AddParameter(string elementGuid, string operationGuid, string name, string type, string? classifierId, string? notes, int? position)
        {
            AddParameterRequest request = new AddParameterRequest { Name = name, Type = type, ClassifierId = classifierId, Notes = notes, Position = position };
            ElementInfo result = PostJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/operations/{Uri.EscapeDataString(operationGuid)}/parameters", request);

            return result;
        }

        public ElementInfo UpdateParameter(string elementGuid, string operationGuid, string parameterGuid, string? name, string? type, string? classifierId, string? notes, int? position)
        {
            UpdateParameterRequest request = new UpdateParameterRequest { Name = name, Type = type, ClassifierId = classifierId, Notes = notes, Position = position };
            ElementInfo result = PutJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/operations/{Uri.EscapeDataString(operationGuid)}/parameters/{Uri.EscapeDataString(parameterGuid)}", request);

            return result;
        }

        public ElementInfo DeleteParameter(string elementGuid, string operationGuid, string parameterGuid)
        {
            ElementInfo result = DeleteJson<ElementInfo>($"/api/elements/{Uri.EscapeDataString(elementGuid)}/operations/{Uri.EscapeDataString(operationGuid)}/parameters/{Uri.EscapeDataString(parameterGuid)}");

            return result;
        }

        public DiagramInfo CreateDiagram(string parentPackageGuid, string name, string diagramType)
        {
            CreateDiagramRequest request = new CreateDiagramRequest { ParentPackageGuid = parentPackageGuid, Name = name, DiagramType = diagramType };
            DiagramInfo result = PostJson<DiagramInfo>("/api/diagrams", request);

            return result;
        }

        public DiagramInfo UpdateDiagram(string diagramGuid, string? name, string? notes, string? stereotype, string? styleEx = null)
        {
            UpdateDiagramRequest request = new UpdateDiagramRequest { Name = name, Notes = notes, Stereotype = stereotype, StyleEx = styleEx };
            DiagramInfo result = PutJson<DiagramInfo>($"/api/diagrams/{Uri.EscapeDataString(diagramGuid)}", request);

            return result;
        }

        public DiagramInfo MoveDiagram(string diagramGuid, string targetPackageGuid)
        {
            MoveToPackageRequest request = new MoveToPackageRequest { TargetPackageGuid = targetPackageGuid };
            DiagramInfo result = PutJson<DiagramInfo>($"/api/diagrams/{Uri.EscapeDataString(diagramGuid)}/package", request);

            return result;
        }

        public void DeleteDiagram(string diagramGuid)
        {
            DeleteVoid($"/api/diagrams/{Uri.EscapeDataString(diagramGuid)}");
        }

        public ConnectorInfo CreateConnector(string sourceElementGuid, string targetElementGuid, string type, string? name)
        {
            CreateConnectorRequest request = new CreateConnectorRequest { SourceElementGuid = sourceElementGuid, TargetElementGuid = targetElementGuid, Type = type, Name = name };
            ConnectorInfo result = PostJson<ConnectorInfo>("/api/connectors", request);

            return result;
        }

        public ConnectorInfo UpdateConnector(string connectorGuid, string? type, string? name, string? stereotype, string? direction)
        {
            UpdateConnectorRequest request = new UpdateConnectorRequest { Type = type, Name = name, Stereotype = stereotype, Direction = direction };
            ConnectorInfo result = PutJson<ConnectorInfo>($"/api/connectors/{Uri.EscapeDataString(connectorGuid)}", request);

            return result;
        }

        public ConnectorInfo SetConnectorTaggedValue(string connectorGuid, string tag, string value, string? notes)
        {
            SetConnectorTaggedValueRequest request = new SetConnectorTaggedValueRequest { Tag = tag, Value = value, Notes = notes };
            ConnectorInfo result = PostJson<ConnectorInfo>($"/api/connectors/{Uri.EscapeDataString(connectorGuid)}/tagged-values", request);

            return result;
        }

        public ConnectorInfo DeleteConnectorTaggedValue(string connectorGuid, string tag)
        {
            ConnectorInfo result = DeleteJson<ConnectorInfo>($"/api/connectors/{Uri.EscapeDataString(connectorGuid)}/tagged-values/{Uri.EscapeDataString(tag)}");

            return result;
        }

        public ConnectorEndInfo UpdateConnectorEnd(string connectorGuid, string end, string? role, int? aggregation, string? cardinality, string? visibility, string? navigable)
        {
            UpdateConnectorEndRequest request = new UpdateConnectorEndRequest { Role = role, Aggregation = aggregation, Cardinality = cardinality, Visibility = visibility, Navigable = navigable };
            ConnectorEndInfo result = PutJson<ConnectorEndInfo>($"/api/connectors/{Uri.EscapeDataString(connectorGuid)}/ends/{Uri.EscapeDataString(end)}", request);

            return result;
        }

        public void DeleteConnector(string connectorGuid)
        {
            DeleteVoid($"/api/connectors/{Uri.EscapeDataString(connectorGuid)}");
        }

        public DiagramInfo AddElementToDiagram(string diagramGuid, string elementGuid, double? left, double? top, double? width = null, double? height = null)
        {
            AddElementToDiagramRequest request = new AddElementToDiagramRequest { ElementGuid = elementGuid, Left = left, Top = top, Width = width, Height = height };
            DiagramInfo result = PostJson<DiagramInfo>($"/api/diagrams/{Uri.EscapeDataString(diagramGuid)}/objects", request);

            return result;
        }

        public DiagramInfo RemoveElementFromDiagram(string diagramGuid, string elementGuid)
        {
            DiagramInfo result = DeleteJson<DiagramInfo>($"/api/diagrams/{Uri.EscapeDataString(diagramGuid)}/objects/{Uri.EscapeDataString(elementGuid)}");

            return result;
        }

        public DiagramInfo UpdateDiagramObject(string diagramGuid, string elementGuid, double? left, double? top, double? width, double? height, int? sequence, int? labelOffsetX = null, int? labelOffsetY = null, int? labelWidth = null, int? labelHeight = null)
        {
            UpdateDiagramObjectRequest request = new UpdateDiagramObjectRequest { Left = left, Top = top, Width = width, Height = height, Sequence = sequence, LabelOffsetX = labelOffsetX, LabelOffsetY = labelOffsetY, LabelWidth = labelWidth, LabelHeight = labelHeight };
            DiagramInfo result = PutJson<DiagramInfo>($"/api/diagrams/{Uri.EscapeDataString(diagramGuid)}/objects/{Uri.EscapeDataString(elementGuid)}", request);

            return result;
        }

        public DiagramInfo CreateDiagramLink(string diagramGuid, string connectorGuid)
        {
            CreateDiagramLinkRequest request = new CreateDiagramLinkRequest { ConnectorGuid = connectorGuid };
            DiagramInfo result = PostJson<DiagramInfo>($"/api/diagrams/{Uri.EscapeDataString(diagramGuid)}/links", request);

            return result;
        }

        public DiagramInfo UpdateDiagramLink(string diagramGuid, string connectorGuid, bool? hidden, string? path, string? geometry, string? style, int? instanceId, string? lineColor = null, int? lineWidth = null)
        {
            UpdateDiagramLinkRequest request = new UpdateDiagramLinkRequest { Hidden = hidden, Path = path, Geometry = geometry, Style = style, InstanceId = instanceId, LineColor = lineColor, LineWidth = lineWidth };
            DiagramInfo result = PutJson<DiagramInfo>($"/api/diagrams/{Uri.EscapeDataString(diagramGuid)}/links/{Uri.EscapeDataString(connectorGuid)}", request);

            return result;
        }

        private T GetJson<T>(string path)
        {
            T result;

            HttpResponseMessage response = _httpClient.GetAsync(path).GetAwaiter().GetResult();
            EnsureSuccess(response);
            result = ReadJson<T>(response);

            return result;
        }

        private T PostJson<T>(string path, object body)
        {
            T result;

            HttpResponseMessage response = _httpClient.PostAsJsonAsync(path, body, SerializerOptions).GetAwaiter().GetResult();
            EnsureSuccess(response);
            result = ReadJson<T>(response);

            return result;
        }

        private void PostVoid(string path, object body)
        {
            HttpResponseMessage response = _httpClient.PostAsJsonAsync(path, body, SerializerOptions).GetAwaiter().GetResult();
            EnsureSuccess(response);
        }

        private T PutJson<T>(string path, object body)
        {
            T result;

            HttpResponseMessage response = _httpClient.PutAsJsonAsync(path, body, SerializerOptions).GetAwaiter().GetResult();
            EnsureSuccess(response);
            result = ReadJson<T>(response);

            return result;
        }

        private void DeleteVoid(string path)
        {
            HttpResponseMessage response = _httpClient.DeleteAsync(path).GetAwaiter().GetResult();
            EnsureSuccess(response);
        }

        private T DeleteJson<T>(string path)
        {
            T result;

            HttpResponseMessage response = _httpClient.DeleteAsync(path).GetAwaiter().GetResult();
            EnsureSuccess(response);
            result = ReadJson<T>(response);

            return result;
        }

        private byte[] GetBytes(string path)
        {
            byte[] result;

            HttpResponseMessage response = _httpClient.GetAsync(path).GetAwaiter().GetResult();
            EnsureSuccess(response);
            result = response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();

            return result;
        }

        private T ReadJson<T>(HttpResponseMessage response)
        {
            T result;

            string content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            T? deserialized = JsonSerializer.Deserialize<T>(content, SerializerOptions);
            result = deserialized!;

            return result;
        }

        // Maps a non-success EA-server response to the same exception types the old, directly
        // COM-backed EaComRepository used to throw, so the unchanged catch blocks in Tools/*.cs
        // still produce sensible McpExceptions.
        private void EnsureSuccess(HttpResponseMessage response)
        {
            if (!response.IsSuccessStatusCode)
            {
                string errorMessage = ReadErrorMessage(response);

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    throw new EaEntityNotFoundException(errorMessage);
                }

                throw new InvalidOperationException(errorMessage);
            }
        }

        private string ReadErrorMessage(HttpResponseMessage response)
        {
            string result;

            string content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

            try
            {
                JsonDocument document = JsonDocument.Parse(content);
                JsonElement messageElement;

                if (document.RootElement.TryGetProperty("message", out messageElement))
                {
                    result = messageElement.GetString() ?? content;
                }
                else
                {
                    result = content;
                }
            }
            catch (JsonException)
            {
                result = content;
            }

            return result;
        }
    }
}
