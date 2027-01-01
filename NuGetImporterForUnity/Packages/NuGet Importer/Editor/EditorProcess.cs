using UnityEditor;
using UnityEditor.MPE;

namespace kumaS.NuGetImporter.Editor
{
    /// <summary>
    /// <para>A class that distinguishes the process of the editor. Unity also loads the scripts in processes other than the one the user operates.</para>
    /// <para>エディタのプロセスを区別するクラス。Unityは、利用者が操作する本体とは別のプロセスでもスクリプトを読み込む。</para>
    /// </summary>
    internal static class EditorProcess
    {
        /// <value>
        /// <para>Whether this is the main process. False in the asset import workers and in the secondary processes such as the standalone profiler.</para>
        /// <para>本体のプロセスか。アセットの取り込み用のプロセスと、スタンドアロン版のProfilerのような副次のプロセスでは、false。</para>
        /// </value>
        internal static bool IsMain => ProcessService.level == ProcessLevel.Main && !AssetDatabase.IsAssetImportWorkerProcess();
    }
}
