using System.Collections.Generic;
using System.Linq;

namespace kumaS.NuGetImporter.Editor.DataClasses
{
    /// <summary>
    /// <para>List of packages under management that can only be read.</para>
    /// <para>読み込みのみ可能な管理下にあるパッケージ一覧。</para>
    /// </summary>
    public class ReadOnlyControlledPackages
    {
        public readonly IList<Package> Installed;
        public readonly IList<Package> Root;
        public readonly IList<Package> Existing;

        public ReadOnlyControlledPackages(
            InstalledPackages installedPackage,
            InstalledPackages rootPackage,
            InstalledPackages existingPackage
        )
        {
            Installed = installedPackage.Package.AsReadOnly();
            Root = rootPackage.Package.AsReadOnly();
            Existing = existingPackage.Package.AsReadOnly();
        }

        private ReadOnlyControlledPackages(
            IEnumerable<Package> installedPackage,
            IEnumerable<Package> rootPackage,
            IEnumerable<Package> existingPackage
        )
        {
            Installed = new List<Package>(installedPackage).AsReadOnly();
            Root = new List<Package>(rootPackage).AsReadOnly();
            Existing = new List<Package>(existingPackage).AsReadOnly();
        }

        public ReadOnlyControlledPackages Clone()
        {
            return new ReadOnlyControlledPackages(Installed, Root, Existing);
        }

        /// <summary>
        /// <para>Get the duplicate entries of the installed packages. All entries that have the same ID are included.</para>
        /// <para>インストール済みのパッケージのうち、重複した記載を取得する。同じIDの記載をすべて含む。</para>
        /// </summary>
        /// <returns>
        /// <para>Duplicate entries.</para>
        /// <para>重複した記載。</para>
        /// </returns>
        internal IEnumerable<Package> GetDuplicates()
        {
            return Installed.GroupBy(package => package.ID)
                            .Where(group => group.Count() > 1)
                            .SelectMany(group => group);
        }

        /// <summary>
        /// <para>Whether the package is installed in the given version. If there are duplicate entries, this returns false because it is uncertain which version the content is.</para>
        /// <para>パッケージが、与えられたバージョンでインストールされているか。重複した記載があるときは、中身がどのバージョンか定まらないのでfalseを返す。</para>
        /// </summary>
        /// <param name="package">
        /// <para>Package to be checked.</para>
        /// <para>調べるパッケージ。</para>
        /// </param>
        /// <returns>
        /// <para>Return true if the package has a single entry, and its version is the given one.</para>
        /// <para>パッケージの記載が1件だけで、そのバージョンが与えられたものであればtrueを返す。</para>
        /// </returns>
        internal bool IsInstalled(Package package)
        {
            Package[] registrations = Installed.Where(installed => installed.ID == package.ID).ToArray();
            return registrations.Length == 1 && registrations[0].Version == package.Version;
        }
    }
}
