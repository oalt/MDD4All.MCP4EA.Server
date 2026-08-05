using System;
using System.Collections.Generic;
using System.IO;
using MDD4All.MCP4EA.DataModels.Contracts.Mapping;
using MDD4All.MCP4EA.EaServer.Repository;

namespace MDD4All.MCP4EA.Server.Tests
{
    // Shared across every test class in the "EA Project" collection (see
    // EaProjectCollection): opens one fresh, disposable copy of the empty
    // starter project through EaComRepository and keeps it open for the
    // whole test run, since starting Enterprise Architect is expensive.
    // Each test method still gets its own isolated scratch package via
    // CreateScratchPackage, so tests do not interfere with each other.
    public class EaProjectFixture : IDisposable
    {
        private const string OriginalDatabaseFileName = "Empty.eapx";

        private const string WorkingCopyFileName = "Empty.Test.eapx";

        public string DatabasePath { get; }

        public EaComRepository Repository { get; }

        public string RootPackageGuid { get; }

        public EaProjectFixture()
        {
            string assetsDirectory = Path.Combine(AppContext.BaseDirectory, "Assets");
            string originalDatabasePath = Path.Combine(assetsDirectory, OriginalDatabaseFileName);

            DatabasePath = Path.Combine(assetsDirectory, WorkingCopyFileName);
            File.Copy(originalDatabasePath, DatabasePath, overwrite: true);

            Repository = new EaComRepository();
            Repository.OpenProject(DatabasePath);

            IReadOnlyList<ChildReference> rootPackages = Repository.GetRootPackages();
            if (rootPackages.Count == 0)
            {
                throw new InvalidOperationException($"Test project '{DatabasePath}' has no root package.");
            }

            RootPackageGuid = rootPackages[0].Guid;
        }

        public string CreateScratchPackage(string name)
        {
            string result;

            PackageInfo package = Repository.CreatePackage(RootPackageGuid, name);
            result = package.Guid;

            return result;
        }

        public void Dispose()
        {
            Repository.Dispose();
        }
    }
}
