using kumaS.NuGetImporter.Editor.DataClasses;
using kumaS.NuGetImporter.Editor.PackageOperation;

using NUnit.Framework;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class RepairOperationTest
    {
        private static readonly Package Low = new Package { ID = "A", Version = "2.2.0" };
        private static readonly Package Middle = new Package { ID = "a", Version = "8.0.2" };
        private static readonly Package High = new Package { ID = "A", Version = "10.0.0" };

        [Test]
        public void HighestVersionIsKeptWhenNoVersionIsSpecified()
        {
            var root = new[] { new Package { ID = "B", Version = "2.2.0" } };

            Package kept = RepairOperation.SelectPackageToKeep(new[] { Low, High, Middle }, root);

            Assert.That(kept, Is.SameAs(High));
        }

        [Test]
        public void SpecifiedVersionIsKeptEvenIfItIsLower()
        {
            var root = new[] { new Package { ID = "a", Version = "2.2.0" } };

            Package kept = RepairOperation.SelectPackageToKeep(new[] { Low, High, Middle }, root);

            Assert.That(kept, Is.SameAs(Low));
        }

        [Test]
        public void HighestSpecifiedVersionIsKeptWhenSeveralVersionsAreSpecified()
        {
            var root = new[]
            {
                new Package { ID = "A", Version = "2.2.0" },
                new Package { ID = "a", Version = "8.0.2" }
            };

            Package kept = RepairOperation.SelectPackageToKeep(new[] { Low, High, Middle }, root);

            Assert.That(kept, Is.SameAs(Middle));
        }

        [Test]
        public void HighestVersionIsKeptWhenTheSpecifiedVersionIsNotRegistered()
        {
            var root = new[] { new Package { ID = "A", Version = "9.0.0" } };

            Package kept = RepairOperation.SelectPackageToKeep(new[] { Low, High, Middle }, root);

            Assert.That(kept, Is.SameAs(High));
        }
    }
}
