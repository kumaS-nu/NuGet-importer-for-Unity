using System.Net.Http;

using NUnit.Framework;

using UnityEngine;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class NuGetImporterSettingsTest
    {
        [Test]
        public void IgnoredPackagesAreSavedAsStrings()
        {
            const string json = @"""ignorePackages"":[""microsoft.csharp""]";

            var settings = JsonUtility.FromJson<NuGetImporterSettings>("{" + json + "}");

            Assert.That(settings.IgnorePackages.Contains("Microsoft.CSharp"));
            Assert.That(JsonUtility.ToJson(settings), Does.Contain(json));
        }

        [Test]
        public void SettingTheSameTimeoutKeepsTheClients()
        {
            HttpClient client = NuGet._client;
            HttpClient iconClient = PackageDataExtensionToGUI._client;

            NuGetImporterSettings.Instance.Timeout = NuGetImporterSettings.Instance.Timeout;

            Assert.That(NuGet._client, Is.SameAs(client));
            Assert.That(PackageDataExtensionToGUI._client, Is.SameAs(iconClient));
        }
    }
}
