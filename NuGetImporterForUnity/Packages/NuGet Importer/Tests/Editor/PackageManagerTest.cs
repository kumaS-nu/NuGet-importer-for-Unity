using System.Collections;
using System.Collections.Generic;
using System.Linq;

using kumaS.NuGetImporter.Editor.DataClasses;

using NUnit.Framework;

using UnityEngine.TestTools;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class PackageManagerTest
    {
        private InstalledPackages _originalInstalled;
        private KeyValuePair<CaseInsensitiveString, Catalog>[] _originalInstalledCatalog;

        [SetUp]
        public void SetUp()
        {
            _originalInstalled = PackageManager.installed;
            _originalInstalledCatalog = PackageManager.installedCatalog.ToArray();
            PackageManager.installedCatalog.Clear();
            NuGet.DeleteCache();
        }

        [TearDown]
        public void TearDown()
        {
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
    }
}
