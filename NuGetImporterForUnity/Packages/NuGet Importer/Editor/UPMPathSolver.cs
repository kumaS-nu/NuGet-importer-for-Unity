using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using kumaS.NuGetImporter.Editor.DataClasses;

namespace kumaS.NuGetImporter.Editor
{
    /// <summary>
    /// <para>Class for resolving the path of packages to be installed in UPM.</para>
    /// <para>UPMにインストールするパッケージのパスを解決するためのクラス。</para>
    /// </summary>
    internal class UPMPathSolver : PackagePathSolverBase
    {
        private static string PackagesPath { get => PackageManager.DataPath.Replace("Assets", "Packages"); }

        /// <inheritdoc/>
        internal override Task<string> InstallPath(Package package)
        {
            return InstallPath(package.ID.ToString(), package.Version);
        }

        /// <inheritdoc/>
        internal override async Task<string> InstallPath(string packageName, string version)
        {
            Catalog catalog = await NuGet.GetCatalog(packageName);
            Catalogentry selectedCatalog = catalog.FindEntry(version)
                                           ?? throw new ArgumentException($"{packageName} does not have version {version}.");
            return Path.Combine(PackagesPath, selectedCatalog.id);
        }

        /// <inheritdoc/>
        internal override bool IsPlaced(Package package)
        {
            // The directory is named after the ID in the catalog, which can be spelled in a different case from packages.config.
            return Directory.GetDirectories(PackagesPath).Any(directory => package.ID == Path.GetFileName(directory));
        }
    }
}
