using UnityEditor;
using UnityEditor.Build;

namespace kumaS.NuGetImporter.Editor
{
    /// <summary>
    /// <para>Wrapper class of the Unity API that gets the settings of the currently selected build target.</para>
    /// <para>現在選択中のビルドターゲットの設定を取得するUnityのAPIのラッパークラス。</para>
    /// </summary>
    internal static class SelectedBuildTarget
    {
        internal static NamedBuildTarget Current => NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);

        internal static ApiCompatibilityLevel ApiCompatibilityLevel => PlayerSettings.GetApiCompatibilityLevel(Current);
    }
}
