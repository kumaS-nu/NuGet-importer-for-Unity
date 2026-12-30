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
    }
}
