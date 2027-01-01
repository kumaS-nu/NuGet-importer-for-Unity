using UnityEditor;
using UnityEditor.Build;

namespace kumaS.NuGetImporter.Editor
{
    /// <summary>
    /// <para>Wrapper class of the Unity API that gets the settings of the active build target, which Unity compiles the scripts for. It is not the one selected in the windows of Unity, which changes only by opening the tab of another platform.</para>
    /// <para>アクティブなビルドターゲット（Unityがスクリプトをコンパイルする対象）の設定を取得するUnityのAPIのラッパークラス。Unityの画面で選択中の対象は、別のプラットフォームのタブを開くだけで変わるので使わない。</para>
    /// </summary>
    internal static class SelectedBuildTarget
    {
        internal static NamedBuildTarget Current
        {
            get
            {
                // EditorUserBuildSettings.activeNamedBuildTarget gives the same value, but Unity 6.3 does not have it.
                BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
                return group == BuildTargetGroup.Standalone && EditorUserBuildSettings.standaloneBuildSubtarget == StandaloneBuildSubtarget.Server
                    ? NamedBuildTarget.Server
                    : NamedBuildTarget.FromBuildTargetGroup(group);
            }
        }

        internal static ApiCompatibilityLevel ApiCompatibilityLevel => PlayerSettings.GetApiCompatibilityLevel(Current);
    }
}
