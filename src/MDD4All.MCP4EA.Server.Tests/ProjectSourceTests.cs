using System;
using System.Collections.Generic;
using System.IO;
using MDD4All.MCP4EA.EaServer.Repository;
using Xunit;

namespace MDD4All.MCP4EA.Server.Tests
{
    // How the EA server treats paths of models. These tests do not start Enterprise Architect.
    public class ProjectSourceTests
    {
        [Fact]
        public void OpenProject_RelativePath_Throws()
        {
            using EaComRepository repository = new EaComRepository();

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => repository.OpenProject("Model.eapx"));

            Assert.Contains("not a full path", exception.Message);
        }

        [Fact]
        public void OpenProject_MissingFile_Throws()
        {
            using EaComRepository repository = new EaComRepository();
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".eapx");

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => repository.OpenProject(path));

            Assert.Contains("does not exist", exception.Message);
        }

        [Fact]
        public void ListAvailableProjects_ReturnsFullPathsOfModelFiles()
        {
            DirectoryInfo directory = Directory.CreateTempSubdirectory("mcp4ea");

            try
            {
                string eap = Path.Combine(directory.FullName, "First.eap");
                string eapx = Path.Combine(directory.FullName, "Second.EAPX");
                File.WriteAllText(eap, string.Empty);
                File.WriteAllText(eapx, string.Empty);
                File.WriteAllText(Path.Combine(directory.FullName, "Notes.txt"), string.Empty);
                using EaComRepository repository = new EaComRepository();

                IReadOnlyList<string> projects = repository.ListAvailableProjects(directory.FullName + Path.DirectorySeparatorChar);

                Assert.Equal(2, projects.Count);
                Assert.Contains(eap, projects);
                Assert.Contains(eapx, projects);
            }
            finally
            {
                directory.Delete(true);
            }
        }
    }
}
