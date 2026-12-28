using System;
using System.Collections.Generic;
using System.ComponentModel;
using MDD4All.MCP4EA.Server.Repository;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace MDD4All.MCP4EA.Server.Tools
{
    [McpServerToolType]
    public class ConnectionTools
    {
        private readonly EaComRepository _repository;

        public ConnectionTools(EaComRepository repository)
        {
            _repository = repository;
        }

        [McpServerTool(Name = "open_project", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
        [Description("Opens an Enterprise Architect project and loads it into the server. Accepts either the full path of a local .eap/.eapx file, which may be in any folder, or an EA-compatible DB connection string. There is currently no way to attach to an already-running EA instance; this always starts a fresh EA automation session, closing any project that was already open in this session.")]
        public string OpenProject(
            [Description("Full path of a .eap/.eapx file, or an EA DB connection string.")] string projectSource,
            [Description("Optional EA user name, only needed for models with EA User Security enabled.")] string? username = null,
            [Description("Optional EA password, only needed for models with EA User Security enabled.")] string? password = null)
        {
            string result;

            try
            {
                _repository.OpenProject(projectSource, username, password);
                result = $"Project '{projectSource}' opened.";
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "close_project", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Closes the currently open Enterprise Architect project, if any, ending its automation session. After this, open_project can be called again to open a different project.")]
        public string CloseProject()
        {
            string result;

            try
            {
                _repository.CloseProject();
                result = "Project closed.";
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }

        [McpServerTool(Name = "list_projects", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
        [Description("Lists the .eap/.eapx project files in a folder (not in its sub-folders) with their full paths, for use with open_project.")]
        public IReadOnlyList<string> ListProjects(
            [Description("Full path of the folder to search.")] string directory)
        {
            IReadOnlyList<string> result;

            try
            {
                result = _repository.ListAvailableProjects(directory);
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }
    }
}
