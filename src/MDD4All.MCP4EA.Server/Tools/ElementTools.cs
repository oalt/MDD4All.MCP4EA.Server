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
            [Description("Optional stereotype.")] string? stereotype = null,
            [Description("Optional numeric subtype qualifying Type; meaning depends on Type, e.g. for StateNode 100 = ActivityInitial, 101 = ActivityFinal, for Class 1 = Parameterised/2 = Instantiated/3 = Both, for Activity 8 = composite.")] int? subType = null)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.CreateElement(parentGuid, type, name, stereotype, subType);
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "update_element", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Updates name, stereotype, notes, classifier, nesting parent and/or subtype of an existing element. For the embedded elements Port, ActionPin and ActivityParameter, classifierId sets the element's PropertyType (the type shown in the element properties, readable as propertyType) and leaves ClassifierID untouched; for all other elements (e.g. Object) it sets the ClassifierID. Omitted fields are left unchanged.")]
        public string UpdateElement(
            [Description("GUID of the element to update.")] string elementGuid,
            [Description("New name, or omit to leave unchanged.")] string? name = null,
            [Description("New stereotype, or omit to leave unchanged.")] string? stereotype = null,
            [Description("New notes, or omit to leave unchanged.")] string? notes = null,
            [Description("Element ID of the classifying element (e.g. for a typed Port/Part/ActionPin), or omit to leave unchanged.")] int? classifierId = null,
            [Description("Element ID of the new nesting parent element (from another element's elementId), 0 to move this element back to being a direct child of its package, or omit to leave the current parent unchanged.")] int? parentId = null,
            [Description("Numeric subtype qualifying Type; meaning depends on Type, e.g. for StateNode 100 = ActivityInitial, 101 = ActivityFinal, for Class 1 = Parameterised/2 = Instantiated/3 = Both, for Activity 8 = composite. Omit to leave unchanged.")] int? subType = null)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.UpdateElement(elementGuid, name, stereotype, notes, classifierId, parentId, subType);
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "move_element", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Moves an existing element, including its nested elements and child diagrams, into another package. GUID, connectors and diagram placements are preserved. A nested element becomes a direct child of the target package. Ports and ActionPins cannot be moved, and packages are moved with move_package; the target cannot be a root package.")]
        public string MoveElement(
            [Description("GUID of the element to move.")] string elementGuid,
            [Description("GUID of the target package.")] string targetPackageGuid)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.MoveElement(elementGuid, targetPackageGuid);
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

        [McpServerTool(Name = "add_embedded_element", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
        [Description("Adds an embedded element (a Port or ActionPin nested inside a Class/Component/Activity/Part) to an element, appearing in its embeddedElements rather than childElements. There is no separate update endpoint - since an embedded element is itself an element, update it via update_element using its own GUID (found in the parent's embeddedElements list).")]
        public string AddEmbeddedElement(
            [Description("GUID of the parent element.")] string elementGuid,
            [Description("Name of the new embedded element.")] string name,
            [Description("Embedded element type, e.g. Port, ActionPin.")] string type)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.AddEmbeddedElement(elementGuid, name, type);
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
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
        [Description("Updates properties of an existing attribute on an element. Omitted fields are left unchanged.")]
        public string UpdateAttribute(
            [Description("GUID of the element.")] string elementGuid,
            [Description("GUID of the attribute to update.")] string attributeGuid,
            [Description("New attribute name, or omit to leave unchanged.")] string? name = null,
            [Description("New attribute type, or omit to leave unchanged.")] string? type = null,
            [Description("New stereotype, or omit to leave unchanged.")] string? stereotype = null,
            [Description("Element ID of the classifying element (e.g. for a typed attribute), or omit to leave unchanged.")] int? classifierId = null,
            [Description("New visibility, e.g. \"Public\", \"Private\", or omit to leave unchanged.")] string? visibility = null,
            [Description("Whether the attribute is static, or omit to leave unchanged.")] bool? isStatic = null,
            [Description("New lower bound (multiplicity), or omit to leave unchanged.")] string? lowerBound = null,
            [Description("New upper bound (multiplicity), or omit to leave unchanged.")] string? upperBound = null,
            [Description("Whether the attribute represents a collection, or omit to leave unchanged.")] bool? isCollection = null,
            [Description("New display position among the element's other attributes, or omit to leave unchanged.")] int? pos = null,
            [Description("New default value, or omit to leave unchanged.")] string? defaultValue = null)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.UpdateAttribute(elementGuid, attributeGuid, name, type, stereotype, classifierId, visibility, isStatic, lowerBound, upperBound, isCollection, pos, defaultValue);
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
        [Description("Updates name, return type, stereotype, classifier and/or parameters of an existing operation on an element. Omitted fields are left unchanged; passing parameters replaces the entire existing parameter list - use add_parameter/update_parameter/delete_parameter instead to change individual parameters in place.")]
        public string UpdateOperation(
            [Description("GUID of the element.")] string elementGuid,
            [Description("GUID of the operation to update.")] string operationGuid,
            [Description("New operation name, or omit to leave unchanged.")] string? name = null,
            [Description("New return type, or omit to leave unchanged.")] string? returnType = null,
            [Description("New stereotype, or omit to leave unchanged.")] string? stereotype = null,
            [Description("Element ID (as a string) of the classifying element for the return type, or omit to leave unchanged.")] string? classifierId = null,
            [Description("New list of parameters (name and type each), replacing all existing parameters, or omit to leave them unchanged.")] IReadOnlyList<OperationParameterInfo>? parameters = null)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.UpdateOperation(elementGuid, operationGuid, name, returnType, stereotype, classifierId, parameters);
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

        [McpServerTool(Name = "add_parameter", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
        [Description("Adds a parameter to an existing operation on an element.")]
        public string AddParameter(
            [Description("GUID of the element.")] string elementGuid,
            [Description("GUID of the operation.")] string operationGuid,
            [Description("Parameter name.")] string name,
            [Description("Parameter type, e.g. string, int.")] string type,
            [Description("Optional element ID (as a string) of the classifying element.")] string? classifierId = null,
            [Description("Optional notes.")] string? notes = null,
            [Description("Optional position among the operation's other parameters.")] int? position = null)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.AddParameter(elementGuid, operationGuid, name, type, classifierId, notes, position);
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "update_parameter", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Updates name, type, classifier, notes and/or position of an existing parameter on an operation, without replacing the entire parameter list. Omitted fields are left unchanged.")]
        public string UpdateParameter(
            [Description("GUID of the element.")] string elementGuid,
            [Description("GUID of the operation.")] string operationGuid,
            [Description("GUID of the parameter to update.")] string parameterGuid,
            [Description("New parameter name, or omit to leave unchanged.")] string? name = null,
            [Description("New parameter type, or omit to leave unchanged.")] string? type = null,
            [Description("New element ID (as a string) of the classifying element, or omit to leave unchanged.")] string? classifierId = null,
            [Description("New notes, or omit to leave unchanged.")] string? notes = null,
            [Description("New position among the operation's other parameters, or omit to leave unchanged.")] int? position = null)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.UpdateParameter(elementGuid, operationGuid, parameterGuid, name, type, classifierId, notes, position);
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "delete_parameter", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
        [Description("Deletes a parameter from an operation. This cannot be undone.")]
        public string DeleteParameter(
            [Description("GUID of the element.")] string elementGuid,
            [Description("GUID of the operation.")] string operationGuid,
            [Description("GUID of the parameter to delete.")] string parameterGuid)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.DeleteParameter(elementGuid, operationGuid, parameterGuid);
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

        [McpServerTool(Name = "set_run_state_value", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Sets an instance-level RunState variable on an element (e.g. an Object, Type = \"Object\"), creating it if it does not exist yet or overwriting its value if it does. RunState is how Enterprise Architect stores an instance's data - the object-level equivalent of a classifier's Attribute value.")]
        public string SetRunStateValue(
            [Description("GUID of the element.")] string elementGuid,
            [Description("Variable name.")] string variable,
            [Description("Variable value.")] string value,
            [Description("Operator shown next to the value, e.g. \"=\". Defaults to \"=\".")] string operatorSymbol = "=")
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.SetRunStateValue(elementGuid, variable, value, operatorSymbol);
                result = JsonSerializer.Serialize(elementInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "delete_run_state_value", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
        [Description("Deletes a RunState variable from an element by name. This cannot be undone.")]
        public string DeleteRunStateValue(
            [Description("GUID of the element.")] string elementGuid,
            [Description("Variable name.")] string variable)
        {
            string result;

            try
            {
                ElementInfo elementInfo = _repository.DeleteRunStateValue(elementGuid, variable);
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
