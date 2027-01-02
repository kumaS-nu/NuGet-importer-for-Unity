using System.Collections.Generic;
using System.Linq;

using kumaS.NuGetImporter.Editor.DataClasses;

using NUnit.Framework;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class NuGetImporterWindowTest
    {
        [TestCase("", ExpectedResult = "NCrontab.Signed, YamlDotNet")]
        [TestCase("yaml", ExpectedResult = "YamlDotNet")]
        [TestCase("SIGNED", ExpectedResult = "NCrontab.Signed")]
        [TestCase("Refit", ExpectedResult = "")]
        public string PackagesAreFilteredByIdIgnoringCase(string text)
        {
            var packages = new[]
            {
                new Package { ID = "NCrontab.Signed", Version = "3.3.3" },
                new Package { ID = "YamlDotNet", Version = "13.7.1" }
            };

            return string.Join(", ", NuGetImporterWindow.FilterPackages(packages, text).Select(package => package.ID));
        }

        // The search results do not have unlisted versions, such as 1.0.1 here.
        [TestCase(true, null, ExpectedResult = "1.1.0, 1.0.0")]
        [TestCase(true, "1.0.0", ExpectedResult = "1.1.0, 1.0.0")]
        [TestCase(true, "1.1.0-beta", ExpectedResult = "1.1.0, 1.1.0-beta, 1.0.0")]
        [TestCase(true, "0.8.0", ExpectedResult = "1.1.0, 1.0.0, 0.8.0")]
        [TestCase(true, "1.0.1", ExpectedResult = "1.1.0, 1.0.1, 1.0.0")]
        [TestCase(false, null, ExpectedResult = "1.1.0, 1.1.0-beta, 1.0.0, 0.9.0, 0.8.0")]
        [TestCase(false, "0.8.0", ExpectedResult = "1.1.0, 1.1.0-beta, 1.0.0, 0.9.0, 0.8.0")]
        [TestCase(false, "1.0.1", ExpectedResult = "1.1.0, 1.1.0-beta, 1.0.1, 1.0.0, 0.9.0, 0.8.0")]
        public string InstalledVersionIsAlwaysSelectable(bool onlyStable, string installedVersion)
        {
            var versions = new List<string> { "1.1.0", "1.1.0-beta", "1.0.0", "0.9.0", "0.8.0" };
            var summary = new PackageSummary("A", "A", null, installedVersion, versions, installedVersion);

            return string.Join(", ", summary.GetSelectableVersions(onlyStable));
        }

        [Test]
        public void NoVersionIsSelectableWhenOnlyDevelopmentVersionsExist()
        {
            var summary = new PackageSummary("A", "A", null, null, new List<string> { "1.0.0-beta", "0.9.0" });

            Assert.That(summary.GetSelectableVersions(true), Is.Empty);
        }
    }
}
