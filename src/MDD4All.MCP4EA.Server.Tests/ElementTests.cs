using System;
using System.Collections.Generic;
using MDD4All.MCP4EA.DataModels.Contracts;
using MDD4All.MCP4EA.DataModels.Contracts.Mapping;
using MDD4All.MCP4EA.EaServer.Repository;
using Xunit;

namespace MDD4All.MCP4EA.Server.Tests
{
    [Collection(EaProjectCollection.Name)]
    public class ElementTests
    {
        private readonly EaProjectFixture _fixture;

        private readonly string _packageGuid;

        public ElementTests(EaProjectFixture fixture)
        {
            _fixture = fixture;
            _packageGuid = fixture.CreateScratchPackage("ElementTests_" + Guid.NewGuid().ToString("N"));
        }

        [Fact]
        public void MoveElement_ChangesPackageOfElementAndChildren_AfterReopen()
        {
            string targetPackageGuid = _fixture.CreateScratchPackage("MoveTarget_" + Guid.NewGuid().ToString("N"));
            ElementInfo element = _fixture.Repository.CreateElement(_packageGuid, "Class", "Customer", null);
            ElementInfo childElement = _fixture.Repository.CreateElement(element.Guid, "Class", "Address", null);

            _fixture.Repository.MoveElement(element.Guid, targetPackageGuid);
            _fixture.Repository.OpenProject(_fixture.DatabasePath);

            Assert.Equal(targetPackageGuid, _fixture.Repository.GetElement(element.Guid).ParentPackageGuid);
            Assert.Equal(element.Guid, _fixture.Repository.GetElement(childElement.Guid).ParentElementGuid);

            // The child must belong to the target package too, so it survives deleting the old one.
            _fixture.Repository.DeletePackage(_packageGuid);
            _fixture.Repository.OpenProject(_fixture.DatabasePath);

            Assert.Equal(element.Guid, _fixture.Repository.GetElement(childElement.Guid).ParentElementGuid);
        }

        [Fact]
        public void MoveElement_ToRootPackage_Throws()
        {
            ElementInfo element = _fixture.Repository.CreateElement(_packageGuid, "Class", "Customer", null);

            Assert.Throws<InvalidOperationException>(() => _fixture.Repository.MoveElement(element.Guid, _fixture.RootPackageGuid));
        }

        [Fact]
        public void CreateElement_UnderPackage_HasExpectedNameAndType()
        {
            ElementInfo element = _fixture.Repository.CreateElement(_packageGuid, "Class", "Customer", null);

            Assert.Equal("Customer", element.Name);
            Assert.Equal("Class", element.Type);
            Assert.Equal(_packageGuid, element.ParentPackageGuid);
            Assert.Null(element.ParentElementGuid);
        }

        [Fact]
        public void CreateElement_NestedUnderAnotherElement_IsListedAsChildElement()
        {
            ElementInfo parentElement = _fixture.Repository.CreateElement(_packageGuid, "Class", "Parent", null);

            ElementInfo childElement = _fixture.Repository.CreateElement(parentElement.Guid, "Class", "Child", null);

            Assert.Equal(parentElement.Guid, childElement.ParentElementGuid);
            Assert.Null(childElement.ParentPackageGuid);

            ElementInfo reloadedParent = _fixture.Repository.GetElement(parentElement.Guid);
            Assert.Contains(reloadedParent.ChildElements, reference => reference.Guid == childElement.Guid);
        }

        [Fact]
        public void UpdateElement_ChangesNameStereotypeAndNotes()
        {
            ElementInfo element = _fixture.Repository.CreateElement(_packageGuid, "Class", "Original", null);

            ElementInfo updatedElement = _fixture.Repository.UpdateElement(element.Guid, "Renamed", "entity", "Some notes", null, null);

            Assert.Equal("Renamed", updatedElement.Name);
            Assert.Equal("entity", updatedElement.Stereotype);
            Assert.Equal("Some notes", updatedElement.Notes);
        }

        [Fact]
        public void AddAttribute_AddsAttributeWithNameAndType()
        {
            ElementInfo element = _fixture.Repository.CreateElement(_packageGuid, "Class", "Customer", null);

            ElementInfo updatedElement = _fixture.Repository.AddAttribute(element.Guid, "name", "string");

            Assert.Contains(updatedElement.Attributes, attribute => attribute.Name == "name" && attribute.Type == "string");
        }

        [Fact]
        public void AddOperation_AddsOperationWithReturnTypeAndParameters()
        {
            ElementInfo element = _fixture.Repository.CreateElement(_packageGuid, "Class", "Customer", null);

            List<OperationParameterInfo> parameters = new List<OperationParameterInfo>
            {
                new OperationParameterInfo { Name = "id", Type = "int" }
            };

            ElementInfo updatedElement = _fixture.Repository.AddOperation(element.Guid, "findById", "Customer", parameters);

            OperationInfo? operation = updatedElement.Operations.Find(currentOperation => currentOperation.Name == "findById");

            Assert.NotNull(operation);
            Assert.Equal("Customer", operation!.ReturnType);
            Assert.Contains(operation.Parameters, parameter => parameter.Name == "id" && parameter.Type == "int");
        }

        [Fact]
        public void SetTaggedValue_CreatesThenOverwritesTaggedValue()
        {
            ElementInfo element = _fixture.Repository.CreateElement(_packageGuid, "Class", "Customer", null);

            _fixture.Repository.SetTaggedValue(element.Guid, "author", "Alice");
            ElementInfo updatedElement = _fixture.Repository.SetTaggedValue(element.Guid, "author", "Bob");

            List<TaggedValueInfo> authorTaggedValues = updatedElement.TaggedValues.FindAll(taggedValue => taggedValue.Tag == "author");

            Assert.Single(authorTaggedValues);
            Assert.Equal("Bob", authorTaggedValues[0].Value);
        }

        [Fact]
        public void DeleteElement_TopLevelElement_RemovesElement()
        {
            ElementInfo element = _fixture.Repository.CreateElement(_packageGuid, "Class", "Temporary", null);

            _fixture.Repository.DeleteElement(element.Guid);

            Assert.Throws<EaEntityNotFoundException>(() => _fixture.Repository.GetElement(element.Guid));
        }

        [Fact]
        public void DeleteElement_NestedElement_RemovesElementFromParent()
        {
            ElementInfo parentElement = _fixture.Repository.CreateElement(_packageGuid, "Class", "Parent", null);
            ElementInfo childElement = _fixture.Repository.CreateElement(parentElement.Guid, "Class", "Child", null);

            _fixture.Repository.DeleteElement(childElement.Guid);

            Assert.Throws<EaEntityNotFoundException>(() => _fixture.Repository.GetElement(childElement.Guid));

            ElementInfo reloadedParent = _fixture.Repository.GetElement(parentElement.Guid);
            Assert.DoesNotContain(reloadedParent.ChildElements, reference => reference.Guid == childElement.Guid);
        }
    }
}
