using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Serialization;

using kumaS.NuGetImporter.Editor.DataClasses;
using kumaS.NuGetImporter.Editor.PackageOperation;

using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.PackageManager;

using UnityEngine;

namespace kumaS.NuGetImporter.Editor
{
    /// <summary>
    /// <para>Class for managing packages.</para>
    /// <para>パッケージを管理するクラス。</para>
    /// </summary>
    public static partial class PackageManager
    {
        private const string IsRepairAttemptedKey = "kumaS.NuGetImporter.IsRepairAttempted";

        private static bool working = false;
        private static readonly XmlSerializer serializer = InstalledPackages.Serializer;

        private static string ProjectSettingsPath { get => DataPath.Replace("Assets", "ProjectSettings"); }
        private static string PackagePath { get => Path.Combine(DataPath, "packages.config"); }
        private static string RootPackagePath { get => Path.Combine(ProjectSettingsPath, "rootPackages.xml"); }
        private static string ExistingPackagePath { get => Path.Combine(ProjectSettingsPath, "existingPackages.xml"); }
        private static string PackageAsmNamesPath { get => Path.Combine(ProjectSettingsPath, "packageAsmNames.json"); }

        /// <value>
        /// <para>For Test.</para>
        /// </value>
        internal static InstalledPackages installed;

        /// <value>
        /// <para>For Test.</para>
        /// </value>
        internal static InstalledPackages rootPackage;

        /// <value>
        /// <para>For Test.</para>
        /// </value>
        internal static InstalledPackages existingPackage;

        /// <value>
        /// <para>For Test.</para>
        /// </value>
        internal static ReadOnlyControlledPackages controlledPackages;

        /// <value>
        /// <para>For Test.</para>
        /// </value>
        internal static ManagedPluginList packageAsmNames;

        /// <value>
        /// <para>Catalogs of installed packages.</para>
        /// <para>インストールされているパッケージのカタログ。</para>
        /// </value>
        internal static readonly Dictionary<CaseInsensitiveString, Catalog> installedCatalog = new Dictionary<CaseInsensitiveString, Catalog>();

        /// <value>
        /// <para>Path to install. 0:UPM・1:Assets/Plugins</para>
        /// <para>インストールする場所。0:UPM・1:Assets/Plugins</para>
        /// </value>
        internal static int installLocate = 0;

        /// <value>
        /// <para>Installed package.</para>
        /// <para>インストールされているパッケージ。</para>
        /// </value>
        internal static InstalledPackages Installed => installed;

        /// <summary>
        /// <para>Root packages.</para>
        /// <para>ルートのパッケージ。</para>
        /// </summary>
        internal static InstalledPackages RootPackage => rootPackage;

        /// <summary>
        /// <para>Packages that are not under control within a project.</para>
        /// <para>プロジェクト内で監理外にあるパッケージ。</para>
        /// </summary>
        internal static InstalledPackages ExistingPackage => existingPackage;

        /// <summary>
        /// <para>The name of the assembly included in the package.</para>
        /// <para>パッケージに含まれているアセンブリ名。</para>
        /// </summary>
        internal static ManagedPluginList PackageAsmNames => packageAsmNames;

        public static ReadOnlyControlledPackages ControlledPackages => controlledPackages.Clone();

        public static IReadOnlyDictionary<CaseInsensitiveString, Catalog> InstalledCatalog => installedCatalog;

        /// <summary>
        /// <para>Thread-safe Application.dataPath.</para>
        /// <para>スレッドセーフなApplication.dataPath。</para>
        /// </summary>
        public static string DataPath { get; private set; }

        /// <summary>
        /// <para>Save the package installation information.</para>
        /// <para>パッケージのインストール情報を保存する。</para>
        /// </summary>
        public static void Save()
        {
            using (var file = new StreamWriter(PackagePath, false))
            {
                serializer.Serialize(file, installed);
            }

            using (var file = new StreamWriter(RootPackagePath, false))
            {
                serializer.Serialize(file, rootPackage);
            }

            using (var file = new StreamWriter(ExistingPackagePath, false))
            {
                serializer.Serialize(file, existingPackage);
            }

            File.WriteAllText(PackageAsmNamesPath, JsonUtility.ToJson(packageAsmNames, true));
        }

        /// <summary>
        /// <para>Load the package installation information.</para>
        /// <para>パッケージのインストール情報を読み込む。</para>
        /// </summary>
        public static void Load()
        {
            if (File.Exists(PackagePath))
            {
                using var file = new StreamReader(PackagePath);
                installed = (InstalledPackages)serializer.Deserialize(file);
            }

            installed ??= new InstalledPackages();
            installed.Package ??= new List<Package>();

            if (File.Exists(Path.Combine(DataPath, "rootPackages.xml")))
            {
                using (var file = new StreamReader(Path.Combine(DataPath, "rootPackages.xml")))
                {
                    rootPackage = (InstalledPackages)serializer.Deserialize(file);
                }

                try
                {
                    File.Move(Path.Combine(DataPath, "rootPackages.xml"), RootPackagePath);
                    File.Delete(Path.Combine(DataPath, "rootPackages.xml.meta"));
                }
                catch (Exception)
                {
                    // ignore move/delete result
                }
            }
            else if (File.Exists(RootPackagePath))
            {
                using var file = new StreamReader(RootPackagePath);
                rootPackage = (InstalledPackages)serializer.Deserialize(file);
            }

            rootPackage ??= new InstalledPackages();
            rootPackage.Package ??= new List<Package>();

            if (File.Exists(ExistingPackagePath))
            {
                using var file = new StreamReader(ExistingPackagePath);
                existingPackage = (InstalledPackages)serializer.Deserialize(file);
            }

            existingPackage ??= new InstalledPackages();
            existingPackage.Package ??= new List<Package>();

            if (File.Exists(PackageAsmNamesPath))
            {
                packageAsmNames = JsonUtility.FromJson<ManagedPluginList>(File.ReadAllText(PackageAsmNamesPath));
            }

            packageAsmNames ??= new ManagedPluginList();

            packageAsmNames.managedList ??= new List<PackageManagedPluginList>();

            controlledPackages = new ReadOnlyControlledPackages(installed, rootPackage, existingPackage);
        }

        [InitializeOnLoadMethod]
        public static async void Boot()
        {
            // Otherwise, another process could repair the packages at the same time as the main process.
            if (!EditorProcess.IsMain)
            {
                return;
            }

            DataPath = Application.dataPath;

            // Unity does not wait for asynchronous processes before it starts the tests or the method given in the command line, so wait here until the packages are restored.
            try
            {
                WaitOnMainThread(PreparePackagesAsync());
            }
            catch (Exception e) when (Application.isBatchMode)
            {
                // Nobody sees the error in batch mode, so tell the failure by the exit code. Unity does not start the tests or the method after this.
                UnityEngine.Debug.LogError(
                    "NuGet importer: Unity ends with the exit code 1, because the packages could not be restored as written in packages.config. Solve the below error, and start Unity again.\n"
                    + e
                );
                EditorApplication.Exit(1);
                return;
            }

            await LoadInstalledCatalogs();
            NuGetImporterWindow.Initialize();
        }

        /// <summary>
        /// <para>Wait until the task ends, without returning the control to the editor. The rest of the task runs on the main thread while waiting. An exception of the task is thrown as it is.</para>
        /// <para>エディタに制御を戻さずに、タスクが終わるまで待つ。待つあいだ、タスクの続きをメインスレッドで実行する。タスクの例外は、そのまま投げる。</para>
        /// </summary>
        /// <param name="task">
        /// <para>Task to wait for.</para>
        /// <para>待つタスク。</para>
        /// </param>
        internal static void WaitOnMainThread(Task task)
        {
            // Unity has no public method to run the continuations waiting for the main thread, so call the internal one that the editor calls in every update.
            var runContinuations = (Action)Delegate.CreateDelegate(typeof(Action), SynchronizationContext.Current, "Exec");
            while (!task.IsCompleted)
            {
                try
                {
                    runContinuations();
                }
                catch (Exception e)
                {
                    // The exceptions of the task are kept in the task. This one comes from other code that also waits for the main thread, so it must not stop the wait.
                    UnityEngine.Debug.LogException(e);
                }

                Thread.Sleep(1);
            }

            task.GetAwaiter().GetResult();
        }

        private static async Task PreparePackagesAsync()
        {
            await RebootProcessAsync();

            // The code that depends on the packages can be compiled if they are placed, whether or not their catalogs can be obtained.
            PackagePathSolverBase pathSolver = GetPackagePathSolver();
            Package[] notPlaced = installed.Package.Where(package => !pathSolver.IsPlaced(package)).ToArray();
            if (notPlaced.Any())
            {
                PackageReadyState.SetUnReady();
                UnityEngine.Debug.LogWarning(
                    "NuGet importer: The packages are not ready to use, because the below packages are not installed. To install them, select \"NuGet Importer/Repair packages\" from the menu.\n"
                    + string.Join("\n", notPlaced.Select(package => $"{package.ID} {package.Version}"))
                );
            }
            else
            {
                PackageReadyState.SetReady();
            }
        }

        /// <summary>
        /// <para>Get the catalogs of the installed packages, and register them by package ID. The packages whose catalogs cannot be obtained are logged and skipped.</para>
        /// <para>インストールされているパッケージのカタログを取得し、パッケージIDをキーにして登録する。カタログを取得できないパッケージは、ログに出して飛ばす。</para>
        /// </summary>
        /// <returns>
        /// <para>Task</para>
        /// </returns>
        internal static async Task LoadInstalledCatalogs()
        {
            var requests = installed.Package.Select(package => package.ID)
                                    .Distinct()
                                    .ToDictionary(id => id, id => NuGet.GetCatalog(id.ToString()));
            try
            {
                await Task.WhenAll(requests.Values);
            }
            catch (Exception e)
            {
                IEnumerable<CaseInsensitiveString> failedIds = requests.Where(request => !request.Value.IsCompletedSuccessfully)
                                                                       .Select(request => request.Key);
                UnityEngine.Debug.LogWarning(
                    $"NuGet importer: Failed to get the information of {string.Join(", ", failedIds)}. Only the ID and the version are shown in the list of installed packages.\n{e}"
                );
            }

            lock (installedCatalog)
            {
                foreach ((CaseInsensitiveString id, Task<Catalog> request) in requests.Where(request => request.Value.IsCompletedSuccessfully))
                {
                    installedCatalog[id] = request.Result;
                }
            }
        }

        private static async Task RebootProcessAsync()
        {
            if (!RestartInfo.Exists(RootPath))
            {
                NuGetImporterSettings.EnsureSetProjectSettingsPath();

                if (Application.isBatchMode)
                {
                    // Unity reloads the scripts even after the repair fails, so without this the repair would be repeated endlessly.
                    if (!SessionState.GetBool(IsRepairAttemptedKey, false) && await IsNeedToFix())
                    {
                        // The repair gets the catalogs one by one, so get them together first to shorten the wait.
                        await LoadInstalledCatalogs();
                        SessionState.SetBool(IsRepairAttemptedKey, true);
                        OperationResult fixResult = await FixPackagesAsync(false);
                        if (fixResult.State != OperationState.Success)
                        {
                            throw new InvalidOperationException(fixResult.Message);
                        }
                    }
                }
                else if (NuGetImporterSettings.Instance.AutoPackagePlacementCheck)
                {
                    try
                    {
                        if (await IsNeedToFix())
                        {
                            await LoadInstalledCatalogs();
                            if (EditorUtility.DisplayDialog(
                                    "NuGet importer",
                                    "Some packages are not installed, or have duplicate entries in packages.config. Do you want to repair them?",
                                    "Yes",
                                    "No"
                                ))
                            {
                                OperationResult fixResult = await FixPackagesAsync(false);
                                EditorUtility.DisplayDialog("NuGet importer", fixResult.Message, "OK");
                            }
                        }
                    }
                    catch (InvalidOperationException)
                    { }
                }

                Load();
                return;
            }

            // The window can read the lists before the operation starts.
            Load();
            RestartInfo restartInfo = RestartInfo.Read(RootPath);
            await Task.Delay(1000);
            var operation = new RebootProcess(restartInfo);
            OperationResult result = await operation.Execute();

            if (NuGetImporterSettings.Instance.InstallMethod == InstallMethod.AsUPM)
            {
                DeleteAsAssetDirectory();
            }

            if (result.State == OperationState.Success)
            {
                rootPackage.Package.Clear();
                rootPackage.Package.AddRange(restartInfo.Root);
            }

            if (result.State != OperationState.Progress)
            {
                RestartInfo.Delete(RootPath);
            }

            Save();

            EditorUtility.DisplayDialog("NuGet importer", result.Message, "OK");
        }

        private static void DeleteAsAssetDirectory()
        {
            try
            {
                var dirs = Directory.GetDirectories(Path.Combine(DataPath, "Packages"));
                var files = Directory.GetFiles(Path.Combine(DataPath, "Packages"));
                if (dirs.Length != files.Length)
                {
                    return;
                }

                if (dirs.Length != 0 && Path.GetFileName(dirs[0]) != "Plugins")
                {
                    return;
                }

                Directory.Delete(Path.Combine(DataPath, "Packages"), true);
                File.Delete(Path.Combine(DataPath, "Packages.meta"));
            }
            catch (Exception)
            {
                // ignore delete result
            }
        }

        /// <summary>
        /// <para>Install the specified package.</para>
        /// <para>指定されたパッケージをインストールする。</para>
        /// </summary>
        /// <param name="packageId">
        /// <para>Package id.</para>
        /// <para>パッケージのid。</para>
        /// </param>
        /// <param name="version">
        /// <para>The version of the package to install.</para>
        /// <para>インストールするパッケージのバージョン。</para>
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
        /// <para>Operation result.</para>
        /// <para>操作結果。</para>
        /// </returns>
        public static async Task<OperationResult> InstallPackageAsync(
            string packageId,
            string version,
            bool onlyStable = true,
            VersionSelectMethod method = VersionSelectMethod.Suit
        )
        {
            var operation = new InstallPackage(packageId, version, onlyStable, method);
            OperationResult result = await operation.Execute();
            if (result.State != OperationState.Success)
            {
                return result;
            }

            rootPackage.Package.Add(installed.Package.First(pkg => pkg.ID == packageId));
            var rootId = rootPackage.Package.Select(pkg => pkg.ID).ToArray();
            rootPackage.Package.Clear();
            rootPackage.Package.AddRange(installed.Package.Where(pkg => rootId.Contains(pkg.ID)));
            Save();
            return result;
        }

        /// <summary>
        /// <para>Repair the specified package.</para>
        /// <para>指定されたパッケージを修復する。</para>
        /// </summary>
        /// <param name="packageId">
        /// <para>Package id.</para>
        /// <para>パッケージのid。</para>
        /// </param>
        /// <param name="confirm">
        /// <para>Confirm to user.</para>
        /// <para>確認を行うか。</para>
        /// </param>
        /// <returns>
        /// <para>Operation result.</para>
        /// <para>操作結果。</para>
        /// </returns>
        public static async Task<OperationResult> FixPackageAsync(string packageId, bool confirm = true)
        {
            var operation = new FixSpecifiedPackage(packageId, confirm);
            OperationResult result = await operation.Execute();
            if (result.State == OperationState.Success)
            {
                AlignRootPackages();
            }

            return result;
        }

        /// <summary>
        /// <para>Fix as follows in package.config.</para>
        /// <para>package.configの通りに修復する。</para>
        /// </summary>
        /// <param name="confirm">
        /// <para>Confirm to user.</para>
        /// <para>確認を行うか。</para>
        /// </param>
        /// <returns>
        /// <para>Operation result.</para>
        /// <para>操作結果。</para>
        /// </returns>
        public static async Task<OperationResult> FixPackagesAsync(bool confirm = true)
        {
            var operation = new FixPackages(confirm);
            OperationResult result = await operation.Execute();
            if (result.State == OperationState.Success)
            {
                AlignRootPackages();
            }

            return result;
        }

        // A repair removes duplicates from the installed packages, so remove them from the root packages too.
        // A root package that was not installed because it exists out of control is kept.
        private static void AlignRootPackages()
        {
            Package[] rootPackages = rootPackage.Package
                                                .GroupBy(root => root.ID)
                                                .Select(
                                                    group => installed.Package.FirstOrDefault(package => package.ID == group.Key)
                                                             ?? group.First()
                                                )
                                                .ToArray();
            rootPackage.Package.Clear();
            rootPackage.Package.AddRange(rootPackages);
            Save();
        }

        /// <summary>
        /// <para>Uninstall the specified package.</para>
        /// <para>指定したパッケージをアンインストールする。</para>
        /// </summary>
        /// <param name="packageId">
        /// <para>Package id.</para>
        /// <para>パッケージのid。</para>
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
        /// <para>Operation result.</para>
        /// <para>操作結果。</para>
        /// </returns>
        public static async Task<OperationResult> UninstallPackagesAsync(
            string packageId,
            bool onlyStable = true,
            VersionSelectMethod method = VersionSelectMethod.Suit
        )
        {
            var operation = new UninstallPackages(packageId, onlyStable, method);
            OperationResult result = await operation.Execute();
            if (result.State == OperationState.Success)
            {
                rootPackage.Package.RemoveAll(pkg => pkg.ID == packageId);
                Save();
            }

            return result;
        }

        /// <summary>
        /// <para>Change the version of the specified package.</para>
        /// <para>指定したパッケージのバージョンを変更する。</para>
        /// </summary>
        /// <param name="packageId">
        /// <para>Package id.</para>
        /// <para>パッケージのid。</para>
        /// </param>
        /// <param name="newVersion">
        /// <para>Version after change.</para>
        /// <para>変更後のバージョン。</para>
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
        /// <para>Operation result.</para>
        /// <para>操作結果。</para>
        /// </returns>
        public static async Task<OperationResult> ChangePackageVersionAsync(
            string packageId,
            string newVersion,
            bool onlyStable = true,
            VersionSelectMethod method = VersionSelectMethod.Suit
        )
        {
            var operation = new ChangePackageVersion(packageId, newVersion, onlyStable, method);
            OperationResult result = await operation.Execute();
            if (result.State != OperationState.Success)
            {
                return result;
            }

            var rootId = rootPackage.Package.Select(pkg => pkg.ID).ToArray();
            rootPackage.Package.Clear();
            rootPackage.Package.AddRange(installed.Package.Where(pkg => rootId.Contains(pkg.ID)));
            Save();
            return result;
        }

        /// <summary>
        /// <para>Check that the packages listed in packages.config are installed, and have no duplicate entries.</para>
        /// <para>packages.configに記載されているパッケージがインストールされていて、重複した記載が無いか確認する。</para>
        /// </summary>
        /// <param name="onlyStable">
        /// <para>Whether use only stable version.</para>
        /// <para>安定版のみつかうか。</para>
        /// </param>
        /// <param name="method">
        /// <para>Method to select a version.</para>
        /// <para>バージョンを選択する方法。</para>
        /// </param>
        /// <returns>
        /// <para>Is need to fix?</para>
        /// <para>修復の必要があるか。</para>
        /// </returns>
        public static async Task<bool> IsNeedToFix()
        {
            if (working)
            {
                throw new InvalidOperationException("Now other processes are in progress.");
            }

            working = true;

            try
            {
                Load();
                Package[] brokenPackages = await FindBrokenPackages(controlledPackages);
                return brokenPackages.Any();
            }
            finally
            {
                working = false;
            }
        }

        /// <summary>
        /// <para>Find the packages to repair: packages without a directory, and packages with duplicate entries in packages.config.</para>
        /// <para>修復が必要なパッケージを探す。ディレクトリが無いものと、packages.configに重複して記載されているものが該当する。</para>
        /// </summary>
        /// <param name="packages">
        /// <para>List of packages currently under control.</para>
        /// <para>現在制御下にあるパッケージ一覧。</para>
        /// </param>
        /// <returns>
        /// <para>Packages to repair. All of the duplicate entries are included.</para>
        /// <para>修復が必要なパッケージ。重複した記載は、すべて含む。</para>
        /// </returns>
        internal static async Task<Package[]> FindBrokenPackages(ReadOnlyControlledPackages packages)
        {
            var isPlaced = await Task.WhenAll(packages.Installed.Select(IsPackageCorrectlyInstalled));
            IEnumerable<Package> notPlaced = packages.Installed.Where((_, index) => !isPlaced[index]);
            return notPlaced.Union(packages.GetDuplicates()).ToArray();
        }

        /// <summary>
        /// <para>Move the packages from under Asset to under UPM.</para>
        /// <para>パッケージをAsset下からUPM下に移す。</para>
        /// </summary>
        /// <returns>
        /// <para>Operation result.</para>
        /// <para>操作結果。</para>
        /// </returns>
        public static async Task<OperationResult> ConvertToUPM()
        {
            var operation = new ConvertToUPM();
            OperationResult result = await operation.Execute();
            if (result.State != OperationState.Success) return result;
            try
            {
                File.Delete(Path.Combine(DataPath, "Packages", "managedPluginList.json"));
                File.Delete(Path.Combine(DataPath, "Packages", "managedPluginList.json.meta"));
            }
            catch (Exception) { }

            DeleteAsAssetDirectory();
            return result;
        }

        /// <summary>
        /// <para>Move the packages from under UPM to under Asset.</para>
        /// <para>パッケージをUPM下からAsset下に移す。</para>
        /// </summary>
        /// <returns>
        /// <para>Operation result.</para>
        /// <para>操作結果。</para>
        /// </returns>
        public static async Task<OperationResult> ConvertToAssets()
        {
            var operation = new ConvertToAssets();
            OperationResult result = await operation.Execute();
            if (result.State == OperationState.Success)
            {
                if (!Directory.Exists(Path.Combine(DataPath, "Packages")))
                {
                    Directory.CreateDirectory(Path.Combine(DataPath, "Packages"));
                }

                if (!File.Exists(Path.Combine(DataPath, "Packages", "managedPluginList.json")))
                {
                    File.WriteAllText(Path.Combine(DataPath, "Packages", "managedPluginList.json"), "");
                }
            }

            return result;
        }

        /// <summary>
        /// <para>Reinstall based on the current root package.</para>
        /// <para>現在のルートパッケージを元に再インストールする。</para>
        /// </summary>
        /// <param name="onlyStable">
        /// <para>Whether use only stable version.</para>
        /// <para>安定版のみつかうか。</para>
        /// </param>
        /// <param name="method">
        /// <para>Method to select a version.</para>
        /// <para>バージョンを選択する方法。</para>
        /// </param>
        /// <returns>
        /// <para>Operation result.</para>
        /// <para>操作結果。</para>
        /// </returns>
        public static async Task<OperationResult> ReInstallAllPackages(
            bool onlyStable = true,
            VersionSelectMethod method = VersionSelectMethod.Suit
        )
        {
            var operation = new ReInstallAllPackages(onlyStable, method);
            OperationResult result = await operation.Execute();
            if (result.State == OperationState.Success)
            {
                var rootId = rootPackage.Package.Select(pkg => pkg.ID).ToArray();
                rootPackage.Package.Clear();
                rootPackage.Package.AddRange(installed.Package.Where(pkg => rootId.Contains(pkg.ID)));
                Save();
            }

            return result;
        }

        /// <summary>
        /// <para>Uninstall the packages installed with this plugin and initialize the internal data.</para>
        /// <para>このプラグインでインストールしたパッケージを削除し、内部データを初期化する。</para>
        /// </summary>
        public static async Task<OperationResult> CleanUp()
        {
            PackageManagedPluginList[] asmNames = packageAsmNames.managedList.ToArray();
            Package[] existingPackages = existingPackage.Package.ToArray();
            packageAsmNames.managedList.Clear();
            existingPackage.Package.Clear();
            Save();
            var operation = new CleanUp();
            OperationResult result = await operation.Execute();
            if (result.State != OperationState.Success)
            {
                // The packages remain, so they must remain in the lists too. Otherwise, they could not be managed anymore.
                packageAsmNames.managedList.Clear();
                packageAsmNames.managedList.AddRange(asmNames);
                existingPackage.Package.Clear();
                existingPackage.Package.AddRange(existingPackages);
                Save();
                return result;
            }

            installed.Package.Clear();
            rootPackage.Package.Clear();
            Save();
            return result;
        }

        /// <summary>
        /// <para>Does the directory for the specified package exist?</para>
        /// <para>指定したパッケージのディレクトリは存在するか。</para>
        /// </summary>
        public static Task<bool> IsPackageCorrectlyInstalled(Package package)
        {
            return Task.FromResult(GetPackagePathSolver().IsPlaced(package));
        }

        /// <summary>
        /// <para>Installs the specified package. Operation results are not automatically saved. (Low-level API.)</para>
        /// <para>指定したパッケージをインストールする。操作結果は自動的に保存されない。（低レベルAPI。）</para>
        /// </summary>
        /// <param name="packages">
        /// <para>Packages to install.</para>
        /// <para>インストールするパッケージ。</para>
        /// </param>
        /// <param name="loadAssembliesFullName">
        /// <para>List of assembly names loaded into Unity.</para>
        /// <para>Unityに読み込まれているアセンブリ名一覧。</para>
        /// </param>
        /// <param name="operateLock">
        /// <para>Lock for operation.</para>
        /// <para>操作を行うためのロック。</para>
        /// </param>
        /// <param name="controller">
        /// <para>Controller to operate.</para>
        /// <para>操作を行うコントローラー。</para>
        /// </param>
        /// <returns>
        /// <para>Packages that were not installed.</para>
        /// <para>インストールを行わなかったパッケージ。</para>
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// <para>Thrown if an invalid lock is given.</para>
        /// <para>不正なロックが与えられた場合発生する。</para>
        /// </exception>
        internal static async Task<ICollection<Package>> InstallSelectPackages(
            IEnumerable<Package> packages,
            IEnumerable<string> loadAssembliesFullName,
            OperateLock operateLock,
            PackageControllerBase controller = default
        )
        {
            if (operateLock.IsInvalid)
            {
                throw new InvalidOperationException("You operate with invalid operator lock.");
            }

            controller ??= GetPackageController();
            var tasks = packages.Select(package => controller.InstallPackageAsync(package, loadAssembliesFullName))
                                .ToList();
            (bool isSkipped, Package package, PackageManagedPluginList asm)[] result = await Task.WhenAll(tasks);
            var ret = new List<Package>();
            foreach ((var isSkipped, Package package, PackageManagedPluginList asm) in result)
            {
                if (isSkipped)
                {
                    ret.Add(package);
                }
                else
                {
                    Catalog catalog = await NuGet.GetCatalog(package.ID.ToString());
                    installedCatalog[package.ID] = catalog;
                    packageAsmNames.managedList.Add(asm);
                }
            }

            installed.Package.AddRange(result.Where(value => !value.isSkipped).Select(value => value.package));
            existingPackage.Package.AddRange(ret.Select(r => new Package { ID = r.ID, Version = "0.0.0" }));

            return ret;
        }

        /// <summary>
        /// <para>Operate packages containing native plugins.(Low-level API.)</para>
        /// <para>ネイティブプラグインを含むパッケージを操作する。（低レベルAPI。）</para>
        /// </summary>
        /// <param name="installs">
        /// <para>Packages to install.</para>
        /// <para>インストールするパッケージ。</para>
        /// </param>
        /// <param name="manageds">
        /// <para>Packages of only managed plugins to be removed.</para>
        /// <para>削除するマネージドプラグインのみのパッケージ。</para>
        /// </param>
        /// <param name="natives">
        /// <para>Packages that contain native plugins to be removed.</para>
        /// <para>削除するネイティブプラグインを含むパッケージ。</para>
        /// </param>
        /// <param name="root">
        /// <para>Root package.</para>
        /// <para>ルートのパッケージ。</para></param>
        /// <returns>
        /// <param name="operateLock">
        /// <para>Lock for operation.</para>
        /// <para>操作を行うためのロック。</para>
        /// </param>
        /// <param name="controller">
        /// <para>Controller to operate.</para>
        /// <para>操作を行うコントローラー。</para>
        /// </param>
        /// <returns>
        /// <para>The process of deleting native plugins and restarting Unity.</para>
        /// <para>ネイティブプラグインの削除・Unityの再起動を行うプロセス。</para>
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// <para>Thrown if an invalid lock is given.</para>
        /// <para>不正なロックが与えられた場合発生する。</para>
        /// </exception>
        internal static async Task<Process> OperateWithNativeAsync(
            IEnumerable<Package> installs,
            ICollection<Package> manageds,
            ICollection<Package> natives,
            IEnumerable<Package> root,
            OperateLock operateLock,
            PackageControllerBase controller = default
        )
        {
            if (operateLock.IsInvalid)
            {
                throw new InvalidOperationException("You operate with invalid operator lock.");
            }

            controller ??= GetPackageController();

            // The lists of packages are not changed here. If the operation fails after the restart, they are the state to return to.
            new RestartInfo(installs, manageds.Concat(natives), root).Save(RootPath);
            return await controller.UninstallWithRestartAsync(manageds, natives);
        }

        /// <summary>
        /// <para>Uninstalls the specified package. Operation results are not automatically saved. (Low-level API.)</para>
        /// <para>指定したパッケージをアンインストールする。操作結果は自動的に保存されない。（低レベルAPI。）</para>
        /// </summary>
        /// <param name="packages">
        /// <para>Packages to uninstall.</para>
        /// <para>アンインストールするパッケージ。</para>
        /// </param>
        /// <param name="operateLock">
        /// <para>Lock for operation.</para>
        /// <para>操作を行うためのロック。</para>
        /// </param>
        /// <param name="controller">
        /// <para>Controller to operate.</para>
        /// <para>操作を行うコントローラー。</para>
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// <para>Thrown if an invalid lock is given.</para>
        /// <para>不正なロックが与えられた場合発生する。</para>
        /// </exception>
        internal static async Task UninstallSelectedPackages(
            ICollection<Package> packages,
            OperateLock operateLock,
            PackageControllerBase controller = default
        )
        {
            if (operateLock.IsInvalid)
            {
                throw new InvalidOperationException("You operate with invalid operator lock.");
            }

            if (controller == default)
            {
                controller = GetPackageController();
            }

            await controller.UninstallManagedPackagesAsync(packages);
            lock (installed)
            {
                lock (installedCatalog)
                {
                    lock (packageAsmNames)
                    {
                        foreach (Package package in packages)
                        {
                            installed.Package.RemoveAll(pkg => pkg.ID == package.ID);
                            installedCatalog.Remove(package.ID);
                            packageAsmNames.managedList.RemoveAll(names => names.packageName == package.ID);
                        }
                    }
                }
            }
        }

        internal static PackagePathSolverBase GetPackagePathSolver()
        {
            switch (NuGetImporterSettings.Instance.InstallMethod)
            {
                case InstallMethod.AsUPM:
                    return new UPMPathSolver();
                case InstallMethod.AsAssets:
                    return new AssetPathSolver();
                default:
                    throw new InvalidDataException();
            }
        }

        private static PackageControllerBase GetPackageController()
        {
            return NuGetImporterSettings.Instance.InstallMethod switch
            {
                InstallMethod.AsUPM => new PackageControllerAsUPM(),
                InstallMethod.AsAssets => new PackageControllerAsAsset(),
                _ => throw new InvalidDataException()
            };
        }

        internal static async Task<bool> HasNativeAsync(Package package, PackageControllerBase controller = default)
        {
            controller ??= GetPackageController();
            var path = await controller.PathSolver.InstallPath(package);
            var packageId = "";
            if (controller is PackageControllerAsAsset)
            {
                return HasNative(path, packageId);
            }

            var jsonPath = Path.Combine(path, "package.json");
            if (!File.Exists(jsonPath))
            {
                return HasNative(path, packageId);
            }

            var jsonString = File.ReadAllText(jsonPath);
            try
            {
                PackageJson json = JsonUtility.FromJson<PackageJson>(jsonString);
                packageId = json.name;
            }
            catch (Exception)
            {
                // ignore json parse error
            }

            return HasNative(path, packageId);
        }

        private static string RootPath { get => DataPath.Replace("Assets", ""); }

        internal static bool HasNative(string path, string packageId = "")
        {
            if (!Directory.Exists(path))
            {
                return false;
            }

            foreach (var file in Directory.GetFiles(path))
            {
                var filePath = file.Replace(RootPath, "");
                if (packageId != "")
                {
                    var splited = filePath.Split('/', '\\');
                    splited[1] = packageId;
                    filePath = string.Join("/", splited);
                }

                var plugin = AssetImporter.GetAtPath(filePath) as PluginImporter;
                if (plugin != null)
                {
                    if (plugin.isNativePlugin)
                    {
                        return true;
                    }
                }
            }

            return Directory.GetDirectories(path).Any(directory => HasNative(directory, packageId));
        }

        internal static async Task DownloadProgress(float startPos, ICollection<string> packageNames)
        {
            var allPackageSize = new Dictionary<string, long>();
            var downloadedSumSizeLog = new LinkedList<long>();
            while (true)
            {
                var downloadedSumSize = 0L;
                var finishedCount = 0;
                foreach (var packageName in packageNames)
                {
                    if (NuGet.TryGetDownloadingProgress(packageName, out var packageSize, out var downloadedSize))
                    {
                        allPackageSize[packageName] = packageSize;
                        downloadedSumSize += downloadedSize;
                    }
                    else
                    {
                        finishedCount++;
                        if (allPackageSize.TryGetValue(packageName, out var value))
                        {
                            downloadedSumSize += value;
                        }
                    }
                }

                if (finishedCount == packageNames.Count)
                {
                    break;
                }

                var packageSumSize = 0L;
                foreach (KeyValuePair<string, long> packageSize in allPackageSize)
                {
                    packageSumSize += packageSize.Value;
                }

                var downloadSpeed = 0L;
                if (downloadedSumSizeLog.Count == 10)
                {
                    downloadSpeed = downloadedSumSize - downloadedSumSizeLog.First.Value;
                }

                if (working)
                {
                    EditorUtility.DisplayProgressBar(
                        "NuGet importer",
                        "Downloading packages. "
                        + ToReadableSizeString(downloadedSumSize)
                        + " / "
                        + ToReadableSizeString(packageSumSize)
                        + "    "
                        + ToReadableSizeString(downloadSpeed)
                        + "/s",
                        startPos + (1 - startPos) * 5 / 6 * downloadedSumSize / packageSumSize
                    );
                }

                downloadedSumSizeLog.AddLast(downloadedSumSize);
                if (downloadedSumSizeLog.Count > 10)
                {
                    downloadedSumSizeLog.RemoveFirst();
                }

                await Task.Delay(100);
            }

            if (working)
            {
                EditorUtility.DisplayProgressBar("NuGet importer", "Extracting packages.", 1 - startPos / 6);
            }
        }

        private static readonly string[] unit = { "B", "KB", "MB", "GB", "TB" };

        private static string ToReadableSizeString(long size)
        {
            var index = 0;
            while (size > (1 << 10))
            {
                size >>= 10;
                index++;
            }

            return size + unit[index];
        }

        public sealed class OperateLock : IDisposable
        {
            public OperationState result = OperationState.Progress;
            public bool IsInvalid { get; private set; }

            public OperateLock()
            {
                IsInvalid = working;
                if (IsInvalid)
                {
                    return;
                }

                EditorApplication.LockReloadAssemblies();
                AssetDatabase.StartAssetEditing();
                Load();
                working = true;
            }

            public void Dispose()
            {
                if (IsInvalid)
                {
                    return;
                }

                working = false;
                IsInvalid = true;
                EditorUtility.ClearProgressBar();
                if (result != OperationState.Progress)
                {
                    Save();
                }

                AssetDatabase.StopAssetEditing();
                if (result != OperationState.Cancel)
                {
                    AssetDatabase.Refresh();
                    Client.Resolve();
                }

                EditorApplication.RepaintProjectWindow();
                EditorApplication.UnlockReloadAssemblies();
                if (result == OperationState.Progress)
                {
                    throw new InvalidOperationException(
                        "Operation result is not set. However, you are finishing operation."
                    );
                }

                if (result != OperationState.Cancel)
                {
                    CompilationPipeline.RequestScriptCompilation();
                }
            }
        }
    }
}
