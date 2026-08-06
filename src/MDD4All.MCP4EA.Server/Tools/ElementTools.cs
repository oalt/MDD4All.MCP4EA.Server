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
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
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
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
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
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "update_attribute", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Updates name and/or type of an existing attribute on an element. Omitted fields are left unchanged.")]
        public string UpdateAttribute(
            [Description("GUID of the element.")] string elementGuid,
            [Description("GUID of the attribute to update.")] string attributeGuid,
            [Description("New attribute name, or omit to leave unchanged.")] string? name = null,
            [Description("New attribute type, or omit to leave unchanged.")] string? type = null)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.UpdateAttribute(elementGuid, attributeGuid, name, type);
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "delete_attribute", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
        [Description("Deletes an attribute from an element. This cannot be undone.")]
        public string DeleteAttribute(
            [Description("GUID of the element.")] string elementGuid,
            [Description("GUID of the attribute to delete.")] string attributeGuid)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.DeleteAttribute(elementGuid, attributeGuid);
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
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
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "update_operation", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Updates name, return type and/or parameters of an existing operation on an element. Omitted fields are left unchanged; passing parameters replaces the entire existing parameter list.")]
        public string UpdateOperation(
            [Description("GUID of the element.")] string elementGuid,
            [Description("GUID of the operation to update.")] string operationGuid,
            [Description("New operation name, or omit to leave unchanged.")] string? name = null,
            [Description("New return type, or omit to leave unchanged.")] string? returnType = null,
            [Description("New list of parameters (name and type each), replacing all existing parameters, or omit to leave them unchanged.")] IReadOnlyList<OperationParameterInfo>? parameters = null)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.UpdateOperation(elementGuid, operationGuid, name, returnType, parameters);
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "delete_operation", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
        [Description("Deletes an operation from an element. This cannot be undone.")]
        public string DeleteOperation(
            [Description("GUID of the element.")] string elementGuid,
            [Description("GUID of the operation to delete.")] string operationGuid)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.DeleteOperation(elementGuid, operationGuid);
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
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
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "delete_tagged_value", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
        [Description("Deletes a tagged value from an element by tag name. This cannot be undone.")]
        public string DeleteTaggedValue(
            [Description("GUID of the element.")] string elementGuid,
            [Description("Tag name.")] string tag)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.DeleteTaggedValue(elementGuid, tag);
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }
    }
}
