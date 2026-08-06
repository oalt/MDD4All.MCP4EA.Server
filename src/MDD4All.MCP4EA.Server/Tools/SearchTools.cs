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
    public class SearchTools
    {
        private readonly EaComRepository _repository;

        public SearchTools(EaComRepository repository)
        {
            _repository = repository;
        }

        [McpServerTool(Name = "search_elements", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Searches for elements by name (case-insensitive substring match), optionally restricted to a type and/or a package sub-tree.")]
        public string SearchElements(
            [Description("Text to search for in element names.")] string query,
            [Description("Optional element type filter, e.g. Class.")] string? type = null,
            [Description("Optional GUID of a package to restrict the search to its sub-tree.")] string? scopePackageGuid = null)
        {
            string result;

            try
            {
                IReadOnlyList<SearchResultItem> searchResults = _repository.SearchElements(query, type, scopePackageGuid);
                result = JsonSerializer.Serialize(searchResults, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "find_element_usages", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Lists all diagrams on which the given element is displayed. An element can appear on zero, one or several diagrams, since model and view are separate.")]
        public string FindElementUsages([Description("GUID of the element.")] string elementGuid)
        {
            string result;

            try
            {
                IReadOnlyList<ChildReference> usages = _repository.FindElementUsages(elementGuid);
                result = JsonSerializer.Serialize(usages, EaComRepository.SerializerOptions);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }
    }
}
