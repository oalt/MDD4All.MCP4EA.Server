using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace MDD4All.MCP4EA.Server.Repository
{
    // Installs the EA server which is shipped inside the NuGet package of this server: copies it
    // to %LOCALAPPDATA%\MCP4EA and registers the scheduled task which starts it. The copy is needed
    // because a running EA server locks its files, and the NuGet cache is not a stable location.
    public class EaServerInstallation
    {
        private const string ExecutableName = "MDD4All.MCP4EA.EaServer.exe";

        private static readonly TimeSpan LockTimeout = TimeSpan.FromSeconds(60);

        private readonly string _bundleDirectory;

        private readonly string _installRoot;

        private readonly string _projectDirectory;

        private readonly string _eaServerUrl;

        private readonly string _taskName;

        public EaServerInstallation(string bundleDirectory, string projectDirectory, string eaServerUrl, string taskName)
        {
            _bundleDirectory = bundleDirectory;
            _projectDirectory = Path.GetFullPath(projectDirectory);
            _eaServerUrl = eaServerUrl;
            _taskName = taskName;
            _installRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MCP4EA");
        }

        // The folder of the EA server inside the package. It does not exist in a development build.
        public static string DefaultBundleDirectory => Path.Combine(AppContext.BaseDirectory, "easerver");

        public static bool IsBundled => File.Exists(Path.Combine(DefaultBundleDirectory, ExecutableName));

        // The version of this server. The bundled EA server has been built with the same version.
        public static string Version => Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? string.Empty;

        private string TargetDirectory => Path.Combine(_installRoot, "easerver", Version);

        private string TargetExecutable => Path.Combine(TargetDirectory, ExecutableName);

        // Holds the task definition which has been registered last.
        private string StateFile => Path.Combine(_installRoot, $"{_taskName}.xml");

        public async Task<bool> IsUpToDateAsync(CancellationToken cancellationToken)
        {
            bool result = File.Exists(TargetExecutable)
                          && File.Exists(StateFile)
                          && await File.ReadAllTextAsync(StateFile, cancellationToken) == CreateTaskDefinition();

            if (result)
            {
                (int exitCode, _) = await ScheduledTasks.RunAsync(cancellationToken, "/query", "/tn", _taskName);
                result = exitCode == 0;
            }

            return result;
        }

        // Must only be called while the EA server of this installation is not running.
        public async Task InstallAsync(CancellationToken cancellationToken)
        {
            if (!Directory.Exists(_projectDirectory))
            {
                throw new InvalidOperationException($"The project directory '{_projectDirectory}' does not exist. Change it in the settings of the plugin.");
            }

            CopyFiles();

            string definition = CreateTaskDefinition();

            // schtasks expects the definition file in UTF-16.
            await File.WriteAllTextAsync(StateFile, definition, Encoding.Unicode, cancellationToken);

            (int exitCode, string message) = await ScheduledTasks.RunAsync(cancellationToken,
                                                                           "/create", "/tn", _taskName, "/xml", StateFile, "/f");

            if (exitCode != 0)
            {
                File.Delete(StateFile);
                throw new InvalidOperationException($"Could not register the scheduled task '{_taskName}': {message}");
            }

            RemoveOtherVersions();
        }

        // Prevents that several sessions install at the same time.
        public async Task<IDisposable> LockAsync(CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(_installRoot);

            string lockFile = Path.Combine(_installRoot, "install.lock");
            DateTime end = DateTime.UtcNow + LockTimeout;

            while (true)
            {
                try
                {
                    return new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException) when (DateTime.UtcNow < end)
                {
                    await Task.Delay(500, cancellationToken);
                }
            }
        }

        private void CopyFiles()
        {
            if (!File.Exists(TargetExecutable))
            {
                // Copy to a temporary folder first, so an interrupted copy is never used.
                string temporaryDirectory = TargetDirectory + ".tmp";

                if (Directory.Exists(temporaryDirectory))
                {
                    Directory.Delete(temporaryDirectory, true);
                }

                foreach (string sourceFile in Directory.GetFiles(_bundleDirectory, "*", SearchOption.AllDirectories))
                {
                    string targetFile = Path.Combine(temporaryDirectory, Path.GetRelativePath(_bundleDirectory, sourceFile));
                    Directory.CreateDirectory(Path.GetDirectoryName(targetFile)!);
                    File.Copy(sourceFile, targetFile);
                }

                if (Directory.Exists(TargetDirectory))
                {
                    Directory.Delete(TargetDirectory, true);
                }

                Directory.Move(temporaryDirectory, TargetDirectory);
            }
        }

        private void RemoveOtherVersions()
        {
            foreach (string directory in Directory.GetDirectories(Path.Combine(_installRoot, "easerver")))
            {
                if (!string.Equals(directory, TargetDirectory, StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        Directory.Delete(directory, true);
                    }
                    catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
                    {
                        // Still in use, it is removed with one of the next updates.
                    }
                }
            }
        }

        // A task without trigger which runs in the session of the current user without elevated rights.
        private string CreateTaskDefinition()
        {
            XNamespace task = "http://schemas.microsoft.com/windows/2004/02/mit/task";

            // A trailing backslash would escape the closing quote of the argument.
            string projectDirectory = _projectDirectory.EndsWith('\\') ? _projectDirectory + "\\" : _projectDirectory;

            XElement definition = new XElement(task + "Task",
                new XAttribute("version", "1.2"),
                new XElement(task + "RegistrationInfo",
                    new XElement(task + "Description", "MCP4EA: starts the EaServer on demand")),
                new XElement(task + "Principals",
                    new XElement(task + "Principal",
                        new XAttribute("id", "Author"),
                        new XElement(task + "UserId", $"{Environment.UserDomainName}\\{Environment.UserName}"),
                        new XElement(task + "LogonType", "InteractiveToken"),
                        new XElement(task + "RunLevel", "LeastPrivilege"))),
                new XElement(task + "Settings",
                    new XElement(task + "MultipleInstancesPolicy", "IgnoreNew"),
                    new XElement(task + "DisallowStartIfOnBatteries", "false"),
                    new XElement(task + "StopIfGoingOnBatteries", "false"),
                    new XElement(task + "ExecutionTimeLimit", "PT0S")),
                new XElement(task + "Actions",
                    new XAttribute("Context", "Author"),
                    new XElement(task + "Exec",
                        new XElement(task + "Command", TargetExecutable),
                        new XElement(task + "Arguments", $"--project-directory \"{projectDirectory}\" --urls {_eaServerUrl}"),
                        new XElement(task + "WorkingDirectory", TargetDirectory))));

            return definition.ToString();
        }
    }
}
