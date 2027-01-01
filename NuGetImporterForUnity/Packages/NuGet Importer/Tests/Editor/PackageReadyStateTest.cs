using NUnit.Framework;

using UnityEditor;
using UnityEditor.Build;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class PackageReadyStateTest
    {
        [Test]
        public void SettingsOfBothPlayerAndDedicatedServerAreUsedForDesktop(
            [Values(BuildTarget.StandaloneWindows64, BuildTarget.StandaloneOSX, BuildTarget.StandaloneLinux64)] BuildTarget buildTarget
        )
        {
            Assert.That(
                PackageReadyState.GetSettingsTargets(buildTarget),
                Is.EquivalentTo(new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Server })
            );
        }

        [Test]
        public void OnlySettingsOfThePlatformAreUsedForOthers()
        {
            Assert.That(PackageReadyState.GetSettingsTargets(BuildTarget.Android), Is.EqualTo(new[] { NamedBuildTarget.Android }));
        }

        [Test]
        public void ReadySymbolIsKeptWhenTheNewTargetUsesTheSameSettings()
        {
            // The symbol is already set at the startup of the editor, because all packages of this project are placed.
            Assert.That(GetSymbols(), Has.Member("NUGET_PACKAGE_READY"));

            try
            {
                new PackageReadyState().OnActiveBuildTargetChanged(BuildTarget.StandaloneWindows64, BuildTarget.StandaloneLinux64);

                Assert.That(GetSymbols(), Has.Member("NUGET_PACKAGE_READY"));
            }
            finally
            {
                PackageReadyState.SetReady();
            }

            string[] GetSymbols() => PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone).Split(';');
        }
    }
}
