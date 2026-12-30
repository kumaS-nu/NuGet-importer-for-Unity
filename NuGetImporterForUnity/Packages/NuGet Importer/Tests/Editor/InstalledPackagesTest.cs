using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

using kumaS.NuGetImporter.Editor.DataClasses;

using NUnit.Framework;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class InstalledPackagesTest
    {
        [Test]
        public void ReadLowercaseAttributes()
        {
            Package package = ReadPackage(
                @"<package id=""System.Memory"" version=""4.5.5"" targetFramework=""netstandard2.0"" allowedVersions=""[4.5.3, )"" />"
            );

            AssertAllAttributesAreRead(package);
        }

        [Test]
        public void ReadUppercaseAttributesWrittenByVersion4()
        {
            Package package = ReadPackage(
                @"<package ID=""System.Memory"" Version=""4.5.5"" TargetFramework=""netstandard2.0"" AllowedVersions=""[4.5.3, )"" />"
            );

            AssertAllAttributesAreRead(package);
        }

        [Test]
        public void WriteLowercaseAttributes()
        {
            var packages = new InstalledPackages
            {
                Package = new List<Package>
                {
                    new Package
                    {
                        ID = "System.Memory",
                        Version = "4.5.5",
                        TargetFramework = "netstandard2.0",
                        AllowedVersions = "[4.5.3, )"
                    }
                }
            };

            using var writer = new StringWriter();
            InstalledPackages.Serializer.Serialize(writer, packages);

            IEnumerable<(string, string)> attributes = XDocument.Parse(writer.ToString())
                .Root
                .Element("package")
                .Attributes()
                .Select(attribute => (attribute.Name.LocalName, attribute.Value));
            Assert.That(
                attributes,
                Is.EquivalentTo(
                    new[]
                    {
                        ("id", "System.Memory"),
                        ("version", "4.5.5"),
                        ("targetFramework", "netstandard2.0"),
                        ("allowedVersions", "[4.5.3, )")
                    }
                )
            );
        }

        private static Package ReadPackage(string packageElement)
        {
            using var reader = new StringReader($"<packages>{packageElement}</packages>");
            return ((InstalledPackages)InstalledPackages.Serializer.Deserialize(reader)).Package.Single();
        }

        private static void AssertAllAttributesAreRead(Package package)
        {
            Assert.That(package.ID.ToString(), Is.EqualTo("System.Memory"));
            Assert.That(package.Version, Is.EqualTo("4.5.5"));
            Assert.That(package.TargetFramework, Is.EqualTo("netstandard2.0"));
            Assert.That(package.AllowedVersions, Is.EqualTo("[4.5.3, )"));
        }
    }
}
