using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using kumaS.NuGetImporter.Editor.DataClasses;

using NUnit.Framework;

using UnityEditor;

using UnityEngine.TestTools;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class PackageControllerTest
    {
        private HttpClient _originalClient;

        [SetUp]
        public void SetUp()
        {
            _originalClient = NuGet._client;
        }

        [TearDown]
        public void TearDown()
        {
            NuGet._client = _originalClient;
        }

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

        [UnityTest]
        public IEnumerator DirectoryDoesNotRemainWhenExtractingFailsInTheMiddle()
        {
            var package = new Package { ID = "Test.Package", Version = "1.0.0" };
            var installPath = FileUtil.GetUniqueTempPathInProject();
            NuGet._client = new HttpClient(new StubHandler(CreatePackageThatFailsInTheMiddle()));

            Task installation = new StubController(installPath).InstallPackageAsync(package, new string[0]);
            yield return installation.AsEnumerator(false);

            Assert.That(installation.Exception?.InnerException, Is.TypeOf<IOException>());
            Assert.That(Directory.Exists(installPath), Is.False);
            Directory.Delete(Path.Combine("NuGet", "test.package.1.0.0"), true);
        }

        // The second file cannot be extracted, because it has the same path as the first one.
        private static byte[] CreatePackageThatFailsInTheMiddle()
        {
            using var stream = new MemoryStream();
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                archive.CreateEntry("lib/netstandard2.0/A.dll");
                archive.CreateEntry("lib/netstandard2.0/A.dll");
            }

            return stream.ToArray();
        }

        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly byte[] _content;

            internal StubHandler(byte[] content)
            {
                _content = content;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(_content) });
            }
        }

        private sealed class StubController : PackageControllerBase
        {
            internal StubController(string installPath)
            {
                PathSolver = new StubPathSolver(installPath);
            }

            internal override async Task<(bool isSkipped, Package package, PackageManagedPluginList asm)> InstallPackageAsync(
                Package package,
                IEnumerable<string> loadedAsmName
            )
            {
                await ExtractPackageAsync(package);
                return (false, package, new PackageManagedPluginList());
            }

            internal override void DeletePluginsOutOfDirectory(Package package) { }
        }

        private sealed class StubPathSolver : PackagePathSolverBase
        {
            private readonly string _installPath;

            internal StubPathSolver(string installPath)
            {
                _installPath = installPath;
            }

            internal override Task<string> InstallPath(Package package)
            {
                return Task.FromResult(_installPath);
            }

            internal override Task<string> InstallPath(string packageName, string version)
            {
                return Task.FromResult(_installPath);
            }

            internal override bool IsPlaced(Package package)
            {
                return Directory.Exists(_installPath);
            }
        }
    }
}