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
            NamedBuildTarget buildTarget = SelectedBuildTarget.Current;
            PlayerSettings.GetScriptingDefineSymbols(buildTarget, out var symbols);
            if (symbols.Contains(ReadySymbol))
            {
                return;
            }

            PlayerSettings.SetScriptingDefineSymbols(buildTarget, symbols.Append(ReadySymbol).ToArray());
        }

        /// <summary>
        /// <para>Set as unready.</para>
        /// <para>準備未完了状態と設定する。</para>
        /// </summary>
        internal static void SetUnReady()
        {
            RemoveReadySymbol(SelectedBuildTarget.Current);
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
            RemoveReadySymbol(NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(previousTarget)));
        }

        private static void RemoveReadySymbol(NamedBuildTarget buildTarget)
        {
            PlayerSettings.GetScriptingDefineSymbols(buildTarget, out var symbols);
            if (!symbols.Contains(ReadySymbol))
            {
                return;
            }

            PlayerSettings.SetScriptingDefineSymbols(buildTarget, symbols.Where(symbol => symbol != ReadySymbol).ToArray());
        }
    }
}
