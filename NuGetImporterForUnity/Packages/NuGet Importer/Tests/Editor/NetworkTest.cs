using System;
using System.Collections;
using System.Threading.Tasks;

using kumaS.NuGetImporter.Editor.PackageOperation;

using NUnit.Framework;

using UnityEngine.TestTools;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class NetworkTest
    {
        [UnityTest]
        public IEnumerator SearchPackage()
        {
            Task<DataClasses.SearchResult> task = NuGet.SearchPackage();
            yield return task.AsEnumerator();
            Assert.That(true);
        }

        [UnityTest]
        public IEnumerator GetCatalog()
        {
            Task<DataClasses.SearchResult> task = NuGet.SearchPackage();
            yield return task.AsEnumerator();
            Task<DataClasses.Catalog> task1 = NuGet.GetCatalog(task.Result.data[0].id);
            yield return task1.AsEnumerator();
            Assert.That(true);
        }

        [UnityTest]
        public IEnumerator GetPackageFilesReturnsOnlyFiles()
        {
            // The entries of this package also contain folders such as "lib/".
            Task<string[]> task = NuGet.GetPackageFiles("Grpc.AspNetCore", "2.85.0");
            yield return task.AsEnumerator();
            Assert.That(task.Result, Does.Contain("lib/net10.0/_._"));
            Assert.That(task.Result, Has.None.EndsWith("/"));
        }

        [UnityTest]
        public IEnumerator GetPackageFilesThrowsForVersionThatDoesNotExist()
        {
            Task<string[]> task = NuGet.GetPackageFiles("Npgsql", "0.0.0-none");
            yield return task.AsEnumerator(false);
            Assert.That(task.Exception?.InnerException, Is.TypeOf<ArgumentException>());
        }

        [UnityTest]
        public IEnumerator CheckCompatibilityCancelsForPackagesWithoutUsableLibraries()
        {
            Task<DataClasses.OperationResult?> task = OperatePackage.CheckCompatibility(new[]
            {
                new DataClasses.Package { ID = "Npgsql", Version = "8.0.3" },
                new DataClasses.Package { ID = "Npgsql", Version = "11.0.0" }
            });
            yield return task.AsEnumerator();
            Assert.That(task.Result.HasValue, Is.True);
            Assert.That(task.Result.Value.State, Is.EqualTo(DataClasses.OperationState.Cancel));
            Assert.That(task.Result.Value.Message, Does.Contain("Npgsql 11.0.0 (only for net10.0)"));
            Assert.That(task.Result.Value.Message, Does.Not.Contain("8.0.3"));
        }

        [UnityTest]
        public IEnumerator CheckCompatibilityPassesPackagesWithUsableLibrariesOrWithoutLibraries()
        {
            Task<DataClasses.OperationResult?> task = OperatePackage.CheckCompatibility(new[]
            {
                new DataClasses.Package { ID = "Npgsql", Version = "8.0.3" },
                new DataClasses.Package { ID = "Microsoft.CodeAnalysis.BannedApiAnalyzers", Version = "3.3.4" },
                new DataClasses.Package { ID = "Microsoft.MixedReality.Unity.FrozenWorld.Engine", Version = "1.1.1" },
                new DataClasses.Package { ID = "SkiaSharp.NativeAssets.Android", Version = "4.159.0" }
            });
            yield return task.AsEnumerator();
            Assert.That(task.Result.HasValue, Is.False);
        }

        [UnityTest]
        public IEnumerator GetIcon()
        {
            Task<DataClasses.SearchResult> task = NuGet.SearchPackage();
            yield return task.AsEnumerator();
            Task task1 = PackageDataExtensionToGUI.GetIcon(task.Result.data[0]);
            yield return task1.AsEnumerator();
            Assert.That(true);
        }

        // Changing NuGetImporterSettings.Timeout saves the settings file, so the ChangeTimeout tests call NuGet.SetTimeout directly.
        [UnityTest]
        public IEnumerator ChangeTimeout1()
        {
            _ = NuGet.SetTimeout(TimeSpan.FromSeconds(300));
            var task = Task.Delay(1000);
            yield return task.AsEnumerator();
            Task<DataClasses.SearchResult> task1 = NuGet.SearchPackage();
            yield return task1.AsEnumerator();
            _ = NuGet.SetTimeout(TimeSpan.FromSeconds(NuGetImporterSettings.Instance.Timeout));
            var task2 = Task.Delay(1000);
            yield return task2.AsEnumerator();
            Task<DataClasses.Catalog> task3 = NuGet.GetCatalog(task1.Result.data[0].id);
            yield return task3.AsEnumerator();
            Assert.That(true);
        }

        [UnityTest]
        public IEnumerator ChangeTimeout2()
        {
            _ = NuGet.SetTimeout(TimeSpan.FromSeconds(300));
            var task = Task.Delay(1000);
            yield return task.AsEnumerator();
            Task<DataClasses.SearchResult> task1 = NuGet.SearchPackage();
            yield return task1.AsEnumerator();
            _ = NuGet.SetTimeout(TimeSpan.FromSeconds(NuGetImporterSettings.Instance.Timeout));
            Task<DataClasses.Catalog> task2 = NuGet.GetCatalog(task1.Result.data[0].id);
            yield return task2.AsEnumerator();
            Assert.That(true);
        }

        [UnityTest]
        public IEnumerator ChangeTimeout3()
        {
            _ = NuGet.SetTimeout(TimeSpan.FromSeconds(300));
            var task = Task.Delay(1000);
            yield return task.AsEnumerator();
            Task<DataClasses.SearchResult> task1 = NuGet.SearchPackage();
            _ = NuGet.SetTimeout(TimeSpan.FromSeconds(NuGetImporterSettings.Instance.Timeout));
            yield return task1.AsEnumerator();
            Task<DataClasses.Catalog> task2 = NuGet.GetCatalog(task1.Result.data[0].id);
            yield return task2.AsEnumerator();
            Assert.That(true);
        }

        [UnityTest]
        public IEnumerator InitializeAPIEndPointDoesNotThrowAfterRequest()
        {
            NuGet.DeleteCache();
            Task<DataClasses.SearchResult> task = NuGet.SearchPackage();
            yield return task.AsEnumerator();
            NuGet.InitializeAPIEndPoint();
            var task1 = Task.Delay(1000);
            yield return task1.AsEnumerator();
            Assert.That(true);
        }
    }
}
