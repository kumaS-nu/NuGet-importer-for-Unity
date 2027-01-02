using System.Linq;
using System.Text.RegularExpressions;

using Unity.CodeEditor;

using UnityEditor;

using UnityEngine;

namespace kumaS.NuGetImporter.Editor
{
    /// <summary>
    /// <para>Class for configuring Roslyn Analyzer plugins.</para>
    /// <para>Roslyn Analyzerの設定をするためのクラス。</para>
    /// </summary>
    public class NuGetAnalyzerImportSetting : AssetPostprocessor
    {
        public static bool HasAnalyzerSupport => true;

        private static readonly Regex rx = new Regex(@"[/\\]analyzers[/\\]dotnet[/\\]", RegexOptions.IgnoreCase);

        private static bool IsAnalyzer(string path)
        {
            return rx.IsMatch(path);
        }

        private void OnPreprocessAsset()
        {
            if (!assetImporter.importSettingsMissing)
            {
                return;
            }

            var pluginImporter = assetImporter as PluginImporter;
            if (pluginImporter == null)
            {
                return;
            }
            if (!IsAnalyzer(assetImporter.assetPath))
            {
                return;
            }

            pluginImporter.SetCompatibleWithAnyPlatform(false);
            pluginImporter.SetCompatibleWithEditor(false);
        }

        private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            AssetDatabase.StartAssetEditing();
            var isChanged = false;
            foreach (var importedAsset in importedAssets)
            {
                if (!importedAsset.EndsWith(".dll") || !IsAnalyzer(importedAsset))
                {
                    continue;
                }
                Object asset = AssetDatabase.LoadMainAssetAtPath(importedAsset);
                AssetDatabase.SetLabels(asset, new[] { "RoslynAnalyzer" });
                isChanged = true;
            }

            if (deletedAssets.Any(deletedAsset => deletedAsset.EndsWith(".dll") && IsAnalyzer(deletedAsset))) { isChanged = true; }

            // Explicitly update project files since they are not automatically updated.
            if (isChanged)
            {
                CodeEditor.CurrentEditor.SyncAll();
            }

            AssetDatabase.StopAssetEditing();
        }
    }
}
