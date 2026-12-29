using System;

using kumaS.NuGetImporter.Editor.DataClasses;

using NUnit.Framework;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class GitHubReleaseTest
    {
        [Test]
        public void GetHighestVersionRegardlessOfOrder()
        {
            const string response = @"[
                { ""tag_name"": ""4.0.2"", ""name"": ""Fix for 4.0"", ""draft"": false, ""prerelease"": false, ""author"": { ""login"": ""kumaS-nu"" }, ""assets"": [{ ""name"": ""NuGetImporterForUnity.4.0.2.zip"" }] },
                { ""tag_name"": ""5.0.0"", ""name"": ""Version 5"", ""draft"": false, ""prerelease"": false, ""author"": { ""login"": ""kumaS-nu"" }, ""assets"": [{ ""name"": ""NuGetImporterForUnity.5.0.0.zip"" }] },
                { ""tag_name"": ""4.0.1"", ""name"": ""Version 4"", ""draft"": false, ""prerelease"": false, ""author"": { ""login"": ""kumaS-nu"" }, ""assets"": [{ ""name"": ""NuGetImporterForUnity.4.0.1.zip"" }] }
            ]";

            Assert.That(GitHubReleaseList.GetHighestVersion(response), Is.EqualTo("5.0.0"));
        }

        [Test]
        public void GetHighestVersionExcludesPrerelease()
        {
            const string response = @"[
                { ""tag_name"": ""5.0.0"", ""prerelease"": true },
                { ""tag_name"": ""4.0.1"", ""prerelease"": false }
            ]";

            Assert.That(GitHubReleaseList.GetHighestVersion(response), Is.EqualTo("4.0.1"));
        }

        [TestCase(@"[]")]
        [TestCase(@"[{ ""tag_name"": ""5.0.0"", ""prerelease"": true }]")]
        [TestCase(@"[{ ""name"": ""4.0.1"", ""prerelease"": false }]")]
        public void GetHighestVersionThrowsWithoutReleasedVersion(string response)
        {
            Assert.That(() => GitHubReleaseList.GetHighestVersion(response), Throws.InvalidOperationException);
        }
    }
}
