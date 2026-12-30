using System.IO;

using NUnit.Framework;

using UnityEditor;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class PackageControllerTest
    {
        [TestCase("Unity/x64/A.dll", true)]
        [TestCase("lib/unity/x64/A.dll", true)]
        [TestCase("lib/unity/netstandard2.0/A.Managed.dll", false)]
        [TestCase("lib/netstandard2.0/A.dll", false)]
        public void HasNativeForUnityChecksUnityFolders(string file, bool expected)
        {
            var packageDirectory = FileUtil.GetUniqueTempPathInProject();
            try
            {
                foreach (var path in new[] { "runtimes/win-x64/native/A.dll", file })
                {
                    var fullPath = Path.Combine(packageDirectory, path);
                    Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
                    File.WriteAllText(fullPath, "");
                }

                var hasNative = PackageControllerBase.HasNativeForUnity(
                    packageDirectory,
                    Path.Combine(packageDirectory, "runtimes")
                );

                Assert.That(hasNative, Is.EqualTo(expected));
            }
            finally
            {
                Directory.Delete(packageDirectory, true);
            }
        }
    }
}