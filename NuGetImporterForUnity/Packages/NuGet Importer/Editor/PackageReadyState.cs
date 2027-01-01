using System.Linq;

using UnityEditor;
using UnityEditor.Build;

namespace kumaS.NuGetImporter.Editor
{
    /// <summary>
    /// <para>A class that sets whether all packages introduced by NuGet are ready.</para>
    /// <para>NuGetで導入したパッケージがすべて準備完了であるか設定するクラス。</para>
    /// </summary>
    internal class PackageReadyState : IActiveBuildTargetChanged
    {
        private const string ReadySymbol = "NUGET_PACKAGE_READY";

        public int callbackOrder { get => 0; }

        /// <summary>
        /// <para>Set as ready.</para>
        /// <para>準備完了状態と設定する。</para>
        /// </summary>
        internal static void SetReady()
        {
            foreach (NamedBuildTarget settingsTarget in GetSettingsTargets(EditorUserBuildSettings.activeBuildTarget))
            {
                PlayerSettings.GetScriptingDefineSymbols(settingsTarget, out var symbols);
                if (!symbols.Contains(ReadySymbol))
                {
                    PlayerSettings.SetScriptingDefineSymbols(settingsTarget, symbols.Append(ReadySymbol).ToArray());
                }
            }
        }

        /// <summary>
        /// <para>Set as unready.</para>
        /// <para>準備未完了状態と設定する。</para>
        /// </summary>
        internal static void SetUnReady()
        {
            RemoveReadySymbol(EditorUserBuildSettings.activeBuildTarget);
        }

        [InitializeOnLoadMethod]
        public static void Init()
        {
            if (!EditorProcess.IsMain)
            {
                return;
            }

            EditorApplication.quitting += SetUnReady;
        }

        public void OnActiveBuildTargetChanged(BuildTarget previousTarget, BuildTarget newTarget)
        {
            // The new target uses the same settings, so the symbol is still needed.
            if (BuildPipeline.GetBuildTargetGroup(previousTarget) == BuildPipeline.GetBuildTargetGroup(newTarget))
            {
                return;
            }

            RemoveReadySymbol(previousTarget);
        }

        /// <summary>
        /// <para>Get all the targets whose settings can be used while the specified build target is active. The desktop targets have separate settings for the player and the dedicated server, and Unity can switch between them without any notification, for example in BuildPipeline.BuildPlayer.</para>
        /// <para>指定したビルドターゲットがアクティブなあいだに、設定が使われうるすべての対象を取得する。デスクトップ向けでは、プレイヤーとDedicated Serverの設定が分かれていて、BuildPipeline.BuildPlayerなどで、Unityが通知せずに切り替えることがある。</para>
        /// </summary>
        /// <param name="buildTarget">
        /// <para>Active build target.</para>
        /// <para>アクティブなビルドターゲット。</para>
        /// </param>
        /// <returns>
        /// <para>Targets to read and write the settings of.</para>
        /// <para>設定を読み書きする対象。</para>
        /// </returns>
        internal static NamedBuildTarget[] GetSettingsTargets(BuildTarget buildTarget)
        {
            BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(buildTarget);
            return group == BuildTargetGroup.Standalone
                ? new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Server }
                : new[] { NamedBuildTarget.FromBuildTargetGroup(group) };
        }

        private static void RemoveReadySymbol(BuildTarget buildTarget)
        {
            foreach (NamedBuildTarget settingsTarget in GetSettingsTargets(buildTarget))
            {
                PlayerSettings.GetScriptingDefineSymbols(settingsTarget, out var symbols);
                if (symbols.Contains(ReadySymbol))
                {
                    PlayerSettings.SetScriptingDefineSymbols(settingsTarget, symbols.Where(symbol => symbol != ReadySymbol).ToArray());
                }
            }
        }
    }
}
