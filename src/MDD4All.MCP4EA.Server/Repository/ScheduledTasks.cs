using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace MDD4All.MCP4EA.Server.Repository
{
    // Thin wrapper around schtasks.exe, the command line interface of the Windows task scheduler.
    public static class ScheduledTasks
    {
        public static async Task<(int ExitCode, string Message)> RunAsync(CancellationToken cancellationToken,
                                                                          params string[] arguments)
        {
            // All standard streams are redirected, because stdin and stdout of this process carry
            // the MCP protocol and must not be shared with a child process.
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = "schtasks.exe",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using (Process process = new Process { StartInfo = startInfo })
            {
                process.Start();
                process.StandardInput.Close();

                Task<string> outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
                Task<string> errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
                await process.WaitForExitAsync(cancellationToken);
                string output = await outputTask;
                string error = await errorTask;

                return (process.ExitCode, $"{error.Trim()} {output.Trim()}".Trim());
            }
        }
    }
}
