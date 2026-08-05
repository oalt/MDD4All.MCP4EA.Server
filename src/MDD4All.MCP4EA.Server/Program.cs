using System;
using System.Threading.Tasks;
using MDD4All.MCP4EA.Server.Repository;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MDD4All.MCP4EA.Server
{
    public static class Program
    {
        public static async Task Main(string[] args)
        {
            HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

            // Stdio carries the MCP protocol on stdout, so server logs must
            // go to stderr instead or they would corrupt the protocol stream.
            builder.Logging.AddConsole(consoleLoggerOptions =>
            {
                consoleLoggerOptions.LogToStandardErrorThreshold = LogLevel.Trace;
            });

            // The EA server (MDD4All.MCP4EA.EaServer) is the process that actually talks to EA's
            // COM automation interface and must be started separately, by the user, in a normal
            // terminal - never spawned by this process or by an MCP client. This server is only
            // ever a thin HTTP client to it.
            string eaServerUrl = ExtractArgumentValue(args, "--ea-server-url") ?? "http://localhost:5295";

            builder.Services.AddSingleton(_ => new EaComRepository(eaServerUrl));

            builder.Services
                .AddMcpServer()
                .WithStdioServerTransport()
                .WithToolsFromAssembly()
                .WithResourcesFromAssembly();

            IHost host = builder.Build();
            await host.RunAsync();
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
