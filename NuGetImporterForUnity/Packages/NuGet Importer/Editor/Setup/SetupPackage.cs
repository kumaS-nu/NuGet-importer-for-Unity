using System.Collections.Generic;
using System.IO;
using System.Linq;

using UnityEditor;
using UnityEditor.Build;
using UnityEditor.MPE;

using UnityEngine;

namespace kumaS.NuGetImporter.Editor.Setup
{
    /// <summary>
    /// <para>Class to prepare to use NuGet importer.</para>
    /// <para>NuGet importerを使う準備をするクラス。</para>
    /// </summary>
    public class SetupPackage : AssetPostprocessor
    {
        private static bool _isQuitting = false;

        private static readonly List<ApiCompatibilityLevel> EnableApiLevel = new List<ApiCompatibilityLevel>
        {
            ApiCompatibilityLevel.NET_Unity_4_8,
            ApiCompatibilityLevel.NET_Standard
        };

        // The same condition as EditorProcess.IsMain, which cannot be used because this assembly does not refer to the one that has it.
        private static bool IsMainProcess => ProcessService.level == ProcessLevel.Main && !AssetDatabase.IsAssetImportWorkerProcess();

        // The same target as ActiveBuildTarget.Current of kumaS.NuGetImporter.Editor, which cannot be used for the same reason.
        private static NamedBuildTarget ActiveBuildTarget
        {
            get
            {
                BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
                return group == BuildTargetGroup.Standalone && EditorUserBuildSettings.standaloneBuildSubtarget == StandaloneBuildSubtarget.Server
                    ? NamedBuildTarget.Server
                    : NamedBuildTarget.FromBuildTargetGroup(group);
            }
        }

        private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            SetCorrectDefine();
        }

        [InitializeOnLoadMethod]
        private static void SetCorrectDefine()
        {
            if (_isQuitting || !IsMainProcess)
            {
                return;
            }

            var haveChange = false;
            NamedBuildTarget buildTarget = ActiveBuildTarget;
            var symbols = PlayerSettings.GetScriptingDefineSymbols(buildTarget).Split(';').ToList();

            ApiCompatibilityLevel apiLevel = PlayerSettings.GetApiCompatibilityLevel(buildTarget);
            if (EnableApiLevel.Contains(apiLevel))
            {
                if (!File.Exists(Path.Combine(Application.dataPath, "csc.rsp")) || !File.ReadAllLines(Path.Combine(Application.dataPath, "csc.rsp")).Contains("-r:System.IO.Compression.FileSystem.dll"))
                {
                    File.AppendAllText(Path.Combine(Application.dataPath, "csc.rsp"), "-r:System.IO.Compression.FileSystem.dll\n");
                }

                if (!symbols.Contains("ZIP_AVAILABLE"))
                {
                    haveChange = true;
                    symbols.Add("ZIP_AVAILABLE");
                }
            }
            else
            {
                if (File.Exists(Path.Combine(Application.dataPath, "csc.rsp")))
                {
                    var allLine = File.ReadAllLines(Path.Combine(Application.dataPath, "csc.rsp")).ToList();
                    if (allLine.Contains("-r:System.IO.Compression.FileSystem.dll"))
                    {
                        allLine.Remove("-r:System.IO.Compression.FileSystem.dll");
                        File.WriteAllLines(Path.Combine(Application.dataPath, "csc.rsp"), allLine);
                    }
                }

                if (symbols.Contains("ZIP_AVAILABLE"))
                {
                    haveChange = true;
                    symbols.Remove("ZIP_AVAILABLE");
                    EditorUtility.DisplayDialog("NuGet importer", "NuGet importer work only .NET 4.x Equivalent.", "OK");
                }
            }

            if (haveChange)
            {
                PlayerSettings.SetScriptingDefineSymbols(buildTarget, string.Join(";", symbols));
            }
        }

        [InitializeOnLoadMethod]
        private static void SetUnReadyOnQuitting()
        {
            if (!IsMainProcess)
            {
                return;
            }

            EditorApplication.quitting += SetUnReady;
        }

        /// <summary>
        /// <para>Set as unready.</para>
        /// <para>準備未完了状態と設定する。</para>
        /// </summary>
        internal static void SetUnReady()
        {
            _isQuitting = true;
            NamedBuildTarget activeTarget = ActiveBuildTarget;
            // Unity can switch between the player and the dedicated server after the symbol is set, for example in BuildPipeline.BuildPlayer, so remove it from both.
            NamedBuildTarget[] buildTargets = activeTarget.ToBuildTargetGroup() == BuildTargetGroup.Standalone
                ? new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Server }
                : new[] { activeTarget };
            foreach (NamedBuildTarget buildTarget in buildTargets)
            {
                PlayerSettings.GetScriptingDefineSymbols(buildTarget, out var symbols);
                if (symbols.Contains("ZIP_AVAILABLE"))
                {
                    PlayerSettings.SetScriptingDefineSymbols(buildTarget, symbols.Where(symbol => symbol != "ZIP_AVAILABLE").ToArray());
                }
            }
        }
    }
}
