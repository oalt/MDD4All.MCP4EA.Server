using System;
using System.IO;
using System.Threading.Tasks;
using MDD4All.MCP4EA.Server.Repository;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MDD4All.MCP4EA.Server
{
    public static class Program
    {
        // A top-level guard against unhandled startup exceptions (e.g. a malformed
        // --ea-server-url or a corrupted command-line argument), so a bad argument produces a
        // clear stderr message and a non-zero exit code instead of a raw crash dump.
        public static async Task<int> Main(string[] args)
        {
            int result;

            try
            {
                await RunServer(args);
                result = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"MDD4All.MCP4EA.Server failed to start: {exception.Message}");
                result = 1;
            }

            return result;
        }

        private static async Task RunServer(string[] args)
        {
            HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

            // Stdio carries the MCP protocol on stdout, so server logs must
            // go to stderr instead or they would corrupt the protocol stream.
            builder.Logging.AddConsole(consoleLoggerOptions =>
            {
                consoleLoggerOptions.LogToStandardErrorThreshold = LogLevel.Trace;
            });

            // The EA server (MDD4All.MCP4EA.EaServer) is the process that actually talks to EA's
            // COM automation interface. It is never spawned by this process: either the user
            // starts it, or this server requests a start through the Windows scheduled task named
            // by --ea-server-task. This server is only ever a thin HTTP client to it.
            string eaServerUrl = ExtractArgumentValue(args, "--ea-server-url") ?? "http://localhost:5295";
            string? eaServerTaskName = ExtractArgumentValue(args, "--ea-server-task");

            // The released package contains the EA server. With a project directory this server
            // installs it and registers the task itself. In a development build there is nothing to
            // install, the task is registered with register-easerver-task.ps1.
            string? projectDirectory = ExtractArgumentValue(args, "--project-directory");
            EaServerInstallation? installation = null;

            if (!string.IsNullOrWhiteSpace(projectDirectory) && eaServerTaskName is not null && EaServerInstallation.IsBundled)
            {
                installation = new EaServerInstallation(EaServerInstallation.DefaultBundleDirectory,
                                                        projectDirectory, eaServerUrl, eaServerTaskName);
            }

            EaServerLauncher eaServerLauncher = new EaServerLauncher(eaServerUrl, eaServerTaskName, installation);

            builder.Services.AddSingleton(_ => new EaComRepository(eaServerUrl, new EaServerStartHandler(eaServerLauncher)));

            string serverInstructions = await LoadServerInstructions(args);

            builder.Services
                .AddMcpServer(options => options.ServerInstructions = serverInstructions)
                .WithStdioServerTransport()
                .WithToolsFromAssembly()
                .WithResourcesFromAssembly();

            IHost host = builder.Build();
            await host.RunAsync();
        }

        // The instructions text is kept in a plain-text file rather than inlined in code so it can be
        // edited (by a modeler, not just a developer) without a rebuild.
        private static async Task<string> LoadServerInstructions(string[] args)
        {
            string result;

            string instructionsFilePath = ExtractArgumentValue(args, "--instructions-file")
                ?? Path.Combine(AppContext.BaseDirectory, "Instructions", "ServerInstructions.md");

            if (File.Exists(instructionsFilePath))
            {
                result = await File.ReadAllTextAsync(instructionsFilePath);
            }
            else
            {
                result = string.Empty;
            }

            return result;
        }

        private static string? ExtractArgumentValue(string[] args, string argumentName)
        {
            string? result = null;

            for (int currentIndex = 0; currentIndex < args.Length - 1; currentIndex++)
            {
                if (string.Equals(args[currentIndex], argumentName, StringComparison.OrdinalIgnoreCase))
                {
                    result = args[currentIndex + 1];
                    break;
                }
            }

            return result;
        }
    }
}
