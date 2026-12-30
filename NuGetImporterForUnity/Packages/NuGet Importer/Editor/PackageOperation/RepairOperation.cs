using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using kumaS.NuGetImporter.Editor.DataClasses;

namespace kumaS.NuGetImporter.Editor.PackageOperation
{
    /// <summary>
    /// <para>Base class of the operations that repair packages. The derived classes decide which packages to repair.</para>
    /// <para>パッケージを修復する操作の基底クラス。どのパッケージを修復するかは、派生クラスが決める。</para>
    /// </summary>
    internal abstract class RepairOperation : OperatePackage
    {
        protected override string FinishMessage { get => "The repair finished."; }

        /// <summary>
        /// <para>Remove the given packages and install them again. When there are duplicate entries of a package, only one of them is installed.</para>
        /// <para>与えられたパッケージを取り除き、入れ直す。重複した記載があるときは、1件だけを入れ直す。</para>
        /// </summary>
        /// <param name="brokenPackages">
        /// <para>Packages to repair. All entries that have the same ID must be included.</para>
        /// <para>修復するパッケージ。同じIDの記載は、すべて含まれている必要がある。</para>
        /// </param>
        /// <param name="controlledPackages">
        /// <para>List of packages currently under control.</para>
        /// <para>現在制御下にあるパッケージ一覧。</para>
        /// </param>
        /// <param name="operateLock">
        /// <para>Lock for this operation.</para>
        /// <para>この操作のために取得したロック。</para>
        /// </param>
        /// <returns>
        /// <para>Operation result</para>
        /// <para>操作結果。</para>
        /// </returns>
        protected Task<OperationResult> Repair(
            ICollection<Package> brokenPackages,
            ReadOnlyControlledPackages controlledPackages,
            PackageManager.OperateLock operateLock
        )
        {
            Package[] packagesToKeep = brokenPackages.GroupBy(package => package.ID)
                                                     .Select(group => SelectPackageToKeep(group.ToArray(), controlledPackages.Root))
                                                     .ToArray();
            Package[] rootPackages = controlledPackages.Root
                                                       .GroupBy(root => root.ID)
                                                       .Select(
                                                           group => packagesToKeep.FirstOrDefault(package => package.ID == group.Key)
                                                                    ?? group.First()
                                                       )
                                                       .ToArray();

            return ManipulatePackages(rootPackages, packagesToKeep, brokenPackages, controlledPackages, operateLock);
        }

        /// <summary>
        /// <para>Select the package to keep from the entries that have the same ID. The version specified by the user takes priority, and then the highest version.</para>
        /// <para>同じIDの記載から、残すパッケージを選ぶ。ユーザーが直接指定したバージョンを優先し、次に高いバージョンを優先する。</para>
        /// </summary>
        /// <param name="registeredPackages">
        /// <para>All entries that have the same ID. At least one is required.</para>
        /// <para>同じIDのすべての記載。1件以上必要。</para>
        /// </param>
        /// <param name="rootPackages">
        /// <para>Packages specified by the user.</para>
        /// <para>ユーザーが直接指定したパッケージ。</para>
        /// </param>
        /// <returns>
        /// <para>Package to keep.</para>
        /// <para>残すパッケージ。</para>
        /// </returns>
        internal static Package SelectPackageToKeep(
            IReadOnlyCollection<Package> registeredPackages,
            IEnumerable<Package> rootPackages
        )
        {
            Package[] specifiedPackages = registeredPackages.Where(
                                                                package => rootPackages.Any(
                                                                    root => root.ID == package.ID
                                                                            && root.Version == package.Version
                                                                )
                                                            )
                                                            .ToArray();
            IReadOnlyCollection<Package> candidates = specifiedPackages.Any() ? specifiedPackages : registeredPackages;
            var highestVersion = SemVer.SortVersion(candidates.Select(package => package.Version)).First();
            return candidates.First(package => package.Version == highestVersion);
        }
    }
}
