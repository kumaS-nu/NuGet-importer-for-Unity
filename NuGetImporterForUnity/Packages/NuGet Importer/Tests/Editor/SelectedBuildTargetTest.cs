using NUnit.Framework;

using UnityEditor;
using UnityEditor.Build;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class SelectedBuildTargetTest
    {
        private BuildTargetGroup _originalSelectedGroup;
        private StandaloneBuildSubtarget _originalSubtarget;

        [SetUp]
        public void SetUp()
        {
            _originalSelectedGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
            _originalSubtarget = EditorUserBuildSettings.standaloneBuildSubtarget;
        }

        [TearDown]
        public void TearDown()
        {
            EditorUserBuildSettings.selectedBuildTargetGroup = _originalSelectedGroup;
            EditorUserBuildSettings.standaloneBuildSubtarget = _originalSubtarget;
        }

        [Test]
        public void SelectingAnotherPlatformInWindowsDoesNotChangeTheTarget()
        {
            NamedBuildTarget before = SelectedBuildTarget.Current;
            BuildTargetGroup otherGroup = before == NamedBuildTarget.Android ? BuildTargetGroup.Standalone : BuildTargetGroup.Android;

            EditorUserBuildSettings.selectedBuildTargetGroup = otherGroup;

            Assert.That(SelectedBuildTarget.Current, Is.EqualTo(before));
        }

        [Test]
        public void PlayerAndDedicatedServerAreDistinguished()
        {
            Assume.That(BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget), Is.EqualTo(BuildTargetGroup.Standalone));

            EditorUserBuildSettings.standaloneBuildSubtarget = StandaloneBuildSubtarget.Player;
            Assert.That(SelectedBuildTarget.Current, Is.EqualTo(NamedBuildTarget.Standalone));

            EditorUserBuildSettings.standaloneBuildSubtarget = StandaloneBuildSubtarget.Server;
            Assert.That(SelectedBuildTarget.Current, Is.EqualTo(NamedBuildTarget.Server));
        }
    }
}
