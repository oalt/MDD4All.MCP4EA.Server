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
        [Description("Opens an Enterprise Architect project and loads it into the server. Accepts either a local .eap/.eapx file path or an EA-compatible DB connection string. If the server was started with a configured project directory, only file names inside that directory are accepted; call list_projects first to see the available choices. There is currently no way to attach to an already-running EA instance; this always starts a fresh EA automation session, closing any project that was already open in this session.")]
        public string OpenProject(
            [Description("Local .eap/.eapx path, a file name inside the configured project directory, or an EA DB connection string.")] string projectSource,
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
        [Description("Lists the .eap/.eapx project files available in the server's configured project directory, for use with open_project. Only returns results if the server was started with --project-directory.")]
        public IReadOnlyList<string> ListProjects()
        {
            IReadOnlyList<string> result;

            try
            {
                result = _repository.ListAvailableProjects();
            }
            catch (Exception exception) when (exception is not McpException)
            {
                throw new McpException(exception.Message, exception);
            }

            return result;
        }
    }
}
