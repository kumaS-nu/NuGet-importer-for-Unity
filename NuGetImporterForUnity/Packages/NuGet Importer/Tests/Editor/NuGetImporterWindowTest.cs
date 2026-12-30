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
    }
}
