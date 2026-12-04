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
    public class PackageTools
    {
        private readonly EaComRepository _repository;

        public PackageTools(EaComRepository repository)
        {
            _repository = repository;
        }

        [McpServerTool(Name = "create_package", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
        [Description("Creates a new sub-package under the given parent package.")]
        public string CreatePackage(
            [Description("GUID of the parent package.")] string parentPackageGuid,
            [Description("Name of the new package.")] string name)
        {
            string result;

            try
            {
                PackageInfo packageInfo = _repository.CreatePackage(parentPackageGuid, name);
                result = JsonSerializer.Serialize(packageInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "update_package", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Updates the name, notes and/or stereotype of an existing package. Omitted fields are left unchanged.")]
        public string UpdatePackage(
            [Description("GUID of the package to update.")] string packageGuid,
            [Description("New name, or omit to leave unchanged.")] string? name = null,
            [Description("New notes, or omit to leave unchanged.")] string? notes = null,
            [Description("New stereotype, or omit to leave unchanged.")] string? stereotype = null)
        {
            string result;

            try
            {
                PackageInfo packageInfo = _repository.UpdatePackage(packageGuid, name, notes, stereotype);
                result = JsonSerializer.Serialize(packageInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "move_package", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Moves an existing package, including everything it contains, under another parent package. GUIDs, connectors and diagrams are preserved. Root packages cannot be moved; the target cannot be the package itself or one of its sub-packages.")]
        public string MovePackage(
            [Description("GUID of the package to move.")] string packageGuid,
            [Description("GUID of the new parent package.")] string targetPackageGuid)
        {
            string result;

            try
            {
                PackageInfo packageInfo = _repository.MovePackage(packageGuid, targetPackageGuid);
                result = JsonSerializer.Serialize(packageInfo, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "delete_package", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
        [Description("Deletes a package together with everything it contains: sub-packages, elements and diagrams. This cannot be undone.")]
        public string DeletePackage([Description("GUID of the package to delete.")] string packageGuid)
        {
            string result;

            try
            {
                _repository.DeletePackage(packageGuid);
                result = $"Package '{packageGuid}' was deleted.";
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }
    }
}
