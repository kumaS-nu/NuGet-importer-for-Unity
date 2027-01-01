using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace kumaS.NuGetImporter.Editor.DataClasses
{
    /// <summary>
    /// <para>Operation to continue after restarting Unity. It is saved in files to be passed over the restart.</para>
    /// <para>Unityの再起動後に続ける操作の内容。再起動を越えて渡すために、ファイルに保存する。</para>
    /// </summary>
    internal sealed class RestartInfo
    {
        private const string InstallFile = "WillInstall.xml";
        private const string UninstallFile = "WillUninstall.xml";
        private const string RootFile = "WillRoot.xml";

        /// <value>
        /// <para>Packages to install. Empty when the operation only uninstalls packages.</para>
        /// <para>インストールするパッケージ。アンインストールだけの操作では空。</para>
        /// </value>
        internal ICollection<Package> Install { get; }

        /// <value>
        /// <para>Packages to uninstall. Their directories are deleted before the restart, but they remain in packages.config until the operation ends.</para>
        /// <para>アンインストールするパッケージ。ディレクトリは再起動の前に削除されるが、操作が終わるまで packages.config には残る。</para>
        /// </value>
        internal ICollection<Package> Uninstall { get; }

        /// <value>
        /// <para>Root packages after the operation.</para>
        /// <para>操作後のルートのパッケージ。</para>
        /// </value>
        internal ICollection<Package> Root { get; }

        internal RestartInfo(IEnumerable<Package> install, IEnumerable<Package> uninstall, IEnumerable<Package> root)
        {
            Install = install.ToArray();
            Uninstall = uninstall.ToArray();
            Root = root.ToArray();
        }

        /// <summary>
        /// <para>Whether an operation to continue after the restart is saved.</para>
        /// <para>再起動後に続ける操作が保存されているか。</para>
        /// </summary>
        /// <param name="directory">
        /// <para>Directory of the files.</para>
        /// <para>ファイルのあるディレクトリ。</para>
        /// </param>
        /// <returns>
        /// <para>True if it is saved.</para>
        /// <para>保存されているとき、true。</para>
        /// </returns>
        internal static bool Exists(string directory)
        {
            return File.Exists(Path.Combine(directory, InstallFile));
        }

        /// <summary>
        /// <para>Read the saved files. Exists must be true.</para>
        /// <para>保存されたファイルを読み込む。Exists が true である必要がある。</para>
        /// </summary>
        /// <param name="directory">
        /// <para>Directory of the files.</para>
        /// <para>ファイルのあるディレクトリ。</para>
        /// </param>
        /// <returns>
        /// <para>The saved content.</para>
        /// <para>保存された内容。</para>
        /// </returns>
        internal static RestartInfo Read(string directory)
        {
            return new RestartInfo(
                ReadPackages(Path.Combine(directory, InstallFile)),
                ReadPackages(Path.Combine(directory, UninstallFile)),
                ReadPackages(Path.Combine(directory, RootFile))
            );
        }

        /// <summary>
        /// <para>Save the content in files.</para>
        /// <para>内容をファイルに保存する。</para>
        /// </summary>
        /// <param name="directory">
        /// <para>Directory to save the files in.</para>
        /// <para>ファイルを保存するディレクトリ。</para>
        /// </param>
        internal void Save(string directory)
        {
            SavePackages(Path.Combine(directory, UninstallFile), Uninstall);
            SavePackages(Path.Combine(directory, RootFile), Root);

            // Exists checks this file, so save it after the others. Otherwise, files saved halfway could be read.
            SavePackages(Path.Combine(directory, InstallFile), Install);
        }

        /// <summary>
        /// <para>Delete the saved files. Nothing happens if they do not exist.</para>
        /// <para>保存されたファイルを削除する。無いときは何もしない。</para>
        /// </summary>
        /// <param name="directory">
        /// <para>Directory of the files.</para>
        /// <para>ファイルのあるディレクトリ。</para>
        /// </param>
        internal static void Delete(string directory)
        {
            // Delete the file checked by Exists first, for the same reason as in Save.
            foreach (var file in new[] { InstallFile, UninstallFile, RootFile })
            {
                File.Delete(Path.Combine(directory, file));
            }
        }

        private static IEnumerable<Package> ReadPackages(string path)
        {
            using var file = new StreamReader(path);
            return ((InstalledPackages)InstalledPackages.Serializer.Deserialize(file)).Package;
        }

        private static void SavePackages(string path, IEnumerable<Package> packages)
        {
            using var file = new StreamWriter(path);
            InstalledPackages.Serializer.Serialize(file, new InstalledPackages { Package = packages.ToList() });
        }
    }
}
