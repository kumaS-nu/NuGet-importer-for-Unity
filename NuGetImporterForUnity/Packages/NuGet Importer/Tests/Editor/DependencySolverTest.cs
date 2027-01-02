using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using kumaS.NuGetImporter.Editor.DataClasses;

using NUnit.Framework;

using UnityEngine.TestTools;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class DependencySolverTest
    {
        /*         Dependency Table
        * -------------------------------------
        * A 1.0.0       →
        * A 1.1.0-alpha →
        * A 2.0.0       →
        * -------------------------------------
        * B 1.0.0       → C 1.0.0
        * C 1.0.0       →
        * B 1.1.0-alpha → C 1.1.0-alpha
        * C 1.1.0-alpha →
        * B 2.0.0       → C 1.1.0-alpha
        * -------------------------------------
        * D 1.0.0       → E 1.0.0    F 1.0.0
        * E 1.0.0       → F 1.1.0-alpha
        * F 1.1.0-alpha →
        * D 1.1.0-alpha → E 2.0.0
        * E 1.1.0-alpha → F 1.1.0-alpha
        * E 2.0.0       →
        * F 2.0.0       →
        * -------------------------------------
        * G 1.0.0       → H 1.0.0
        * H 1.0.0       → I 1.0.0
        * I 1.0.0       → G 2.0.0
        * H 2.0.0       → I 2.0.0
        * I 2.0.0       → G 2.0.0
        * -------------------------------------
        * J 1.0.0       → K [1.0.0,2.0.0)    L [1.0.0]
        * L 1.0.0       → K (1.0.0,2.0.0]
        * K 1.0.0       →
        * K 1.1.0-alpha →
        * K 2.0.0       →
        * -------------------------------------
        * M 1.0.0       → C (empty range)
        * -------------------------------------
        * N 1.0.0       → c 1.0.0    B 1.0.0
        * (c is another spelling of C)
        */

        #region SetUp

        [OneTimeSetUp]
        public void SetUp()
        {
            NuGet.DeleteCache();
            NuGet.CatalogCache.Add("A", MakeCatalog("A", null, null, null));
            NuGet.CatalogCache.Add("B", MakeCatalog("B",
                new (string, string)[] { ("C", "1.0.0") },
                new (string, string)[] { ("C", "1.1.0-alpha") },
                new (string, string)[] { ("C", "1.1.0-alpha") }
            ));
            NuGet.CatalogCache.Add("C", MakeCatalog("C", null, null, null));
            NuGet.CatalogCache.Add("D", MakeCatalog("D",
                new (string, string)[] { ("E", "1.0.0"), ("F", "1.0.0") },
                new (string, string)[] { ("E", "2.0.0") },
                null
            ));
            NuGet.CatalogCache.Add("E", MakeCatalog("E",
                new (string, string)[] { ("F", "1.1.0-alpha") },
                new (string, string)[] { ("F", "1.1.0-alpha") },
                null
            ));
            NuGet.CatalogCache.Add("F", MakeCatalog("F", null, null, null));
            NuGet.CatalogCache.Add("G", MakeCatalog("G",
                 new (string, string)[] { ("H", "1.0.0") },
                 null, null
            ));
            NuGet.CatalogCache.Add("H", MakeCatalog("H",
                 new (string, string)[] { ("I", "1.0.0") },
                 null,
                 new (string, string)[] { ("I", "2.0.0") }
            ));
            NuGet.CatalogCache.Add("I", MakeCatalog("I",
                 new (string, string)[] { ("G", "2.0.0") },
                 null,
                 new (string, string)[] { ("G", "2.0.0") }
            ));
            NuGet.CatalogCache.Add("J", MakeCatalog("J",
                 new (string, string)[] { ("K", "[1.0.0,2.0.0)"), ("L", "[1.0.0]") },
                 null, null
            ));
            NuGet.CatalogCache.Add("K", MakeCatalog("K", null, null, null));
            NuGet.CatalogCache.Add("L", MakeCatalog("L",
                 new (string, string)[] { ("K", "(1.0.0,2.0.0]") },
                 null, null
            ));
            NuGet.CatalogCache.Add("M", MakeCatalog("M",
                 new (string, string)[] { ("C", "") },
                 null, null
            ));
            NuGet.CatalogCache.Add("N", MakeCatalog("N",
                 new (string, string)[] { ("c", "1.0.0"), ("B", "1.0.0") },
                 null, null
            ));
            NuGet.CatalogCache.Add("c", MakeCatalog("C", null, null, null));
        }

        private Catalog MakeCatalog(string id, (string id, string range)[] dependency1, (string id, string range)[] dependency1a, (string id, string range)[] dependency2)
        {
            var catalog = new Catalog
            {
                items = new Item[1]
            };
            catalog.items[0] = new Item
            {
                items = new Item1[3]
            };
            for (var i = 0; i < 3; i++)
            {
                catalog.items[0].items[i] = new Item1
                {
                    catalogEntry = new Catalogentry
                    {
                        id = id,
                        dependencyGroups = new Dependencygroup[2]
                    }
                };
                catalog.items[0].items[i].catalogEntry.dependencyGroups[0] = new Dependencygroup
                {
                    targetFramework = ".NETFramework4.6"
                };
                catalog.items[0].items[i].catalogEntry.dependencyGroups[1] = new Dependencygroup
                {
                    targetFramework = ".NETStandard2.0"
                };
            }

            catalog.items[0].items[0].catalogEntry.version = "1.0.0";
            catalog.items[0].items[1].catalogEntry.version = "1.1.0-alpha";
            catalog.items[0].items[2].catalogEntry.version = "2.0.0";

            for (var i = 0; i < 2; i++)
            {
                if (dependency1 != null)
                {
                    catalog.items[0].items[0].catalogEntry.dependencyGroups[i].dependencies = new Dependency[dependency1.Length];
                    for (var j = 0; j < dependency1.Length; j++)
                    {
                        catalog.items[0].items[0].catalogEntry.dependencyGroups[i].dependencies[j] = new Dependency
                        {
                            id = dependency1[j].id,
                            range = dependency1[j].range
                        };
                    }
                }
                else
                {
                    catalog.items[0].items[0].catalogEntry.dependencyGroups[i].dependencies = new Dependency[0];
                }

                if (dependency1a != null)
                {
                    catalog.items[0].items[1].catalogEntry.dependencyGroups[i].dependencies = new Dependency[dependency1a.Length];
                    for (var j = 0; j < dependency1a.Length; j++)
                    {
                        catalog.items[0].items[1].catalogEntry.dependencyGroups[i].dependencies[j] = new Dependency
                        {
                            id = dependency1a[j].id,
                            range = dependency1a[j].range
                        };
                    }
                }
                else
                {
                    catalog.items[0].items[1].catalogEntry.dependencyGroups[i].dependencies = new Dependency[0];
                }

                if (dependency2 != null)
                {
                    catalog.items[0].items[2].catalogEntry.dependencyGroups[i].dependencies = new Dependency[dependency2.Length];
                    for (var j = 0; j < dependency2.Length; j++)
                    {
                        catalog.items[0].items[2].catalogEntry.dependencyGroups[i].dependencies[j] = new Dependency
                        {
                            id = dependency2[j].id,
                            range = dependency2[j].range
                        };
                    }
                }
                else
                {
                    catalog.items[0].items[2].catalogEntry.dependencyGroups[i].dependencies = new Dependency[0];
                }
            }

            return catalog;
        }

        #endregion

        #region Test of FindRequiredPackages Suit

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest01SuitZero()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("A", "1.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest02SuitZero()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("A", "2.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest03SuitZeroPreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("A", "1.0.0", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest04SuitZeroPreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("A", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest05SuitOne()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "1.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.0.0" };
            expected[1] = new Package { ID = "C", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest06SuitOne()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "2.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "2.0.0" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest07SuitOnePreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest08SuitOnePreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "2.0.0", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "2.0.0" };
            expected[1] = new Package { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest09SuitZeroOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "2.0.0", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[3];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };
            expected[1] = new Package { ID = "B", Version = "2.0.0" };
            expected[2] = new Package { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest10SuitTwo()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[3];
            expected[0] = new Package { ID = "D", Version = "1.0.0" };
            expected[1] = new Package { ID = "E", Version = "1.0.0" };
            expected[2] = new Package { ID = "F", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest11SuitTwoPreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.0.0", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[3];
            expected[0] = new Package { ID = "D", Version = "1.0.0" };
            expected[1] = new Package { ID = "E", Version = "1.1.0-alpha" };
            expected[2] = new Package { ID = "F", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest12SuitTwoPreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package { ID = "D", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest13SuitTwoPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "1.0.0", AllowedVersions = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package { ID = "D", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest14SuitCircular()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("G", "1.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator(false);

            Assert.That(task.Exception.InnerExceptions.First(), Is.TypeOf(typeof(ArgumentException)));
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest15SuitNo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "F", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "F", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator(false);

            Assert.That(task.Exception.InnerException, Is.TypeOf(typeof(InvalidOperationException)));
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest16SuitNo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator(false);

            Assert.That(task.Exception.InnerException, Is.TypeOf(typeof(InvalidOperationException)));
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTestNoStableInMergedRange()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("J", "1.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator(false);

            Assert.That(task.Exception.InnerException, Is.TypeOf(typeof(InvalidOperationException)));
            Assert.That(task.Exception.InnerException.Message, Does.StartWith("Found dependency conflict."));
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTestPreReleaseInMergedRange()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("J", "1.0.0", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[3];
            expected[0] = new Package { ID = "J", Version = "1.0.0" };
            expected[1] = new Package { ID = "K", Version = "1.1.0-alpha" };
            expected[2] = new Package { ID = "L", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTestEmptyRange()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("M", "1.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package { ID = "M", Version = "1.0.0" };
            expected[1] = new Package { ID = "C", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        #endregion

        #region Test of FindRequiredPackages Highest

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest17HighestZero()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("A", "1.0.0", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest18HighestZero()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("A", "2.0.0", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest19HighestZeroPreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("A", "1.0.0", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest20HighestZeroPreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("A", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest21HighestOne()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "1.0.0", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.0.0" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest22HighestOne()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "2.0.0", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "2.0.0" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest23HighestOnePreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest24HighestOnePreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "2.0.0", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "2.0.0" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest25HighestZeroOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "2.0.0", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[3];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };
            expected[1] = new Package { ID = "B", Version = "2.0.0" };
            expected[2] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest26HighestTwo()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.0.0", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[3];
            expected[0] = new Package { ID = "D", Version = "1.0.0" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };
            expected[2] = new Package { ID = "F", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest27HighestTwoPreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.0.0", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[3];
            expected[0] = new Package { ID = "D", Version = "1.0.0" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };
            expected[2] = new Package { ID = "F", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest28HighestTwoPreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "D", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest29HighestTwoPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "1.0.0", AllowedVersions = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "D", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest30HighestCircular()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("G", "1.0.0", controlledPackages, true, VersionSelectMethod.Highest);

            yield return task.AsEnumerator(false);

            Assert.That(task.Exception.InnerExceptions.First(), Is.TypeOf(typeof(ArgumentException)));
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest31HighestNo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Highest);

            yield return task.AsEnumerator(false);

            Assert.That(task.Exception.InnerException, Is.TypeOf(typeof(InvalidOperationException)));
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest32HighestNo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.0.0", controlledPackages, true, VersionSelectMethod.Highest);

            yield return task.AsEnumerator(false);

            Assert.That(task.Exception.InnerException, Is.TypeOf(typeof(InvalidOperationException)));
        }

        #endregion

        #region Test of FindRequiredPackages Lowest

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest33LowestZero()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("A", "1.0.0", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest34LowestZero()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("A", "2.0.0", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest35LowestZeroPreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("A", "1.0.0", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest36LowestZeroPreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("A", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest37LowestOne()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "1.0.0", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.0.0" };
            expected[1] = new Package { ID = "C", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest38LowestOne()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "2.0.0", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "2.0.0" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest39LowestOnePreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest40LowestOnePreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "2.0.0", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "2.0.0" };
            expected[1] = new Package { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest41LowestZeroOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("B", "2.0.0", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[3];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };
            expected[1] = new Package { ID = "B", Version = "2.0.0" };
            expected[2] = new Package { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest42LowestTwo()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.0.0", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[3];
            expected[0] = new Package { ID = "D", Version = "1.0.0" };
            expected[1] = new Package { ID = "E", Version = "1.0.0" };
            expected[2] = new Package { ID = "F", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest43LowestTwoPreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.0.0", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[3];
            expected[0] = new Package { ID = "D", Version = "1.0.0" };
            expected[1] = new Package { ID = "E", Version = "1.0.0" };
            expected[2] = new Package { ID = "F", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest44LowestTwoPreRelease()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "D", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest45LowestTwoPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "1.0.0", AllowedVersions = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "D", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest46LowestSuitCircular()
        {
            SetNoInstalled();

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("G", "1.0.0", controlledPackages, true, VersionSelectMethod.Lowest);

            yield return task.AsEnumerator(false);

            Assert.That(task.Exception.InnerExceptions.First(), Is.TypeOf(typeof(ArgumentException)));
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest47LowestNo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "F", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "F", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.0.0", controlledPackages, true, VersionSelectMethod.Lowest);

            yield return task.AsEnumerator(false);

            Assert.That(task.Exception.InnerException, Is.TypeOf(typeof(InvalidOperationException)));
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesTest48LowestNo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.0.0", controlledPackages, true, VersionSelectMethod.Lowest);

            yield return task.AsEnumerator(false);

            Assert.That(task.Exception.InnerException, Is.TypeOf(typeof(InvalidOperationException)));
        }

        #endregion

        #region Test of FindRequiredPackagesWhenChangeVersion Suit

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest01SuitZero()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("A", "2.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest02SuitZero()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("A", "2.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest03SuitZeroPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("A", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest04SuitOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "2.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "2.0.0" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest05SuitOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "2.0.0", AllowedVersions = "[2.0.0]" },
                new Package { ID = "C", Version = "1.1.0-alpha", AllowedVersions = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "2.0.0", AllowedVersions = "[2.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("C", "2.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "2.0.0" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest06SuitOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest07SuitOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest08SuitOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "2.0.0", AllowedVersions = "[2.0.0]" },
                new Package { ID = "C", Version = "1.1.0-alpha", AllowedVersions = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "2.0.0", AllowedVersions = "[2.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest09SuitTwo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "D", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" },
                new Package { ID = "E", Version = "2.0.0", AllowedVersions = "2.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "D", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("D", "1.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[3];
            expected[0] = new Package { ID = "D", Version = "1.0.0" };
            expected[1] = new Package { ID = "E", Version = "1.0.0" };
            expected[2] = new Package { ID = "F", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest10SuitTwoPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "D", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "E", Version = "1.0.0", AllowedVersions = "1.0.0" },
                new Package { ID = "F", Version = "1.1.0-alpha", AllowedVersions = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "D", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("D", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package { ID = "D", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest11SuitTwoPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "2.0.0", AllowedVersions = "2.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "2.0.0", AllowedVersions = "2.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("D", "1.0.0", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[3];
            expected[0] = new Package { ID = "D", Version = "1.0.0" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };
            expected[2] = new Package { ID = "F", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest12SuitNo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "2.0.0", controlledPackages, false, VersionSelectMethod.Suit);

            yield return task.AsEnumerator(false);

            Assert.That(task.Exception.InnerException, Is.TypeOf(typeof(InvalidOperationException)));
        }

        [UnityTest]
        public IEnumerator InstalledPackageCanBeChangedToVersionPublishedAfterStartup()
        {
            SetNoInstalled();
            PackageManager.installed.Package.Add(new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" });
            PackageManager.rootPackage.Package.Add(new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" });
            Catalog catalogAtStartup = MakeCatalog("A", null, null, null);
            catalogAtStartup.items[0].items = catalogAtStartup.items[0].items.Take(1).ToArray();
            PackageManager.installedCatalog["A"] = catalogAtStartup;

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("A", "2.0.0", controlledPackages, true, VersionSelectMethod.Suit);

            // Remove the catalog before checking the result, so that it does not remain when the test fails.
            yield return task.AsEnumerator(false);
            PackageManager.installedCatalog.Remove("A");

            IsEqual(task.Result, new[] { new Package { ID = "A", Version = "2.0.0" } });
        }

        #endregion

        #region Test of FindRequiredPackagesWhenChangeVersion Highest

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest13HighestZero()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("A", "2.0.0", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest14HighestZero()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("A", "2.0.0", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest15HighestZeroPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("A", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest16HighestOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "2.0.0", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "2.0.0" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest17HighestOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "2.0.0", AllowedVersions = "[2.0.0]" },
                new Package { ID = "C", Version = "1.1.0-alpha", AllowedVersions = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "2.0.0", AllowedVersions = "[2.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("C", "2.0.0", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "2.0.0" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest18HighestOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest19HighestOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest20HighestOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "2.0.0", AllowedVersions = "[2.0.0]" },
                new Package { ID = "C", Version = "1.1.0-alpha", AllowedVersions = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "2.0.0", AllowedVersions = "[2.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest21HighestTwo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "D", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" },
                new Package { ID = "E", Version = "2.0.0", AllowedVersions = "2.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "D", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("D", "1.0.0", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[3];
            expected[0] = new Package { ID = "D", Version = "1.0.0" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };
            expected[2] = new Package { ID = "F", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest22HighestTwoPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "D", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "E", Version = "1.0.0", AllowedVersions = "1.0.0" },
                new Package { ID = "F", Version = "1.1.0-alpha", AllowedVersions = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "D", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("D", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "D", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest23HighestTwoPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "2.0.0", AllowedVersions = "2.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "2.0.0", AllowedVersions = "2.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("D", "1.0.0", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[3];
            expected[0] = new Package { ID = "D", Version = "1.0.0" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };
            expected[2] = new Package { ID = "F", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest24HighestNo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "2.0.0", controlledPackages, false, VersionSelectMethod.Highest);

            yield return task.AsEnumerator(false);

            Assert.That(task.Exception.InnerException, Is.TypeOf(typeof(InvalidOperationException)));
        }

        #endregion

        #region Test of FindRequiredPackagesWhenChangeVersion Lowest

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest25LowestZero()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("A", "2.0.0", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest26LowestZero()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("A", "2.0.0", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest27LowestZeroPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "A", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("A", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest28LowestOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "2.0.0", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "2.0.0" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest29LowestOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "2.0.0", AllowedVersions = "[2.0.0]" },
                new Package { ID = "C", Version = "1.1.0-alpha", AllowedVersions = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "2.0.0", AllowedVersions = "[2.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("C", "2.0.0", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "2.0.0" };
            expected[1] = new Package { ID = "C", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest30LowestOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest31LowestOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest32LowestOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "2.0.0", AllowedVersions = "[2.0.0]" },
                new Package { ID = "C", Version = "1.1.0-alpha", AllowedVersions = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "2.0.0", AllowedVersions = "[2.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest33LowestTwo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "D", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" },
                new Package { ID = "E", Version = "2.0.0", AllowedVersions = "2.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "D", Version = "1.1.0-alpha", AllowedVersions = "[1.1.0-alpha]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("D", "1.0.0", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[3];
            expected[0] = new Package { ID = "D", Version = "1.0.0" };
            expected[1] = new Package { ID = "E", Version = "1.0.0" };
            expected[2] = new Package { ID = "F", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest34LowestTwoPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "D", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "E", Version = "1.0.0", AllowedVersions = "1.0.0" },
                new Package { ID = "F", Version = "1.1.0-alpha", AllowedVersions = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "D", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("D", "1.1.0-alpha", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package { ID = "D", Version = "1.1.0-alpha" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest35LowestTwoPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "2.0.0", AllowedVersions = "2.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "E", Version = "2.0.0", AllowedVersions = "2.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("D", "1.0.0", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[3];
            expected[0] = new Package { ID = "D", Version = "1.0.0" };
            expected[1] = new Package { ID = "E", Version = "2.0.0" };
            expected[2] = new Package { ID = "F", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRequiredPackagesWhenChangeVersionTest36LowestNo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package { ID = "B", Version = "1.0.0", AllowedVersions = "[1.0.0]" },
                new Package { ID = "C", Version = "1.0.0", AllowedVersions = "[1.0.0]" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "2.0.0", controlledPackages, false, VersionSelectMethod.Lowest);

            yield return task.AsEnumerator(false);

            Assert.That(task.Exception.InnerException, Is.TypeOf(typeof(InvalidOperationException)));
        }

        #endregion

        #region Test of FindRemovablePackages Suit

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest01SuitZero()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest02SuitZero()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.1.0-alpha" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest03SuitZeroPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest04SuitOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("B", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package() { ID = "B", Version = "1.0.0" };
            expected[1] = new Package() { ID = "C", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest05SuitOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("C", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[0];

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest06SuitOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.1.0-alpha" },
                new Package() { ID = "C", Version = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.1.0-alpha" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("B", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package() { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package() { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest07SuitOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.1.0-alpha" },
                new Package() { ID = "C", Version = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.1.0-alpha" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("C", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[0];

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest08SuitZeroOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[1];
            expected[0] = new Package() { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest09SuitZeroOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("B", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package() { ID = "B", Version = "1.0.0" };
            expected[1] = new Package() { ID = "C", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest10SuitZeroOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[1];
            expected[0] = new Package() { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest11SuitZeroOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("B", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[2];
            expected[0] = new Package() { ID = "B", Version = "1.0.0" };
            expected[1] = new Package() { ID = "C", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest12SuitTwo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "D", Version = "1.0.0" },
                new Package() { ID = "E", Version = "1.0.0" },
                new Package() { ID = "F", Version = "2.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "D", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("D", controlledPackages, true, VersionSelectMethod.Suit);

            var expected = new Package[3];
            expected[0] = new Package() { ID = "D", Version = "1.0.0" };
            expected[1] = new Package() { ID = "E", Version = "1.0.0" };
            expected[2] = new Package() { ID = "F", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest13SuitTwoPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "D", Version = "1.0.0" },
                new Package() { ID = "E", Version = "1.0.0" },
                new Package() { ID = "F", Version = "2.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "D", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("D", controlledPackages, false, VersionSelectMethod.Suit);

            var expected = new Package[3];
            expected[0] = new Package() { ID = "D", Version = "1.0.0" };
            expected[1] = new Package() { ID = "E", Version = "1.0.0" };
            expected[2] = new Package() { ID = "F", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        #endregion

        #region Test of FindRemovablePackages Highest

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest14HighestZero()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest15HighestZero()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.1.0-alpha" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest16HighestZeroPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest17HighestOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("B", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package() { ID = "B", Version = "1.0.0" };
            expected[1] = new Package() { ID = "C", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest18HighestOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("C", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[0];

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest19HighestOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.1.0-alpha" },
                new Package() { ID = "C", Version = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.1.0-alpha" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("B", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package() { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package() { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest20HighestOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.1.0-alpha" },
                new Package() { ID = "C", Version = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.1.0-alpha" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("C", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[0];

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest21HighestZeroOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[1];
            expected[0] = new Package() { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest22HighestZeroOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("B", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package() { ID = "B", Version = "1.0.0" };
            expected[1] = new Package() { ID = "C", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest23HighestZeroOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[1];
            expected[0] = new Package() { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest24HighestZeroOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("B", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[2];
            expected[0] = new Package() { ID = "B", Version = "1.0.0" };
            expected[1] = new Package() { ID = "C", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest25HighestTwo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "D", Version = "1.0.0" },
                new Package() { ID = "E", Version = "1.0.0" },
                new Package() { ID = "F", Version = "2.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "D", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("D", controlledPackages, true, VersionSelectMethod.Highest);

            var expected = new Package[3];
            expected[0] = new Package() { ID = "D", Version = "1.0.0" };
            expected[1] = new Package() { ID = "E", Version = "1.0.0" };
            expected[2] = new Package() { ID = "F", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest26HighestTwoPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "D", Version = "1.0.0" },
                new Package() { ID = "E", Version = "1.0.0" },
                new Package() { ID = "F", Version = "2.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "D", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("D", controlledPackages, false, VersionSelectMethod.Highest);

            var expected = new Package[3];
            expected[0] = new Package() { ID = "D", Version = "1.0.0" };
            expected[1] = new Package() { ID = "E", Version = "1.0.0" };
            expected[2] = new Package() { ID = "F", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        #endregion

        #region Test of FindRemovablePackages Lowest

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest27LowestZero()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest28LowestZero()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.1.0-alpha" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest29LowestZeroPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[1];
            expected[0] = new Package { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest30LowestOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("B", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package() { ID = "B", Version = "1.0.0" };
            expected[1] = new Package() { ID = "C", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest31LowestOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("C", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[0];

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest32LowestOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.1.0-alpha" },
                new Package() { ID = "C", Version = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.1.0-alpha" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("B", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package() { ID = "B", Version = "1.1.0-alpha" };
            expected[1] = new Package() { ID = "C", Version = "1.1.0-alpha" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest33LowestOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.1.0-alpha" },
                new Package() { ID = "C", Version = "1.1.0-alpha" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "B", Version = "1.1.0-alpha" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("C", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[0];

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest34LowestZeroOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[1];
            expected[0] = new Package() { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest35LowestZeroOne()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("B", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package() { ID = "B", Version = "1.0.0" };
            expected[1] = new Package() { ID = "C", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest36LowestZeroOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[1];
            expected[0] = new Package() { ID = "A", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest37LowestZeroOnePreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" },
                new Package() { ID = "C", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "A", Version = "1.0.0" },
                new Package() { ID = "B", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("B", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[2];
            expected[0] = new Package() { ID = "B", Version = "1.0.0" };
            expected[1] = new Package() { ID = "C", Version = "1.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest38LowestTwo()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "D", Version = "1.0.0" },
                new Package() { ID = "E", Version = "1.0.0" },
                new Package() { ID = "F", Version = "2.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "D", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("D", controlledPackages, true, VersionSelectMethod.Lowest);

            var expected = new Package[3];
            expected[0] = new Package() { ID = "D", Version = "1.0.0" };
            expected[1] = new Package() { ID = "E", Version = "1.0.0" };
            expected[2] = new Package() { ID = "F", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        [UnityTest]
        public IEnumerator FindRemovablePackagesTest39LowestTwoPreRelease()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new List<Package>
            {
                new Package() { ID = "D", Version = "1.0.0" },
                new Package() { ID = "E", Version = "1.0.0" },
                new Package() { ID = "F", Version = "2.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new List<Package>
            {
                new Package() { ID = "D", Version = "1.0.0" }
            });

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            Task<List<Package>> task = DependencySolver.FindRemovablePackages("D", controlledPackages, false, VersionSelectMethod.Lowest);

            var expected = new Package[3];
            expected[0] = new Package() { ID = "D", Version = "1.0.0" };
            expected[1] = new Package() { ID = "E", Version = "1.0.0" };
            expected[2] = new Package() { ID = "F", Version = "2.0.0" };

            yield return task.AsEnumerator();

            IsEqual(task.Result, expected);
        }

        #endregion

        #region Test of IDs that differ only in case

        [UnityTest]
        public IEnumerator DependenciesInDifferentCaseAreMerged()
        {
            SetNoInstalled();

            Task<List<Package>> task = DependencySolver.FindRequiredPackages("N", "1.0.0", PackageManager.ControlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator();

            IsEqual(
                task.Result,
                new[]
                {
                    new Package { ID = "N", Version = "1.0.0" },
                    new Package { ID = "B", Version = "1.0.0" },
                    new Package { ID = "C", Version = "1.0.0" }
                }
            );
        }

        [UnityTest]
        public IEnumerator StandardLibraryInDifferentCaseIsNotRequired()
        {
            SetNoInstalled();
            var library = StandardLibraries.PackageIds.Select(id => id.ToString())
                                           .First(id => id != id.ToUpperInvariant())
                                           .ToUpperInvariant();
            NuGet.CatalogCache["O"] = MakeCatalog("O", new (string, string)[] { (library, "1.0.0"), ("A", "1.0.0") }, null, null);

            Task<List<Package>> task = DependencySolver.FindRequiredPackages("O", "1.0.0", PackageManager.ControlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator();

            IsEqual(
                task.Result,
                new[]
                {
                    new Package { ID = "O", Version = "1.0.0" },
                    new Package { ID = "A", Version = "1.0.0" }
                }
            );
        }

        [UnityTest]
        public IEnumerator IgnoredPackageInDifferentCaseIsNotRequired()
        {
            SetNoInstalled();
            Assume.That(NuGetImporterSettings.Instance.IgnorePackages.Contains("Microsoft.CSharp"));
            NuGet.CatalogCache["P"] = MakeCatalog("P", new (string, string)[] { ("microsoft.csharp", "1.0.0"), ("A", "1.0.0") }, null, null);

            Task<List<Package>> task = DependencySolver.FindRequiredPackages("P", "1.0.0", PackageManager.ControlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator();

            IsEqual(
                task.Result,
                new[]
                {
                    new Package { ID = "P", Version = "1.0.0" },
                    new Package { ID = "A", Version = "1.0.0" }
                }
            );
        }

        [UnityTest]
        public IEnumerator VersionOfRootPackageInDifferentCaseCanBeChanged()
        {
            SetNoInstalled();
            PackageManager.rootPackage.Package.Add(new Package { ID = "c", Version = "1.0.0" });

            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("C", "2.0.0", PackageManager.ControlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator();

            IsEqual(task.Result, new[] { new Package { ID = "C", Version = "2.0.0" } });
        }

        [UnityTest]
        public IEnumerator PackageInDifferentCaseCanBeRemoved()
        {
            SetNoInstalled();
            PackageManager.installed.Package.Add(new Package { ID = "c", Version = "1.0.0" });
            PackageManager.rootPackage.Package.Add(new Package { ID = "c", Version = "1.0.0" });

            Task<List<Package>> task = DependencySolver.FindRemovablePackages("C", PackageManager.ControlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator();

            IsEqual(task.Result, new[] { new Package { ID = "c", Version = "1.0.0" } });
        }

        [UnityTest]
        public IEnumerator DependencyInDifferentCaseIsNotRemoved()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new[]
            {
                new Package { ID = "A", Version = "1.0.0" },
                new Package { ID = "B", Version = "1.0.0" },
                new Package { ID = "c", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new[]
            {
                new Package { ID = "A", Version = "1.0.0" },
                new Package { ID = "B", Version = "1.0.0" }
            });

            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", PackageManager.ControlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator();

            IsEqual(task.Result, new[] { new Package { ID = "A", Version = "1.0.0" } });
        }

        #endregion

        #region Test of packages existing out of control

        // E needs F 1.1.0-alpha or later, so F becomes 2.0.0 if E is resolved.
        [UnityTest]
        public IEnumerator DependenciesOfExistingPackageAreNotRequired()
        {
            SetNoInstalled();
            PackageManager.existingPackage.Package.Add(new Package { ID = "e", Version = "0.0.0" });

            Task<List<Package>> task = DependencySolver.FindRequiredPackages("D", "1.0.0", PackageManager.ControlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator();

            IsEqual(
                task.Result,
                new[]
                {
                    new Package { ID = "D", Version = "1.0.0" },
                    new Package { ID = "F", Version = "1.0.0" }
                }
            );
        }

        // J and L need different versions of K. See FindRequiredPackagesTestNoStableInMergedRange for the case where K does not exist.
        [UnityTest]
        public IEnumerator ExistingPackageDoesNotCauseConflict()
        {
            SetNoInstalled();
            PackageManager.existingPackage.Package.Add(new Package { ID = "K", Version = "0.0.0" });

            Task<List<Package>> task = DependencySolver.FindRequiredPackages("J", "1.0.0", PackageManager.ControlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator();

            IsEqual(
                task.Result,
                new[]
                {
                    new Package { ID = "J", Version = "1.0.0" },
                    new Package { ID = "L", Version = "1.0.0" }
                }
            );
        }

        [UnityTest]
        public IEnumerator ExistingPackageIsNotRequiredWhenChangingVersion()
        {
            SetNoInstalled();
            PackageManager.installed.Package.Add(new Package { ID = "B", Version = "1.0.0" });
            PackageManager.rootPackage.Package.Add(new Package { ID = "B", Version = "1.0.0" });
            PackageManager.existingPackage.Package.Add(new Package { ID = "C", Version = "0.0.0" });

            Task<List<Package>> task = DependencySolver.FindRequiredPackagesWhenChangeVersion("B", "2.0.0", PackageManager.ControlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator();

            IsEqual(task.Result, new[] { new Package { ID = "B", Version = "2.0.0" } });
        }

        // A root package can exist out of control, because a root package skipped in a restoration is kept in the root packages.
        [UnityTest]
        public IEnumerator ExistingPackagesAreNotRequiredWhenCheckingAllPackages()
        {
            SetNoInstalled();
            PackageManager.installed.Package.Add(new Package { ID = "B", Version = "1.0.0" });
            PackageManager.rootPackage.Package.AddRange(new[]
            {
                new Package { ID = "B", Version = "1.0.0" },
                new Package { ID = "E", Version = "1.0.0" }
            });
            PackageManager.existingPackage.Package.AddRange(new[]
            {
                new Package { ID = "C", Version = "0.0.0" },
                new Package { ID = "E", Version = "0.0.0" }
            });

            Task<List<Package>> task = DependencySolver.CheckAllPackage(PackageManager.ControlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator();

            IsEqual(task.Result, new[] { new Package { ID = "B", Version = "1.0.0" } });
        }

        [UnityTest]
        public IEnumerator PackageCanBeRemovedWhenOthersDependOnExistingPackage()
        {
            SetNoInstalled();
            PackageManager.installed.Package.AddRange(new[]
            {
                new Package { ID = "A", Version = "1.0.0" },
                new Package { ID = "J", Version = "1.0.0" },
                new Package { ID = "L", Version = "1.0.0" }
            });
            PackageManager.rootPackage.Package.AddRange(new[]
            {
                new Package { ID = "A", Version = "1.0.0" },
                new Package { ID = "J", Version = "1.0.0" }
            });
            PackageManager.existingPackage.Package.Add(new Package { ID = "K", Version = "0.0.0" });

            Task<List<Package>> task = DependencySolver.FindRemovablePackages("A", PackageManager.ControlledPackages, true, VersionSelectMethod.Suit);

            yield return task.AsEnumerator();

            IsEqual(task.Result, new[] { new Package { ID = "A", Version = "1.0.0" } });
        }

        #endregion

        #region TearDown

        [OneTimeTearDown]
        public void TearDown()
        {
            PackageManager.Load();
        }

        #endregion

        private void IsEqual(IEnumerable<Package> condition, IEnumerable<Package> excepted)
        {
            Assert.That(condition.Count(), Is.EqualTo(excepted.Count()));
            IEnumerable<(CaseInsensitiveString id, string version)> conditionObjects = condition.Select(package => (id: package.ID, version: package.Version));
            (CaseInsensitiveString id, string version)[] exceptedObjects = excepted.Select(package => (id: package.ID, version: package.Version)).ToArray();
            Assert.That(conditionObjects, Is.EquivalentTo(exceptedObjects));
        }

        private void SetNoInstalled()
        {
            PackageManager.installed = new InstalledPackages
            {
                Package = new List<Package>()
            };
            PackageManager.rootPackage = new InstalledPackages
            {
                Package = new List<Package>()
            };
            PackageManager.existingPackage = new InstalledPackages
            {
                Package = new List<Package>()
            };
            PackageManager.controlledPackages = new ReadOnlyControlledPackages(PackageManager.installed, PackageManager.rootPackage, PackageManager.existingPackage);
        }
    }
}
