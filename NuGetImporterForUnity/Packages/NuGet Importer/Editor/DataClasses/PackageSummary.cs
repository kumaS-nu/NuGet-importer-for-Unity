using System.Collections.Generic;
using System.Linq;

using UnityEngine;

namespace kumaS.NuGetImporter.Editor.DataClasses
{
    public class PackageSummary
    {
        public CaseInsensitiveString PackageId { get; private set; }
        public string Title { get; private set; }
        public Texture2D Image { get; private set; }
        public string InstalledVersion { get; set; }
        public string SelectedVersion { get; set; }
        public List<string> AllVersion { get; private set; }
        public List<string> StableVersion { get; private set; }

        internal PackageSummary(Datum data, string installedVersion) : this(
            data.id,
            data.title,
            data.icon,
            installedVersion,
            data.GetAllVersion().AsEnumerable().Reverse().ToList(),
            installedVersion
        )
        { }

        internal PackageSummary(Catalog data, string selectedVersion)
        {
            Catalogentry catalogEntry = data.GetAllCatalogEntry().First(entry => entry.version == selectedVersion);
            PackageId = catalogEntry.id;
            Title = catalogEntry.title;
            Image = data.icon;
            SelectedVersion = selectedVersion;
            InstalledVersion = selectedVersion;
            AllVersion = data.GetAllVersion().AsEnumerable().Reverse().ToList();
            StableVersion = AllVersion.Where(IsStable).ToList();
        }

        public PackageSummary(
            string id,
            string title,
            Texture2D image,
            string selectedVersion,
            List<string> allVersion,
            string installedVersion = null
        )
        {
            PackageId = id;
            Title = title;
            Image = image;
            SelectedVersion = selectedVersion;
            InstalledVersion = installedVersion;
            // The installed version can be unlisted, and the search results do not have unlisted versions.
            AllVersion = installedVersion == null || allVersion.Contains(installedVersion)
                ? allVersion
                : SemVer.SortVersion(allVersion.Append(installedVersion));
            StableVersion = AllVersion.Where(IsStable).ToList();
        }

        /// <summary>
        /// <para>Get the versions to be displayed as options, in descending order. The installed version is always included, so that it can be repaired or uninstalled.</para>
        /// <para>選択肢として表示するバージョンを、降順で取得する。インストールされているバージョンは、修復やアンインストールができるように、常に含める。</para>
        /// </summary>
        /// <param name="onlyStable">
        /// <para>Whether only stable.</para>
        /// <para>安定版のみか。</para>
        /// </param>
        /// <returns>
        /// <para>Selectable versions. Empty if the package is not installed and has only development versions while only stable versions are used.</para>
        /// <para>選択できるバージョン。安定版のみのときに、インストールされておらず、開発版しか無ければ空。</para>
        /// </returns>
        internal List<string> GetSelectableVersions(bool onlyStable)
        {
            return onlyStable
                ? AllVersion.Where(version => IsStable(version) || version == InstalledVersion).ToList()
                : AllVersion;
        }

        private static bool IsStable(string version)
        {
            return !version.Contains('-') && version[0] != '0';
        }
    }
}
