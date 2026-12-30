using System.Collections.Generic;
using System.Linq;

using kumaS.NuGetImporter.Editor.DataClasses;

using NUnit.Framework;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class ReadOnlyControlledPackagesTest
    {
        [Test]
        public void DuplicatesIncludeAllRegistrationsOfTheSameId()
        {
            var single = new Package { ID = "A", Version = "1.0.0" };
            var upper = new Package { ID = "B", Version = "1.0.0" };
            var lower = new Package { ID = "b", Version = "2.0.0" };
            var first = new Package { ID = "C", Version = "1.0.0" };
            var second = new Package { ID = "C", Version = "1.0.0" };

            IEnumerable<Package> duplicates = CreatePackages(single, upper, lower, first, second).GetDuplicates();

            Assert.That(duplicates, Is.EquivalentTo(new[] { upper, lower, first, second }));
        }

        [TestCase("A", "1.0.0", ExpectedResult = true)]
        [TestCase("a", "1.0.0", ExpectedResult = true)]
        [TestCase("A", "2.0.0", ExpectedResult = false)]
        [TestCase("B", "1.0.0", ExpectedResult = false)]
        [TestCase("B", "2.0.0", ExpectedResult = false)]
        [TestCase("C", "1.0.0", ExpectedResult = false)]
        [TestCase("D", "1.0.0", ExpectedResult = false)]
        public bool PackageIsInstalledOnlyWhenRegisteredOnceInTheSameVersion(string id, string version)
        {
            ReadOnlyControlledPackages packages = CreatePackages(
                new Package { ID = "A", Version = "1.0.0" },
                new Package { ID = "B", Version = "1.0.0" },
                new Package { ID = "b", Version = "2.0.0" },
                new Package { ID = "C", Version = "1.0.0" },
                new Package { ID = "C", Version = "1.0.0" }
            );

            return packages.IsInstalled(new Package { ID = id, Version = version });
        }

        private static ReadOnlyControlledPackages CreatePackages(params Package[] installed)
        {
            return new ReadOnlyControlledPackages(
                new InstalledPackages { Package = installed.ToList() },
                new InstalledPackages { Package = new List<Package>() },
                new InstalledPackages { Package = new List<Package>() }
            );
        }
    }
}
