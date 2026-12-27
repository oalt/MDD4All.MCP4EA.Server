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
    public class TreeTools
    {
        private const int DefaultMaxDepth = 10;

        private readonly EaComRepository _repository;

        public TreeTools(EaComRepository repository)
        {
            _repository = repository;
        }

        [McpServerTool(Name = "get_package_tree", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Loads the whole sub-tree below a package as one nested JSON structure (sub-packages, elements with their nested child elements, and diagrams), instead of navigating package by package. Use this to avoid many round-trips when exploring a large part of the model at once. Sub-packages below maxDepth are listed with ContentOmitted = true and without their content.")]
        public string GetPackageTree(
            [Description("GUID of the package to start from.")] string packageGuid,
            [Description("Maximum recursion depth for sub-packages, default 10.")] int? maxDepth = null,
            [Description("Whether to include elements, default true.")] bool? includeElements = null,
            [Description("Whether to include diagrams, default true.")] bool? includeDiagrams = null,
            [Description("Whether to include the connectors of each element and package, default false.")] bool? includeConnectors = null)
        {
            string result;

            try
            {
                PackageTreeNode packageTree = _repository.GetPackageTree(
                    packageGuid,
                    maxDepth ?? DefaultMaxDepth,
                    includeElements ?? true,
                    includeDiagrams ?? true,
                    includeConnectors ?? false);
                result = JsonSerializer.Serialize(packageTree, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }
    }
}
