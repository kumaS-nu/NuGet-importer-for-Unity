using System.IO;
using System.Threading.Tasks;

using kumaS.NuGetImporter.Editor.DataClasses;

namespace kumaS.NuGetImporter.Editor
{
    /// <summary>
    /// <para>Class for resolving the path of packages to be installed in Assets.</para>
    /// <para>Assetsにインストールするパッケージのパスを解決するためのクラス。</para>
    /// </summary>
    internal class AssetPathSolver : PackagePathSolverBase
    {
        /// <inheritdoc/>
        internal override Task<string> InstallPath(Package package)
        {
            return InstallPath(package.ID.ToString(), package.Version);
        }

#pragma warning disable CS1998
        /// <inheritdoc/>
        internal override async Task<string> InstallPath(string packageName, string version)
        {
            return GetInstallPath(packageName, version);
        }
#pragma warning restore CS1998

        /// <inheritdoc/>
        internal override bool IsPlaced(Package package)
        {
            return Directory.Exists(GetInstallPath(package.ID.ToString(), package.Version));
        }

        private static string GetInstallPath(string packageName, string version)
        {
            return Path.Combine(PackageManager.DataPath, "Packages", packageName.ToLowerInvariant() + "." + version.ToLowerInvariant());
        }
    }
}
