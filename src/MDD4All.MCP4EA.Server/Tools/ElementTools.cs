using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text.Json;
using MDD4All.MCP4EA.DataModels.Contracts.Mapping;
using MDD4All.MCP4EA.Server.Repository;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace MDD4All.MCP4EA.Server.Tools
{
    [McpServerToolType]
    public class ElementTools
    {
        private readonly EaComRepository _repository;

        public ElementTools(EaComRepository repository)
        {
            _repository = repository;
        }

        [McpServerTool(Name = "create_element", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
        [Description("Creates a new element (e.g. a class, interface or use case). The parent can be either a package or another element, since elements may be nested.")]
        public string CreateElement(
            [Description("GUID of the parent package or parent element.")] string parentGuid,
            [Description("Element type, e.g. Class, Interface, UseCase, Actor, Component.")] string type,
            [Description("Name of the new element.")] string name,
            [Description("Optional stereotype.")] string? stereotype = null)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.CreateElement(parentGuid, type, name, stereotype);
                result = JsonSerializer.Serialize(elementInfo);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "update_element", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Updates name, stereotype and/or notes of an existing element. Omitted fields are left unchanged.")]
        public string UpdateElement(
            [Description("GUID of the element to update.")] string elementGuid,
            [Description("New name, or omit to leave unchanged.")] string? name = null,
            [Description("New stereotype, or omit to leave unchanged.")] string? stereotype = null,
            [Description("New notes, or omit to leave unchanged.")] string? notes = null)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.UpdateElement(elementGuid, name, stereotype, notes);
                result = JsonSerializer.Serialize(elementInfo);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "delete_element", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
        [Description("Deletes an element together with its child elements, its connectors and its placements on any diagrams. This cannot be undone.")]
        public string DeleteElement([Description("GUID of the element to delete.")] string elementGuid)
        {
            string result;

            try
            {
                _repository.DeleteElement(elementGuid);
                result = $"Element '{elementGuid}' was deleted.";
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "add_attribute", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
        [Description("Adds an attribute (field) to an element.")]
        public string AddAttribute(
            [Description("GUID of the element.")] string elementGuid,
            [Description("Attribute name.")] string name,
            [Description("Attribute type, e.g. string, int.")] string type)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.AddAttribute(elementGuid, name, type);
                result = JsonSerializer.Serialize(elementInfo);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "add_operation", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
        [Description("Adds an operation (method) to an element.")]
        public string AddOperation(
            [Description("GUID of the element.")] string elementGuid,
            [Description("Operation name.")] string name,
            [Description("Return type, or omit for void.")] string? returnType = null,
            [Description("Optional list of parameters (name and type each).")] IReadOnlyList<OperationParameterInfo>? parameters = null)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.AddOperation(elementGuid, name, returnType, parameters);
                result = JsonSerializer.Serialize(elementInfo);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "set_tagged_value", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Sets a tagged value on an element, creating it if it does not exist yet or overwriting its value if it does.")]
        public string SetTaggedValue(
            [Description("GUID of the element.")] string elementGuid,
            [Description("Tag name.")] string tag,
            [Description("Tag value.")] string value)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.SetTaggedValue(elementGuid, tag, value);
                result = JsonSerializer.Serialize(elementInfo);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }
    }
}
