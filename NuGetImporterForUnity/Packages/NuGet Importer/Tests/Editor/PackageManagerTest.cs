using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using kumaS.NuGetImporter.Editor.DataClasses;
using kumaS.NuGetImporter.Editor.PackageOperation;

using NUnit.Framework;

using UnityEngine;
using UnityEngine.TestTools;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class PackageManagerTest
    {
        private InstalledPackages _originalInstalled;
        private KeyValuePair<CaseInsensitiveString, Catalog>[] _originalInstalledCatalog;
        private HttpClient _originalClient;
        private TimeSpan _originalRetryInterval;

        [SetUp]
        public void SetUp()
        {
            _originalClient = NuGet._client;
            _originalRetryInterval = NuGet._retryInterval;
            NuGet._retryInterval = TimeSpan.Zero;
            _originalInstalled = PackageManager.installed;
            _originalInstalledCatalog = PackageManager.installedCatalog.ToArray();
            PackageManager.installedCatalog.Clear();
            NuGet.DeleteCache();
        }

        [TearDown]
        public void TearDown()
        {
            NuGet._client = _originalClient;
            NuGet._retryInterval = _originalRetryInterval;
            PackageManager.installed = _originalInstalled;
            PackageManager.installedCatalog.Clear();
            foreach (KeyValuePair<CaseInsensitiveString, Catalog> catalog in _originalInstalledCatalog)
            {
                PackageManager.installedCatalog.Add(catalog.Key, catalog.Value);
            }

            NuGet.DeleteCache();
        }

        [UnityTest]
        public IEnumerator CatalogsOfInstalledPackagesAreRegisteredByPackageId()
        {
            // As in the response of NuGet, nuget_id of a catalog is a URL, not the package ID.
            var catalogA = new Catalog { nuget_id = "https://example.com/test.a/index.json" };
            var catalogB = new Catalog { nuget_id = "https://example.com/test.b/index.json" };
            NuGet.CatalogCache.Add("Test.A", catalogA);
            NuGet.CatalogCache.Add("Test.B", catalogB);
            PackageManager.installed = new InstalledPackages
            {
                Package = new List<Package>
                {
                    new Package { ID = "Test.A", Version = "1.0.0" },
                    new Package { ID = "Test.B", Version = "1.0.0" }
                }
            };

            yield return PackageManager.LoadInstalledCatalogs().AsEnumerator();

            Assert.That(
                PackageManager.InstalledCatalog,
                Is.EquivalentTo(new Dictionary<CaseInsensitiveString, Catalog> { { "Test.A", catalogA }, { "Test.B", catalogB } })
            );
        }

        [UnityTest]
        public IEnumerator CatalogsAreRegisteredEvenIfAnotherCatalogCannotBeObtained()
        {
            FailAllRequests();
            var catalog = new Catalog();
            NuGet.CatalogCache.Add("Test.Obtained", catalog);
            PackageManager.installed = new InstalledPackages
            {
                Package = new List<Package>
                {
                    new Package { ID = "Test.Failed", Version = "1.0.0" },
                    new Package { ID = "Test.Obtained", Version = "1.0.0" }
                }
            };
            LogAssert.Expect(LogType.Warning, new Regex(@"Failed to get the information of Test\.Failed\."));

            yield return PackageManager.LoadInstalledCatalogs().AsEnumerator();

            Assert.That(
                PackageManager.InstalledCatalog,
                Is.EquivalentTo(new Dictionary<CaseInsensitiveString, Catalog> { { "Test.Obtained", catalog } })
            );
        }

        [UnityTest]
        public IEnumerator PackagesWithoutDirectoryAreFoundEvenIfAllRequestsFail()
        {
            FailAllRequests();
            // Use a directory that already exists, so that this test does not change Packages.
            var directoryName = Path.GetFileName(Directory.GetDirectories("Packages").First());
            var placed = new Package { ID = directoryName.ToUpperInvariant(), Version = "1.0.0" };
            var notPlaced = new Package { ID = "Test.NotPlaced", Version = "1.0.0" };
            var installedPackages = new InstalledPackages { Package = new List<Package> { placed, notPlaced } };
            var noPackages = new InstalledPackages { Package = new List<Package>() };

            Task<Package[]> brokenPackages = PackageManager.FindBrokenPackages(
                new ReadOnlyControlledPackages(installedPackages, noPackages, noPackages)
            );
            yield return brokenPackages.AsEnumerator();

            Assert.That(brokenPackages.Result, Is.EqualTo(new[] { notPlaced }));
        }

        [UnityTest]
        public IEnumerator PackageAndVersionAreShownWhenTheVersionDoesNotExist()
        {
            AddCatalog(new Catalogentry { id = "Test.Package", version = "1.0.0" });

            Task<string> installPath = new UPMPathSolver().InstallPath("Test.Package", "2.0.0");
            yield return installPath.AsEnumerator(false);

            Assert.That(installPath.Exception?.InnerException?.Message, Is.EqualTo("Test.Package does not have version 2.0.0."));
        }

        [UnityTest]
        public IEnumerator OnlyPackagesRequiringLicenseAcceptanceAreFound()
        {
            var licensed = new Catalogentry { id = "Test.Licensed", version = "1.0.0", requireLicenseAcceptance = true };
            AddCatalog(licensed);
            AddCatalog(new Catalogentry { id = "Test.Free", version = "1.0.0" });

            Task<Catalogentry[]> entries = OperatePackage.FindEntriesRequiringLicenseAcceptance(
                new[]
                {
                    new Package { ID = "Test.Licensed", Version = "1.0.0" },
                    new Package { ID = "Test.Free", Version = "1.0.0" }
                }
            );
            yield return entries.AsEnumerator();

            Assert.That(entries.Result, Is.EqualTo(new[] { licensed }));
        }

        [Test]
        public void RestOfTheTaskRunsOnTheMainThreadWhileWaiting()
        {
            var endedThreadId = 0;

            async Task Continue()
            {
                await Task.Run(() => { });
                // Yield always leaves the rest to the main thread, even if the task before it has already ended.
                await Task.Yield();
                endedThreadId = Thread.CurrentThread.ManagedThreadId;
            }

            PackageManager.WaitOnMainThread(Continue());

            Assert.That(endedThreadId, Is.EqualTo(Thread.CurrentThread.ManagedThreadId));
        }

        [Test]
        public void ExceptionOfTheTaskIsThrownAfterWaiting()
        {
            async Task Fail()
            {
                await Task.Yield();
                throw new InvalidOperationException("Test");
            }

            Assert.That(
                () => PackageManager.WaitOnMainThread(Fail()),
                Throws.InvalidOperationException.With.Message.EqualTo("Test")
            );
        }

        [Test]
        public void WaitContinuesEvenIfOtherCodeFails()
        {
            var isEnded = false;

            async Task Continue()
            {
                await Task.Yield();
                isEnded = true;
            }

            SynchronizationContext.Current.Post(_ => throw new InvalidOperationException("Other code"), null);
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: Other code");

            PackageManager.WaitOnMainThread(Continue());

            Assert.That(isEnded, Is.True);
        }

        [Test]
        public void DataPathCanBeReadFromOtherThreads()
        {
            Assert.That(Task.Run(() => PackageManager.DataPath).Result, Is.EqualTo(Application.dataPath));
        }

        private static void AddCatalog(Catalogentry entry)
        {
            NuGet.CatalogCache.Add(
                entry.id,
                new Catalog { items = new[] { new Item { items = new[] { new Item1 { catalogEntry = entry } } } } }
            );
        }

        private static void FailAllRequests()
        {
            var client = new HttpClient();
            client.Dispose();
            NuGet._client = client;
        }
    }
}
