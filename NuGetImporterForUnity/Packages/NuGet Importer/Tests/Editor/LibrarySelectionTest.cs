using System.Collections.Generic;
using System.IO;
using System.Linq;

using kumaS.NuGetImporter.Editor.DataClasses;

using NUnit.Framework;

using UnityEditor;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class LibrarySelectionTest
    {
        private static readonly List<string> StandardFirst =
            FrameworkName.STANDARD2_1.Concat(FrameworkName.NET4_8).ToList();

        private static readonly List<string> NetFrameworkFirst =
            FrameworkName.NET4_8.Concat(FrameworkName.STANDARD2_1).ToList();

        [Test]
        public void OneFrameworkIsSelectedInOrderOfPriority()
        {
            var files = new[] { "lib/net10.0/A.dll", "lib/net40/A.dll", "lib/net462/A.dll", "lib/netstandard2.0/A.dll" };

            LibrarySelection standard = LibrarySelection.Select(files, StandardFirst);
            LibrarySelection netFramework = LibrarySelection.Select(files, NetFrameworkFirst);

            Assert.That(standard.SelectedFolder, Is.EqualTo("lib/netstandard2.0"));
            Assert.That(standard.UnusedFolders, Is.EquivalentTo(new[] { "lib/net10.0", "lib/net40", "lib/net462" }));
            Assert.That(netFramework.SelectedFolder, Is.EqualTo("lib/net462"));
        }

        [Test]
        public void UnityFolderIsUsedInsteadOfFrameworks()
        {
            var files = new[] { "lib/netstandard2.0/A.dll", "lib/Unity/net40/A.dll", "lib/Unity/net46/A.dll" };

            LibrarySelection library = LibrarySelection.Select(files, StandardFirst);

            Assert.That(library.SelectedFolder, Is.EqualTo("lib/Unity/net46"));
            Assert.That(library.UnusedFolders, Is.EquivalentTo(new[] { "lib/netstandard2.0", "lib/Unity/net40" }));
        }

        [Test]
        public void SelectFromDirectoryUsesFilesInExtractedPackage()
        {
            var packageDirectory = FileUtil.GetUniqueTempPathInProject();
            try
            {
                foreach (var folder in new[] { "net40", "netstandard2.0" })
                {
                    var directory = Path.Combine(packageDirectory, "lib", folder);
                    Directory.CreateDirectory(directory);
                    File.WriteAllText(Path.Combine(directory, "A.dll"), "");
                }

                LibrarySelection library = LibrarySelection.SelectFromDirectory(packageDirectory, StandardFirst);

                Assert.That(library.SelectedFolder, Is.EqualTo("lib/netstandard2.0"));
                Assert.That(library.UnusedFolders, Is.EqualTo(new[] { "lib/net40" }));
            }
            finally
            {
                Directory.Delete(packageDirectory, true);
            }
        }

        [TestCase("net40", "net40")]
        [TestCase(".NETFramework4.0", ".NETFramework4.0")]
        public void GetTargetWithFirstPutsSupportedFrameworkFirst(string framework, string expected)
        {
            List<string> targets = FrameworkName.GetTargetWithFirst(framework);

            Assert.That(targets.Take(2), Does.Contain(expected));
            Assert.That(targets, Is.EquivalentTo(FrameworkName.TARGET));
        }

        [TestCase("net10.0")]
        [TestCase("")]
        [TestCase(null)]
        public void GetTargetWithFirstDoesNotChangeOrderForUnsupportedFramework(string framework)
        {
            Assert.That(FrameworkName.GetTargetWithFirst(framework), Is.EqualTo(FrameworkName.TARGET));
        }

        [TestCase("lib/net35", "lib/net20/A.dll", "lib/net35/A.dll")]
        [TestCase("lib/net20", "lib/net20/A.dll", "lib/net10.0/A.dll")]
        [TestCase("lib/net40", "lib/net35/A.dll", "lib/net40/A.dll")]
        [TestCase("lib/netstandard1.0", "lib/net35/A.dll", "lib/netstandard1.0/A.dll")]
        public void Net35AndNet20AreSelectedOnlyWithoutOtherUsableFrameworks(string expected, params string[] files)
        {
            Assert.That(LibrarySelection.Select(files, FrameworkName.TARGET).SelectedFolder, Is.EqualTo(expected));
        }

        [Test]
        public void FoldersOtherThanFrameworksAreUsedInUnityFolder()
        {
            var files = new[]
            {
                "lib/unity/Editor/A.cs", "lib/unity/net46/A.dll", "lib/unity/netstandard2.0/A.dll", "lib/unity/x64/A.dll"
            };

            LibrarySelection library = LibrarySelection.Select(files, StandardFirst);

            Assert.That(library.SelectedFolder, Is.EqualTo("lib/unity/netstandard2.0"));
            Assert.That(library.UnusedFolders, Is.EqualTo(new[] { "lib/unity/net46" }));
        }

        [Test]
        public void AllFoldersAreUsedInUnityFolderDividedByPlatform()
        {
            var files = new[] { "lib/netstandard2.0/A.dll", "lib/unity/Android/A.dll", "lib/unity/Windows-x64/A.dll" };

            LibrarySelection library = LibrarySelection.Select(files, StandardFirst);

            Assert.That(library.SelectedFolder, Is.Empty);
            Assert.That(library.UnusedFolders, Is.EqualTo(new[] { "lib/netstandard2.0" }));
        }

        [TestCase("lib/net10.0/A.dll", "README.md")]
        [TestCase("lib/net10.0/A.dll", "lib/net8.0/_._", "analyzers/dotnet/cs/A.dll", "runtimes/win-x64/native/A.dll")]
        public void PackageWithoutUsableLibraryIsNotCompatible(params string[] files)
        {
            Assert.That(LibrarySelection.Select(files, StandardFirst).IsCompatible, Is.False);
        }

        [TestCase("lib/netstandard2.0/A.dll", "lib/net10.0/A.dll")]
        [TestCase("lib/netstandard2.0/_._", "lib/net10.0/A.dll")]
        [TestCase("lib/A.dll", "lib/net10.0/A.dll")]
        [TestCase("lib/unity/Windows-x64/A.dll", "lib/net10.0/A.dll")]
        public void PackageWithUsableFileIsCompatible(params string[] files)
        {
            Assert.That(LibrarySelection.Select(files, StandardFirst).IsCompatible, Is.True);
        }

        [TestCase("analyzers/dotnet/cs/A.dll", "A.nuspec")]
        [TestCase("lib/net10.0-android36.0/_._", "runtimes/android-arm64/native/libA.so")]
        public void PackageWithoutLibraryIsCompatible(params string[] files)
        {
            Assert.That(LibrarySelection.Select(files, StandardFirst).IsCompatible, Is.True);
        }
    }
}