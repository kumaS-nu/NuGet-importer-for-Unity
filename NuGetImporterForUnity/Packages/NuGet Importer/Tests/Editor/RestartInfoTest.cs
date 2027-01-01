using System.Collections.Generic;
using System.IO;
using System.Linq;

using kumaS.NuGetImporter.Editor.DataClasses;

using NUnit.Framework;

using UnityEditor;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class RestartInfoTest
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = FileUtil.GetUniqueTempPathInProject();
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_directory, true);
        }

        [Test]
        public void SavedContentIsRead()
        {
            new RestartInfo(CreatePackages("Install"), CreatePackages("Uninstall1", "Uninstall2"), CreatePackages("Root")).Save(_directory);

            RestartInfo restartInfo = RestartInfo.Read(_directory);

            Assert.That(GetIds(restartInfo.Install), Is.EqualTo(new[] { "Install" }));
            Assert.That(GetIds(restartInfo.Uninstall), Is.EqualTo(new[] { "Uninstall1", "Uninstall2" }));
            Assert.That(GetIds(restartInfo.Root), Is.EqualTo(new[] { "Root" }));
        }

        [Test]
        public void OtherPackagesAreReadEvenIfThereAreNoPackagesToInstall()
        {
            new RestartInfo(CreatePackages(), CreatePackages("Uninstall"), CreatePackages("Root")).Save(_directory);

            RestartInfo restartInfo = RestartInfo.Read(_directory);

            Assert.That(restartInfo.Install, Is.Empty);
            Assert.That(GetIds(restartInfo.Uninstall), Is.EqualTo(new[] { "Uninstall" }));
            Assert.That(GetIds(restartInfo.Root), Is.EqualTo(new[] { "Root" }));
        }

        [Test]
        public void ExistsOnlyFromSavingToDeleting()
        {
            Assert.That(RestartInfo.Exists(_directory), Is.False);

            new RestartInfo(CreatePackages(), CreatePackages(), CreatePackages()).Save(_directory);
            Assert.That(RestartInfo.Exists(_directory), Is.True);

            RestartInfo.Delete(_directory);
            Assert.That(RestartInfo.Exists(_directory), Is.False);
            Assert.That(Directory.GetFiles(_directory), Is.Empty);
        }

        private static IEnumerable<Package> CreatePackages(params string[] ids)
        {
            return ids.Select(id => new Package { ID = id, Version = "1.0.0" });
        }

        private static IEnumerable<string> GetIds(IEnumerable<Package> packages)
        {
            return packages.Select(package => package.ID.ToString());
        }
    }
}
