using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace kumaS.NuGetImporter.Editor.DataClasses
{
    /// <summary>
    /// <para>Which folders under lib of a package are used in the project.</para>
    /// <para>パッケージの lib の下のフォルダーのうち、どれをプロジェクトで使うか。</para>
    /// </summary>
    /// <remarks>
    /// <para>The framework folders have the same libraries for different frameworks, so only one of them is used. All folders directly under lib are framework folders, except lib/unity. If there is lib/unity, it is used instead of the framework folders directly under lib. In lib/unity, folders whose names are not frameworks, such as Editor and folders for each platform, do not have the same libraries for different frameworks, so all of them are used.</para>
    /// <para>フレームワークごとのフォルダーには、同じライブラリの、フレームワーク別の版が入っているので、1つだけを使う。lib 直下のフォルダーは、lib/unity を除いて、すべてフレームワークごとのフォルダーである。lib/unity があれば、lib 直下のフレームワークごとのフォルダーの代わりに lib/unity を使う。lib/unity の中で名前がフレームワークでないフォルダー（Editor やプラットフォームごとのフォルダーなど）は、フレームワーク別の版ではないので、すべて使う。</para>
    /// </remarks>
    internal sealed class LibrarySelection
    {
        /// <value>
        /// <para>Path of the selected framework folder from the root of the package. An empty string if no framework folder is selected.</para>
        /// <para>選んだフレームワークのフォルダーの、パッケージのルートからのパス。選んだフォルダーが無ければ空文字列。</para>
        /// </value>
        public string SelectedFolder { get; }

        /// <value>
        /// <para>Paths of the folders not used in the project from the root of the package.</para>
        /// <para>プロジェクトで使わないフォルダーの、パッケージのルートからのパス。</para>
        /// </value>
        public IReadOnlyList<string> UnusedFolders { get; }

        /// <value>
        /// <para>Whether the package supports the project. It is false when the package has libraries in lib but the project can use none of them. The files named _._, which indicate an empty folder, are not libraries.</para>
        /// <para>パッケージがプロジェクトに対応しているか。lib にライブラリがあるのに、プロジェクトで使えるものが1つも無いとき、false になる。空のフォルダーであることを示すファイル（_._）は、ライブラリに含めない。</para>
        /// </value>
        public bool IsCompatible { get; }

        private LibrarySelection(string selectedFolder, IReadOnlyList<string> unusedFolders, bool isCompatible)
        {
            SelectedFolder = selectedFolder;
            UnusedFolders = unusedFolders;
            IsCompatible = isCompatible;
        }

        /// <summary>
        /// <para>Select the folders to use in the project from an extracted package.</para>
        /// <para>展開したパッケージから、プロジェクトで使うフォルダーを選ぶ。</para>
        /// </summary>
        /// <param name="packageDirectory">
        /// <para>Path of the directory where the package is extracted.</para>
        /// <para>パッケージを展開したディレクトリのパス。</para>
        /// </param>
        /// <param name="targetFrameworks">
        /// <para>Frameworks usable in the project, in order of priority.</para>
        /// <para>プロジェクトで使えるフレームワーク。優先度の高い順に並べる。</para>
        /// </param>
        /// <returns>
        /// <para>Selection result.</para>
        /// <para>選んだ結果。</para>
        /// </returns>
        public static LibrarySelection SelectFromDirectory(string packageDirectory, IEnumerable<string> targetFrameworks)
        {
            IEnumerable<string> packageFiles =
                Directory.GetFiles(packageDirectory, "*", SearchOption.AllDirectories)
                         .Select(file => Path.GetRelativePath(packageDirectory, file).Replace("\\", "/"));
            return Select(packageFiles, targetFrameworks);
        }

        /// <summary>
        /// <para>Select the folders to use in the project from the list of files in a package.</para>
        /// <para>パッケージにあるファイルの一覧から、プロジェクトで使うフォルダーを選ぶ。</para>
        /// </summary>
        /// <param name="packageFiles">
        /// <para>Paths of the files in the package, separated by slashes and relative to the root of the package.</para>
        /// <para>パッケージにあるファイルのパス。パッケージのルートからの相対パスで、スラッシュで区切る。</para>
        /// </param>
        /// <param name="targetFrameworks">
        /// <para>Frameworks usable in the project, in order of priority.</para>
        /// <para>プロジェクトで使えるフレームワーク。優先度の高い順に並べる。</para>
        /// </param>
        /// <returns>
        /// <para>Selection result.</para>
        /// <para>選んだ結果。</para>
        /// </returns>
        public static LibrarySelection Select(IEnumerable<string> packageFiles, IEnumerable<string> targetFrameworks)
        {
            string[] files = packageFiles.Where(file => file.StartsWith("lib/", StringComparison.OrdinalIgnoreCase))
                                         .ToArray();
            string[] folders = GetFoldersIn("lib", files);
            var unityFolder = folders.FirstOrDefault(
                folder => Path.GetFileName(folder).Equals("unity", StringComparison.OrdinalIgnoreCase)
            );
            string[] frameworkFolders = unityFolder == null
                ? folders
                : GetFoldersIn(unityFolder, files)
                  .Where(folder => FrameworkName.ALLFLATPLATFORM.Contains(Path.GetFileName(folder)))
                  .ToArray();

            var selectedFolder = targetFrameworks
                                 .Select(name => frameworkFolders.FirstOrDefault(folder => Path.GetFileName(folder) == name))
                                 .FirstOrDefault(folder => folder != null) ?? "";
            string[] unusedFolders = folders.Union(frameworkFolders)
                                            .Where(folder => folder != unityFolder && folder != selectedFolder)
                                            .ToArray();

            var hasUsedFile = files.Any(file => !unusedFolders.Any(folder => file.StartsWith(folder + "/")));
            var hasLibrary = files.Any(file => Path.GetFileName(file) != "_._");
            return new LibrarySelection(selectedFolder, unusedFolders, hasUsedFile || !hasLibrary);
        }

        private static string[] GetFoldersIn(string parent, IEnumerable<string> files)
        {
            // A file in a folder has another slash after the parent, and the path up to that slash is the folder.
            return files.Where(file => file.StartsWith(parent + "/", StringComparison.OrdinalIgnoreCase))
                        .Select(file => (file, end: file.IndexOf('/', parent.Length + 1)))
                        .Where(path => path.end >= 0)
                        .Select(path => path.file.Substring(0, path.end))
                        .Distinct()
                        .ToArray();
        }
    }
}