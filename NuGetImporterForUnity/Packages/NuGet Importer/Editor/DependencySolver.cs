using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using kumaS.NuGetImporter.Editor.DataClasses;

namespace kumaS.NuGetImporter.Editor
{
    /// <summary>
    /// <para>Class that provides a method to resolve package dependencies. Packages existing out of control are not resolved and not included in the results, because their dependencies are regarded as existing too. Even if only stable versions are used, the versions already installed can be selected.</para>
    /// <para>依存関係を解決するメソッドを提供するクラス。管理外にあるパッケージは、依存先も既にあるものとみなすので、解決せず、結果にも含めない。安定版のみをつかうときでも、既にインストールされているバージョンは選択できる。</para>
    /// </summary>
    public static class DependencySolver
    {
        /// <summary>
        /// <para>Find the required packages in the installed and specified packages.</para>
        /// <para>インストールされたパッケージと指定したパッケージを元に必要なパッケージを探す。</para>
        /// </summary>
        /// <param name="packageId">
        /// <para>Package id</para>
        /// <para>パッケージのid</para>
        /// </param>
        /// <param name="version">
        /// <para>Package version</para>
        /// <para>パッケージのバージョン</para>
        /// </param>
        /// <param name="controlledPackages">
        /// <para>List of packages currently under control.</para>
        /// <para>現在制御下にあるパッケージ一覧。</para>
        /// </param>
        /// <param name="onlyStable">
        /// <para>Whether use only stable version.</para>
        /// <para>安定版のみつかうか。</para>
        /// </param>
        /// <param name="method">
        /// <para>Method to select a version.</para>
        /// <para>バージョンを選択する方法。</para>
        /// </param>
        /// <returns>
        /// <para>Required packages include installed and specified ones.</para>
        /// <para>インストール済みや、指定したものを含んだ必要なパッケージ。</para>
        /// </returns>
        /// <exception cref="System.InvalidOperationException">
        /// <para>Thrown when dependency conflict occered.</para>
        /// <para>依存関係に衝突があるときthrowされる。</para>
        /// </exception>
        /// <exception cref="System.ArgumentException">
        /// <para>Thrown when there is a circular reference or there is no version of package.</para>
        /// <para>循環参照があるときまたはパッケージのバージョンがないときthrowされる。</para>
        /// </exception>
        public static async Task<List<Package>> FindRequiredPackages(
            string packageId,
            string version,
            ReadOnlyControlledPackages controlledPackages,
            bool onlyStable = true,
            VersionSelectMethod method = VersionSelectMethod.Suit
        )
        {
            IEnumerable<(CaseInsensitiveString packageId, string version)> packageList =
                new List<(CaseInsensitiveString packageId, string version)>() { (packageId, version) };
            packageList = packageList.Concat(controlledPackages.Root.Select(package => (id: package.ID, version: package.Version)));
            IEnumerable<Package> requiredPackages =
                await GetInputedRequiredPackageList(packageList, controlledPackages, onlyStable, method);
            return requiredPackages.ToList();
        }

        /// <summary>
        /// <para>Find the required packages when change package version.</para>
        /// <para>パッケージのバージョンを変更する時に必要なパッケージを探す。</para>
        /// </summary>
        /// <param name="packageId">
        /// <para>Package id</para>
        /// <para>パッケージのid</para>
        /// </param>
        /// <param name="version">
        /// <para>Package version</para>
        /// <para>パッケージのバージョン</para>
        /// </param>
        /// <param name="controlledPackages">
        /// <para>List of packages currently under control.</para>
        /// <para>現在制御下にあるパッケージ一覧。</para>
        /// </param>
        /// <param name="onlyStable">
        /// <para>Whether use only stable version.</para>
        /// <para>安定版のみつかうか。</para>
        /// </param>
        /// <param name="method">
        /// <para>Method to select a version.</para>
        /// <para>バージョンを選択する方法。</para>
        /// </param>
        /// <returns>
        /// <para>Required packages include installed and specified ones.</para>
        /// <para>インストール済みや、指定したものを含んだ必要なパッケージ。</para>
        /// </returns>
        /// <exception cref="System.InvalidOperationException">
        /// <para>Thrown when dependency conflict occered.</para>
        /// <para>依存関係に衝突があるときthrowされる。</para>
        /// </exception>
        /// <exception cref="System.ArgumentException">
        /// <para>Thrown when there is a circular reference or there is no version of package.</para>
        /// <para>循環参照があるときまたはパッケージのバージョンがないときthrowされる。</para>
        /// </exception>
        public static async Task<List<Package>> FindRequiredPackagesWhenChangeVersion(
            string packageId,
            string version,
            ReadOnlyControlledPackages controlledPackages,
            bool onlyStable = true,
            VersionSelectMethod method = VersionSelectMethod.Suit
        )
        {
            IEnumerable<(CaseInsensitiveString packageId, string version)> packageList = controlledPackages.Root
                .Where(package => package.ID != packageId)
                .Select(package => (id: package.ID, version: package.Version));
            packageList = packageList.Append((packageId, version)).ToArray();
            IEnumerable<Package> requiredPackages =
                await GetInputedRequiredPackageList(packageList, controlledPackages, onlyStable, method);
            return requiredPackages.ToList();
        }

        /// <summary>
        /// <para>Find the required packages in the installed package.</para>
        /// <para>インストール済みのものから必要なパッケージを探す。</para>
        /// </summary>
        /// <param name="controlledPackages">
        /// <para>List of packages currently under control.</para>
        /// <para>現在制御下にあるパッケージ一覧。</para>
        /// </param>
        /// <param name="onlyStable">
        /// <para>Whether use only stable version.</para>
        /// <para>安定版のみつかうか。</para>
        /// </param>
        /// <param name="method">
        /// <para>Method to select a version.</para>
        /// </param>
        /// <para>バージョンを選択する方法。</para>
        /// <returns>
        /// <para>Required packages include installed and specified ones.</para>
        /// <para>インストール済みや、指定したものを含んだ必要なパッケージ。</para>
        /// </returns>
        /// <exception cref="System.InvalidOperationException">
        /// <para>Thrown when dependency conflict occered.</para>
        /// <para>依存関係に衝突があるときthrowされる。</para>
        /// </exception>
        /// <exception cref="System.ArgumentException">
        /// <para>Thrown when there is a circular reference or there is no version of package.</para>
        /// <para>循環参照があるときまたはパッケージのバージョンがないときthrowされる。</para>
        /// </exception>
        public static async Task<List<Package>> CheckAllPackage(
            ReadOnlyControlledPackages controlledPackages,
            bool onlyStable = true,
            VersionSelectMethod method = VersionSelectMethod.Suit
        )
        {
            IEnumerable<(CaseInsensitiveString packageId, string version)> packageList =
                controlledPackages.Root.Select(package => (id: package.ID, version: package.Version)).ToArray();
            IEnumerable<Package> requiredPackages =
                await GetInputedRequiredPackageList(packageList, controlledPackages, onlyStable, method);
            return requiredPackages.ToList();
        }

        /// <summary>
        /// <para>Find removable packages when the specified package is removed. The dependencies of the installed versions are used, so no version is selected here.</para>
        /// <para>特定のパッケージを除去した際取り除けるパッケージを探す。インストール済みのバージョンの依存関係を使うので、ここではバージョンを選択しない。</para>
        /// </summary>
        /// <param name="removePackageId">
        /// <para>Remove package.</para>
        /// <para>除去するパッケージ。</para>
        /// </param>
        /// <param name="controlledPackages">
        /// <para>List of packages currently under control.</para>
        /// <para>現在制御下にあるパッケージ一覧。</para>
        /// </param>
        /// <returns>
        /// <para>Removable packages.</para>
        /// <para>除去可能なパッケージ。</para>
        /// </returns>
        /// <exception cref="System.ArgumentException">
        /// <para>Thrown when the catalog of an installed package does not have the installed version.</para>
        /// <para>インストール済みのパッケージのカタログに、そのバージョンがないときthrowされる。</para>
        /// </exception>
        public static async Task<List<Package>> FindRemovablePackages(
            string removePackageId,
            ReadOnlyControlledPackages controlledPackages
        )
        {
            var neededPackages = new List<Package>();
            Package[] foundPackages = controlledPackages.Root
                                                        .Where(root => root.ID != removePackageId && !IsExisting(root.ID, controlledPackages))
                                                        .ToArray();
            while (foundPackages.Any())
            {
                neededPackages.AddRange(foundPackages);
                IEnumerable<Dependency>[] dependencies = await Task.WhenAll(
                    foundPackages.Select(package => GetDependenciesOfInstalledVersion(package, controlledPackages))
                );
                foundPackages = controlledPackages.Installed
                                                  .Where(installed => dependencies.SelectMany(list => list).Any(dependency => installed.ID == dependency.id))
                                                  .Except(neededPackages)
                                                  .ToArray();
            }

            return controlledPackages.Installed
                                     .Where(installed => neededPackages.All(needed => needed.ID != installed.ID))
                                     .ToList();
        }

        private static async Task<IEnumerable<Dependency>> GetDependenciesOfInstalledVersion(
            Package package,
            ReadOnlyControlledPackages controlledPackages
        )
        {
            Catalog catalog = await NuGet.GetCatalog(package.ID.ToString());
            Catalogentry catalogEntry = catalog.FindEntry(package.Version)
                                        ?? throw new ArgumentException($"{package.ID} does not have version {package.Version}.");
            return GetDependencies(SelectDependencyGroups(catalogEntry, FrameworkName.TARGET), controlledPackages);
        }

        private static async Task<IEnumerable<Package>> GetInputedRequiredPackageList(
            IEnumerable<(CaseInsensitiveString, string)> packages,
            ReadOnlyControlledPackages controlledPackages,
            bool onlyStable,
            VersionSelectMethod method
        )
        {
            IEnumerable<DependencyNode> dependency = await GetInputedDependencyList(packages, controlledPackages, onlyStable, method);
            return dependency.Select(
                package =>
                {
                    var pkg = new Package
                    {
                        ID = package.PackageName,
                        TargetFramework = package.TargetFramework,
                        VersionField = package.Version
                    };
                    return pkg;
                }
            );
        }

        private static async Task<IEnumerable<DependencyNode>> GetInputedDependencyList(
            IEnumerable<(CaseInsensitiveString id, string version)> packages,
            ReadOnlyControlledPackages controlledPackages,
            bool onlyStable,
            VersionSelectMethod method
        )
        {
            var confirmedNode = new List<DependencyNode>();
            var tasks = new List<Task>();
            var allNode = new Dictionary<CaseInsensitiveString, List<DependencyNode>>();
            List<string> targetFramework = FrameworkName.TARGET;

            // First, search for packages that may be necessary.
            foreach (var (packageId, version) in packages.Where(package => !IsExisting(package.id, controlledPackages)))
            {
                var node = new DependencyNode(packageId, "[" + version + "]");
                lock (tasks)
                {
                    tasks.Add(FindDependency(node, controlledPackages, targetFramework, allNode, onlyStable, method));
                }
            }

            await Task.WhenAll(tasks);

            // Find the package with the top-level dependency.
            foreach (KeyValuePair<CaseInsensitiveString, List<DependencyNode>> dic in allNode)
            {
                if (dic.Value.Count == 1 && dic.Value[0].DependedNode.Count == 0)
                {
                    confirmedNode.Add(dic.Value[0]);
                }
            }

            // NuGet does not allow circular references, so we can always determine the package from the top-level dependency.
            while (confirmedNode.Count != allNode.Count)
            {
                ICollection<CaseInsensitiveString> confirmedPackage = confirmedNode.Select(package => package.PackageName).ToList();
                var topNodes = confirmedNode.SelectMany(node => node.DependingNode)
                                            .GroupBy(node => node.PackageName)
                                            .Select(group => group.First())
                                            .Where(
                                                node =>
                                                {
                                                    IEnumerable<CaseInsensitiveString> topParent = node.DependedNode
                                                        .Select(parent => parent.PackageName)
                                                        .Except(confirmedPackage);
                                                    return !topParent.Any()
                                                           && !confirmedPackage.Contains(node.PackageName);
                                                }
                                            )
                                            .ToList();

                foreach (List<DependencyNode> topNode in topNodes.Select(node => allNode[node.PackageName]))
                {
                    if (topNode.Count == 1)
                    {
                        confirmedNode.Add(topNode[0]);
                    }
                    else
                    {
                        var dependedPackage = new List<DependencyNode>();
                        SemVer mergedVersion = topNode[0].Version;
                        dependedPackage.AddRange(topNode[0].DependedNode);
                        try
                        {
                            foreach (DependencyNode top in topNode)
                            {
                                dependedPackage.AddRange(top.DependedNode);
                                mergedVersion = mergedVersion.Merge(top.Version);
                            }

                            // Merge only handles the ranges, so check here that a version matching the settings exists.
                            mergedVersion.GetSuitVersion(onlyStable, method, GetInstalledVersions(topNode[0].PackageName, controlledPackages));
                        }
                        catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
                        {
                            throw new InvalidOperationException(
                                "Found dependency conflict. At\n"
                                + string.Join(
                                    "\n",
                                    topNode.SelectMany(node => node.DependedNode)
                                           .Select(
                                               depended => depended.PackageName
                                                           + " "
                                                           + depended.Version.SelectedVersion
                                           )
                                )
                            );
                        }

                        var margeNode = new DependencyNode(topNode[0].PackageName, mergedVersion.AllowedVersion);
                        while (topNode.Count != 0)
                        {
                            DeleteDependency(topNode[0], allNode);
                        }

                        margeNode.DependedNode.AddRange(dependedPackage);
                        await FindDependency(margeNode, controlledPackages, targetFramework, allNode, onlyStable, method);
                        confirmedNode.Add(margeNode);
                    }
                }
            }

            return confirmedNode;
        }

        private static bool IsExisting(CaseInsensitiveString packageId, ReadOnlyControlledPackages controlledPackages)
        {
            return controlledPackages.Existing.Any(existing => existing.ID == packageId);
        }

        private static IEnumerable<string> GetInstalledVersions(CaseInsensitiveString packageId, ReadOnlyControlledPackages controlledPackages)
        {
            return controlledPackages.Installed.Where(installed => installed.ID == packageId).Select(installed => installed.Version);
        }

        private static async Task FindDependency(
            DependencyNode node,
            ReadOnlyControlledPackages controlledPackages,
            List<string> targetFramework,
            Dictionary<CaseInsensitiveString, List<DependencyNode>> allNode,
            bool onlyStable,
            VersionSelectMethod method
        )
        {
            Catalog catalog = await NuGet.GetCatalog(node.PackageName.ToString());
            node.Version.ExistVersion = catalog.GetAllVersion();
            node.Version.SelectedVersion = node.Version.GetSuitVersion(onlyStable, method, GetInstalledVersions(node.PackageName, controlledPackages));
            lock (allNode)
            {
                if (allNode.TryGetValue(node.PackageName, out List<DependencyNode> samePackage))
                {
                    samePackage.Add(node);
                }
                else
                {
                    allNode.Add(node.PackageName, new List<DependencyNode>() { node });
                }
            }

            Catalogentry catalogEntry = catalog.GetAllCatalogEntry()
                                               .FirstOrDefault(entry => entry.version == node.Version.SelectedVersion);

            if (catalogEntry == default)
            {
                throw new ArgumentException("There is no such version of that package.");
            }

            Dependencygroup[] dependencyGroups = SelectDependencyGroups(catalogEntry, targetFramework);
            var groupFramework = dependencyGroups.LastOrDefault()?.targetFramework;
            node.TargetFramework = string.IsNullOrEmpty(groupFramework) ? targetFramework.First() : groupFramework;

            await Task.WhenAll(
                GetDependencies(dependencyGroups, controlledPackages).Select(
                    dependency => FindChildDependency(
                        dependency.id,
                        dependency.range,
                        node,
                        controlledPackages,
                        targetFramework,
                        allNode,
                        onlyStable,
                        method
                    )
                )
            );
        }

        // Both the group without a framework and the group of the most preferred framework are used.
        private static Dependencygroup[] SelectDependencyGroups(Catalogentry catalogEntry, List<string> targetFramework)
        {
            Dependencygroup[] groups = catalogEntry.dependencyGroups ?? Array.Empty<Dependencygroup>();
            IEnumerable<Dependencygroup> commonGroup = groups.Where(group => string.IsNullOrEmpty(group.targetFramework))
                                                             .Take(1);
            IEnumerable<Dependencygroup> preferredGroup = groups.Where(group => targetFramework.Contains(group.targetFramework))
                                                                .OrderBy(group => targetFramework.IndexOf(group.targetFramework))
                                                                .Take(1);
            return commonGroup.Concat(preferredGroup).ToArray();
        }

        private static IEnumerable<Dependency> GetDependencies(
            IEnumerable<Dependencygroup> dependencyGroups,
            ReadOnlyControlledPackages controlledPackages
        )
        {
            return dependencyGroups.SelectMany(group => group.dependencies ?? Array.Empty<Dependency>())
                                   .Where(
                                       dependency => !StandardLibraries.PackageIds.Contains(dependency.id)
                                                     && !NuGetImporterSettings.Instance.IgnorePackages.Contains(dependency.id)
                                                     && !IsExisting(dependency.id, controlledPackages)
                                   );
        }

        private static async Task FindChildDependency(
            string packageName,
            string allowedVersion,
            DependencyNode parent,
            ReadOnlyControlledPackages controlledPackages,
            List<string> targetFramework,
            Dictionary<CaseInsensitiveString, List<DependencyNode>> allNode,
            bool onlyStable,
            VersionSelectMethod method
        )
        {
            var childNode = new DependencyNode(packageName, allowedVersion);
            parent.DependingNode.Add(childNode);
            childNode.DependedNode.Add(parent);
            EnsureNoCircularReference(childNode);
            await FindDependency(childNode, controlledPackages, targetFramework, allNode, onlyStable, method);
        }

        private static void EnsureNoCircularReference(
            DependencyNode node,
            CaseInsensitiveString targetName = default,
            List<string> log = null
        )
        {
            if (targetName == default)
            {
                targetName = node.PackageName;
            }

            log ??= new List<string>() { targetName.ToString() };

            foreach (DependencyNode depended in node.DependedNode)
            {
                log.Add(depended.PackageName.ToString());

                if (depended.PackageName == targetName)
                {
                    log.Reverse();
                    throw new ArgumentException(
                        "Find circular reference." + log.Aggregate((now, next) => now + " -> " + next)
                    );
                }

                EnsureNoCircularReference(depended, targetName, log);
            }
        }

        private static void DeleteDependency(DependencyNode node, Dictionary<CaseInsensitiveString, List<DependencyNode>> allNode)
        {
            foreach (DependencyNode parent in node.DependedNode)
            {
                parent.DependingNode.Remove(node);
            }

            lock (allNode)
            {
                allNode[node.PackageName].Remove(node);
                if (allNode[node.PackageName].Count == 0)
                {
                    allNode.Remove(node.PackageName);
                }
            }

            // Delete in reverse order so that the index doesn't change.
            for (var i = node.DependingNode.Count - 1; i >= 0; i--)
            {
                DeleteDependency(node.DependingNode[i], allNode);
            }

            node.DependedNode.Clear();
            node.DependingNode.Clear();
        }
    }
}
