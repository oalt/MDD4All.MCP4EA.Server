using System;
using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;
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
        private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(90);

        private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);

        private readonly Uri _eaServerUrl;

        private readonly string? _taskName;

        private readonly SemaphoreSlim _startLock = new SemaphoreSlim(1, 1);

        private readonly HttpClient _healthClient;

        // Only set if this server has to install the EA server itself.
        private readonly EaServerInstallation? _installation;

        private volatile bool _installationChecked;

        public EaServerLauncher(string eaServerUrl, string? taskName, EaServerInstallation? installation = null)
        {
            _eaServerUrl = new Uri(eaServerUrl);
            _taskName = taskName;
            _installation = installation;
            _healthClient = new HttpClient { BaseAddress = _eaServerUrl, Timeout = TimeSpan.FromSeconds(5) };
        }

        // Installs or updates the EA server before the first request is sent. A running EA server
        // of another version or with other settings is stopped, it is started again on demand.
        public async Task EnsureInstalledAsync(CancellationToken cancellationToken)
        {
            if (_installation is null || _installationChecked || string.IsNullOrWhiteSpace(_taskName) || !_eaServerUrl.IsLoopback)
            {
                return;
            }

            await _startLock.WaitAsync(cancellationToken);

            try
            {
                if (!_installationChecked)
                {
                    using (await _installation.LockAsync(cancellationToken))
                    {
                        bool upToDate = await _installation.IsUpToDateAsync(cancellationToken);
                        string? runningVersion = await GetRunningVersionAsync(cancellationToken);

                        if (!upToDate || (runningVersion is not null && runningVersion != EaServerInstallation.Version))
                        {
                            await StopAsync(_taskName, cancellationToken);
                        }

                        if (!upToDate)
                        {
                            await _installation.InstallAsync(cancellationToken);
                        }
                    }

                    _installationChecked = true;
                }
            }
            finally
            {
                _startLock.Release();
            }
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
            (int exitCode, string message) = await ScheduledTasks.RunAsync(cancellationToken, "/run", "/tn", taskName);

            if (exitCode != 0)
            {
                string hint = _installation is null ? " Register the task first (register-easerver-task.ps1)." : string.Empty;
                throw new InvalidOperationException($"Could not start the EA server through the scheduled task '{taskName}': {message}{hint}");
            }
        }

        // Ends the scheduled task and waits until the EA server does not answer anymore.
        private async Task StopAsync(string taskName, CancellationToken cancellationToken)
        {
            // Fails if the task does not exist yet, which is fine.
            await ScheduledTasks.RunAsync(cancellationToken, "/end", "/tn", taskName);

            Stopwatch stopwatch = Stopwatch.StartNew();
            bool healthy = await IsHealthyAsync(cancellationToken);

            while (healthy && stopwatch.Elapsed < StartTimeout)
            {
                await Task.Delay(PollInterval, cancellationToken);
                healthy = await IsHealthyAsync(cancellationToken);
            }

            if (healthy)
            {
                throw new InvalidOperationException($"Another EA server, not started through the task '{taskName}', is listening at '{_eaServerUrl}'. Stop it and try again.");
            }
        }

        // Null if no EA server is running.
        private async Task<string?> GetRunningVersionAsync(CancellationToken cancellationToken)
        {
            string? result = null;

            try
            {
                using (HttpResponseMessage response = await _healthClient.GetAsync("/api/health", cancellationToken))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
                        result = document.RootElement.GetProperty("version").GetString();
                    }
                }
            }
            catch (HttpRequestException)
            {
                result = null;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Timeout of the health client.
                result = null;
            }

            return result;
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
