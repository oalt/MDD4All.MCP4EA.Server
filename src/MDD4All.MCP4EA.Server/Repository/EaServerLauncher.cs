using System;
using System.Diagnostics;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace MDD4All.MCP4EA.Server.Repository
{
    // Starts MDD4All.MCP4EA.EaServer on demand through a Windows scheduled task. The EA server is
    // deliberately not started as a child process: EA's COM automation interface is not reliable
    // enough in processes spawned by an MCP client. The Task Scheduler creates the process in the
    // user's session, but outside the process tree of this server.
    public class EaServerLauncher
    {
        private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(30);

        private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);

        private readonly Uri _eaServerUrl;

        private readonly string? _taskName;

        private readonly SemaphoreSlim _startLock = new SemaphoreSlim(1, 1);

        private readonly HttpClient _healthClient;

        public EaServerLauncher(string eaServerUrl, string? taskName)
        {
            _eaServerUrl = new Uri(eaServerUrl);
            _taskName = taskName;
            _healthClient = new HttpClient { BaseAddress = _eaServerUrl, Timeout = TimeSpan.FromSeconds(5) };
        }

        public async Task EnsureStartedAsync(CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(_taskName) || !_eaServerUrl.IsLoopback)
            {
                throw new InvalidOperationException($"The EA server is not reachable at '{_eaServerUrl}'. Start MDD4All.MCP4EA.EaServer and try again.");
            }

            await _startLock.WaitAsync(cancellationToken);

            try
            {
                // Another request may have started the server while this one was waiting.
                if (!await IsHealthyAsync(cancellationToken))
                {
                    await RunScheduledTaskAsync(_taskName, cancellationToken);
                    await WaitUntilHealthyAsync(cancellationToken);
                }
            }
            finally
            {
                _startLock.Release();
            }
        }

        private async Task RunScheduledTaskAsync(string taskName, CancellationToken cancellationToken)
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
            startInfo.ArgumentList.Add("/run");
            startInfo.ArgumentList.Add("/tn");
            startInfo.ArgumentList.Add(taskName);

            using (Process process = new Process { StartInfo = startInfo })
            {
                process.Start();
                process.StandardInput.Close();

                Task<string> outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
                Task<string> errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
                await process.WaitForExitAsync(cancellationToken);
                string output = await outputTask;
                string error = await errorTask;

                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException($"Could not start the EA server through the scheduled task '{taskName}': {error.Trim()} {output.Trim()} Register the task first (register-easerver-task.ps1).");
                }
            }
        }

        private async Task WaitUntilHealthyAsync(CancellationToken cancellationToken)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            bool healthy = await IsHealthyAsync(cancellationToken);

            while (!healthy && stopwatch.Elapsed < StartTimeout)
            {
                await Task.Delay(PollInterval, cancellationToken);
                healthy = await IsHealthyAsync(cancellationToken);
            }

            if (!healthy)
            {
                throw new InvalidOperationException($"The scheduled task '{_taskName}' was started, but the EA server did not answer at '{_eaServerUrl}' within {StartTimeout.TotalSeconds} seconds. Check that the task points to a current EA server build and uses the same port.");
            }
        }

        private async Task<bool> IsHealthyAsync(CancellationToken cancellationToken)
        {
            bool result;

            try
            {
                using (HttpResponseMessage response = await _healthClient.GetAsync("/api/health", cancellationToken))
                {
                    result = response.IsSuccessStatusCode;
                }
            }
            catch (HttpRequestException)
            {
                result = false;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Timeout of the health client.
                result = false;
            }

            return result;
        }
    }
}
