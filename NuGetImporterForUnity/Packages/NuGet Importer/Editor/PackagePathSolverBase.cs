using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using kumaS.NuGetImporter.Editor.DataClasses;

namespace kumaS.NuGetImporter.Editor
{
    /// <summary>
    /// <para>Base class for resolving package paths.</para>
    /// <para>パッケージのパスを解決するための基底クラス。</para>
    /// </summary>
    internal abstract class PackagePathSolverBase
    {
        /// <summary>
        /// <para>Get the path to the installation location.</para>
        /// <para>インストール先のパスを取得。</para>
        /// </summary>
        /// <param name="package">
        /// <para>Target package.</para>
        /// <para>対象のパッケージ。</para>
        /// </param>
        /// <returns>
        /// <para>Path.</para>
        /// <para>パス。</para>
        /// </returns>
        internal abstract Task<string> InstallPath(Package package);

        /// <summary>
        /// <para>Get the path to the installation location.</para>
        /// <para>インストール先のパスを取得。</para>
        /// </summary>
        /// <param name="packageName">
        /// <para>Target package name.</para>
        /// <para>対象のパッケージ名。</para>
        /// </param>
        /// <param name="version">
        /// <para>Target package version.</para>
        /// <para>対象のパッケージバージョン。</para>
        /// </param>
        /// <returns>
        /// <para>Path.</para>
        /// <para>パス。</para>
        /// </returns>
        internal abstract Task<string> InstallPath(string packageName, string version);

        /// <summary>
        /// <para>Whether the directory of the package exists. Unlike getting the path, this does not need network access.</para>
        /// <para>パッケージのディレクトリが存在するか。パスの取得と違い、通信を必要としない。</para>
        /// </summary>
        /// <param name="package">
        /// <para>Target package.</para>
        /// <para>対象のパッケージ。</para>
        /// </param>
        /// <returns>
        /// <para>True if the directory exists.</para>
        /// <para>ディレクトリが存在するとき、true。</para>
        /// </returns>
        internal abstract bool IsPlaced(Package package);

        /// <summary>
        /// <para>Get the path to the top directory of the analyzer.</para>
        /// <para>アナライザーのトップディレクトリのパスを取得。</para>
        /// </summary>
        /// <param name="package">
        /// <para>Target package.</para>
        /// <para>対象のパッケージ。</para>
        /// </param>
        /// <returns>
        /// <para>Path. However, if the analyzer does not exist, an empty string is returned.</para>
        /// <para>パス。ただしアナライザーが存在しないときは空文字列が返る。</para>
        /// </returns>
        /// <exception cref="System.InvalidOperationException">
        /// <para>Thrown when a package is not installed.</para>
        /// <para>パッケージがインストールされていないときに投げられる。</para>
        /// </exception>
        internal async Task<string> AnalyzerPath(Package package)
        {
            var installPath = await InstallPath(package);
            return AnalyzerPathInternal(installPath);
        }

        /// <summary>
        /// <para>Get the path to the top directory of the analyzer.</para>
        /// <para>アナライザーのトップディレクトリのパスを取得。</para>
        /// </summary>
        /// <param name="packageName">
        /// <para>Target package name.</para>
        /// <para>対象のパッケージ名。</para>
        /// </param>
        /// <param name="version">
        /// <para>Target package version.</para>
        /// <para>対象のパッケージバージョン。</para>
        /// </param>
        /// <returns>
        /// <para>Path. However, if the analyzer does not exist, an empty string is returned.</para>
        /// <para>パス。ただしアナライザーが存在しないときは空文字列が返る。</para>
        /// </returns>
        /// <exception cref="System.InvalidOperationException">
        /// <para>Thrown when a package is not installed.</para>
        /// <para>パッケージがインストールされていないときに投げられる。</para>
        /// </exception>
        internal async Task<string> AnalyzerPath(string packageName, string version)
        {
            var installPath = await InstallPath(packageName, version);
            return AnalyzerPathInternal(installPath);
        }

        private string AnalyzerPathInternal(string installPath)
        {
            if (!Directory.Exists(installPath))
            {
                throw new InvalidOperationException("This package is not installed.");
            }

            var analyzerRootPath = Path.Combine(installPath, "analyzers", "dotnet");
            var analyzerLanguagePath = Path.Combine(analyzerRootPath, "cs");

            if (Directory.Exists(analyzerLanguagePath))
            {
                return analyzerLanguagePath;
            }

            if (!Directory.Exists(analyzerRootPath))
            {
                return "";
            }

            if (Directory.EnumerateFiles(analyzerRootPath).Any(path => !path.EndsWith(".meta")))
            {
                return analyzerRootPath;
            }

            return "";
        }

        /// <summary>
        /// <para>Get the path to the top directory of the library.</para>
        /// <para>ライブラリのトップディレクトリのパスを取得。</para>
        /// </summary>
        /// <param name="package">
        /// <para>Target package.</para>
        /// <para>対象のパッケージ。</para>
        /// </param>
        /// <returns>
        /// <para>Path. However, if the managed library does not exist, an empty string is returned.</para>
        /// <para>パス。ただしマネージドライブラリが存在しないときは空文字列が返る。</para>
        /// </returns>
        /// <exception cref="System.InvalidOperationException">
        /// <para>Thrown when a package is not installed.</para>
        /// <para>パッケージがインストールされていないときに投げられる。</para>
        /// </exception>
        internal async Task<string> LibraryPath(Package package)
        {
            var installPath = await InstallPath(package);
            return LibraryPathInternal(installPath);
        }

        /// <summary>
        /// <para>Get the path to the top directory of the library.</para>
        /// <para>ライブラリのトップディレクトリのパスを取得。</para>
        /// </summary>
        /// <param name="packageName">
        /// <para>Target package name.</para>
        /// <para>対象のパッケージ名。</para>
        /// </param>
        /// <param name="version">
        /// <para>Target package version.</para>
        /// <para>対象のパッケージバージョン。</para>
        /// </param>
        /// <returns>
        /// <para>Path. However, if the managed library does not exist, an empty string is returned.</para>
        /// <para>パス。ただしマネージドライブラリが存在しないときは空文字列が返る。</para>
        /// </returns>
        /// <exception cref="System.InvalidOperationException">
        /// <para>Thrown when a package is not installed.</para>
        /// <para>パッケージがインストールされていないときに投げられる。</para>
        /// </exception>
        internal async Task<string> LibraryPath(string packageName, string version)
        {
            var installPath = await InstallPath(packageName, version);
            return LibraryPathInternal(installPath);
        }

        private string LibraryPathInternal(string installPath)
        {
            if (!Directory.Exists(installPath))
            {
                throw new InvalidOperationException("This package is not installed.");
            }

            var managedPath = Path.Combine(installPath, "lib");
            if (!Directory.Exists(managedPath))
            {
                return "";
            }
            var frameworkPath = Directory.EnumerateDirectories(managedPath);
            return frameworkPath.FirstOrDefault() ?? "";
        }

        /// <summary>
        /// <para>Get the path to the Unity Editor directory of the library.</para>
        /// <para>ライブラリのUnity Editorディレクトリのパスを取得。</para>
        /// </summary>
        /// <param name="package">
        /// <para>Target package.</para>
        /// <para>対象のパッケージ。</para>
        /// </param>
        /// <returns>
        /// <para>Path. However, if the directory for Unity Editor does not exist, an empty string is returned.</para>
        /// <para>パス。ただしUnity Editor用のディレクトリが存在しないときは空文字列が返る。</para>
        /// </returns>
        /// <exception cref="System.InvalidOperationException">
        /// <para>Thrown when a package is not installed.</para>
        /// <para>パッケージがインストールされていないときに投げられる。</para>
        /// </exception>
        internal async Task<string> UnityEditorPath(Package package)
        {
            var installPath = await InstallPath(package);
            return UnityEditorPathInternal(installPath);
        }

        /// <summary>
        /// <para>Get the path to the Unity Editor directory of the library.</para>
        /// <para>ライブラリのUnity Editorディレクトリのパスを取得。</para>
        /// </summary>
        /// <param name="packageName">
        /// <para>Target package name.</para>
        /// <para>対象のパッケージ名。</para>
        /// </param>
        /// <param name="version">
        /// <para>Target package version.</para>
        /// <para>対象のパッケージバージョン。</para>
        /// </param>
        /// <returns>
        /// <para>Path. However, if the directory for Unity Editor does not exist, an empty string is returned.</para>
        /// <para>パス。ただしUnity Editor用のディレクトリが存在しないときは空文字列が返る。</para>
        /// </returns>
        /// <exception cref="System.InvalidOperationException">
        /// <para>Thrown when a package is not installed.</para>
        /// <para>パッケージがインストールされていないときに投げられる。</para>
        /// </exception>
        internal async Task<string> UnityEditorPath(string packageName, string version)
        {
            var installPath = await InstallPath(packageName, version);
            return UnityEditorPathInternal(installPath);
        }

        private string UnityEditorPathInternal(string installPath)
        {
            if (!Directory.Exists(installPath))
            {
                throw new InvalidOperationException("This package is not installed.");
            }

            var editorPath = Path.Combine(installPath, "Unity", "Editor");
            return !Directory.Exists(editorPath) ? "" : editorPath;
        }
    }
}
