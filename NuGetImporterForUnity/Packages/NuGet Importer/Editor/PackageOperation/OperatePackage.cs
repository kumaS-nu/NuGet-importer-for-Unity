using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using kumaS.NuGetImporter.Editor.DataClasses;

using UnityEditor;
using UnityEditor.SceneManagement;

namespace kumaS.NuGetImporter.Editor.PackageOperation
{
    /// <summary>
    /// <para>Base class for operating packages. Implement FindOperatePackages when operating on packages. Remember to change onlyStable and method.</para>
    /// <para>パッケージを操作する際の基底クラス。パッケージを操作する際は FindOperatePackages を実装。onlyStable, method の変更を忘れないように。</para>
    /// </summary>
    internal abstract class OperatePackage
    {
        private bool _isOperated;

        // Names of the loaded assemblies that do not come from the packages under control, such as the ones included in Unity.
        private string[] _existingAsmNames;

        protected bool IsConfirmToUser = true;
        protected readonly List<Package> InstallingPackages = new List<Package>();

        protected virtual string FinishMessage { get => "Operateion finished."; }

        /// <summary>
        /// <para>Execute operations to packages.</para>
        /// <para>パッケージの操作を行う。</para>
        /// </summary>
        /// <returns>
        /// <para>Operation result.</para>
        /// <para>操作結果。</para>
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// <para>It is thrown if the operation has already been executed in this instance.</para>
        /// <para>既にこのインスタンスで操作済みの場合スローされる。</para>
        /// </exception>
        public async Task<OperationResult> Execute()
        {
            if (_isOperated)
            {
                throw new InvalidOperationException("It has already been operated in this instance.");
            }

            OperationState ret = OperationState.Progress;

            using var operatorLock = new PackageManager.OperateLock();
            if (operatorLock.IsInvalid)
            {
                ret = OperationState.Cancel;
                return new OperationResult(ret, "Now other processes are in progress.");
            }

            ReadOnlyControlledPackages controlledPackages = PackageManager.ControlledPackages;
            PackageManagedPluginList[] pluginLists = PackageManager.PackageAsmNames.managedList.ToArray();

            // Get them before the operation. Uninstalling a package also removes its names, and then its assemblies could not be distinguished.
            _existingAsmNames = AppDomain.CurrentDomain.GetAssemblies()
                                         .Select(asm => asm.GetName().Name)
                                         .Except(pluginLists.SelectMany(pluginList => pluginList.fileNames))
                                         .ToArray();
            try
            {
                EditorUtility.DisplayProgressBar("NuGet importer", "Solving dependency", 0);
                OperationResult result = await Operate(controlledPackages, operatorLock);
                ret = result.State;
                await AsmdefController.UpdateAsmdef(
                    PackageManager.ControlledPackages.Installed,
                    PackageManager.GetPackagePathSolver()
                );
                return result;
            }
            catch (Exception e)
            {
                ret = OperationState.Failure;
                UnityEngine.Debug.LogException(e);
                EditorUtility.DisplayDialog(
                    "NuGet importer",
                    "Error occured!\nRolls back to before the operation.\nError :\n" + e.Message + "\n" + e.StackTrace,
                    "OK"
                );
                try
                {
                    await Rollback(controlledPackages, operatorLock);
                    return new OperationResult(ret, "Rollback to before operation is complete.");
                }
                catch (Exception rollbackError)
                {
                    // The packages that could not be installed again must remain in the lists. Otherwise, they could not be repaired later.
                    PackageManager.Installed.Package.Clear();
                    PackageManager.Installed.Package.AddRange(controlledPackages.Installed);
                    PackageManager.PackageAsmNames.managedList.Clear();
                    PackageManager.PackageAsmNames.managedList.AddRange(pluginLists);

                    PackagePathSolverBase pathSolver = PackageManager.GetPackagePathSolver();
                    var message = DescribeFailedRollback(
                        controlledPackages.Installed.Where(package => !pathSolver.IsPlaced(package)).ToArray(),
                        rollbackError
                    );
                    UnityEngine.Debug.LogException(rollbackError);
                    UnityEngine.Debug.LogError("NuGet importer: " + message);
                    return new OperationResult(ret, message);
                }
            }
            finally
            {
                operatorLock.result = ret;
                _isOperated = true;
            }
        }

        private static string DescribeFailedRollback(ICollection<Package> notInstalled, Exception error)
        {
            return notInstalled.Any()
                ? "Some packages could not be installed because of the below error.\n"
                  + error.Message
                  + "\n\nPackages not installed :\n"
                  + string.Join("\n", notInstalled.Select(package => $"{package.ID} {package.Version}"))
                  + "\n\nAfter solving the error, select \"NuGet Importer/Repair packages\" from the menu."
                : "The operation failed, and some changes could not be undone because of the below error.\n" + error.Message;
        }

        /// <summary>
        /// <para>Check that the packages to be added have libraries usable in this project. Call this before changing the project.</para>
        /// <para>追加するパッケージに、このプロジェクトで使えるライブラリがあるか確認する。プロジェクトを変更する前に呼び出す。</para>
        /// </summary>
        /// <param name="newPackages">
        /// <para>Packages whose version is not installed yet.</para>
        /// <para>まだインストールされていないバージョンのパッケージ。</para>
        /// </param>
        /// <returns>
        /// <para>Result to cancel the operation with if there is an unusable package. Otherwise null.</para>
        /// <para>使えないパッケージがあるときは、操作を中止するための結果。無いときはnull。</para>
        /// </returns>
        internal static async Task<OperationResult?> CheckCompatibility(IEnumerable<Package> newPackages)
        {
            var descriptions = await Task.WhenAll(newPackages.Select(DescribeIncompatibility));
            var incompatibles = descriptions.Where(description => description != null).ToArray();
            if (!incompatibles.Any())
            {
                return null;
            }

            return new OperationResult(
                OperationState.Cancel,
                "Operation is canceled because the below packages have no libraries usable in this project.\n\n"
                + string.Join("\n", incompatibles)
                + "\n\nPlease select another version of the package."
            );
        }

        private static async Task<string> DescribeIncompatibility(Package package)
        {
            var files = await NuGet.GetPackageFiles(package.ID.ToString(), package.Version);
            if (files == null)
            {
                // It cannot be judged here. If it is incompatible, a warning is logged when extracting the package.
                return null;
            }

            LibrarySelection library = LibrarySelection.Select(files, FrameworkName.TARGET);
            return library.IsCompatible
                ? null
                : $"{package.ID} {package.Version} (only for {string.Join(", ", library.UnusedFolders.Select(Path.GetFileName))})";
        }

        /// <summary>
        /// <para>Find the packages whose licenses the user has to accept before they are installed.</para>
        /// <para>インストールする前に、利用者がライセンスに同意する必要のあるパッケージを探す。</para>
        /// </summary>
        /// <param name="installPackages">
        /// <para>Installing packages.</para>
        /// <para>インストールするパッケージ。</para>
        /// </param>
        /// <returns>
        /// <para>catalogEntries of the packages. Empty if there is no such package.</para>
        /// <para>パッケージのcatalogEntry。該当するパッケージが無いときは空。</para>
        /// </returns>
        /// <exception cref="ArgumentException">
        /// <para>Thrown when a package does not have the given version.</para>
        /// <para>与えられたバージョンがパッケージに無いときthrowされる。</para>
        /// </exception>
        internal static async Task<Catalogentry[]> FindEntriesRequiringLicenseAcceptance(IEnumerable<Package> installPackages)
        {
            Catalogentry[] entries = await Task.WhenAll(
                installPackages.Select(
                    async package => (await NuGet.GetCatalog(package.ID.ToString())).FindEntry(package.Version)
                                     ?? throw new ArgumentException($"{package.ID} does not have version {package.Version}.")
                )
            );
            return entries.Where(entry => entry.requireLicenseAcceptance).ToArray();
        }

        /// <summary>
        /// <para>Notify users and manipulate packages by given arguments.</para>
        /// <para>与えられた引数を元にユーザーへ通知・パッケージを操作を行う。</para>
        /// </summary>
        /// <param name="rootPackages">
        /// <para>Root packages.</para>
        /// <para>ルートとなるパッケージ。</para>
        /// </param>
        /// <param name="installPackages">
        /// <para>Installing packages.</para>
        /// <para>インストールするパッケージ。</para>
        /// </param>
        /// <param name="deletePackages">
        /// <para>deleting packages.</para>
        /// <para>削除するパッケージ。</para>
        /// </param>
        /// <param name="controlledPackages">
        /// <para>List of packages under management.</para>
        /// <para>管理下にあるパッケージ一覧。</para>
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
        /// <para>Manipulate result.</para>
        /// <para>操作結果。</para>
        /// </returns>
        protected async Task<OperationResult> ManipulatePackages(
            ICollection<Package> rootPackages,
            ICollection<Package> installPackages,
            ICollection<Package> deletePackages,
            ReadOnlyControlledPackages controlledPackages,
            PackageManager.OperateLock operateLock,
            PackageControllerBase controller = default
        )
        {
            OperationState ret;

            InstallingPackages.AddRange(installPackages);
            Package[] uninstallPackages = deletePackages
                                          .Where(package => installPackages.All(install => install.ID != package.ID))
                                          .ToArray();
            Package[] changePackages = deletePackages
                                       .Where(package => installPackages.Any(install => install.ID == package.ID))
                                       .ToArray();

            var nativePackages = new List<Package>();
            var managedPackages = new List<Package>();
            foreach (Package package in deletePackages)
            {
                if (await PackageManager.HasNativeAsync(package))
                {
                    nativePackages.Add(package);
                }
                else
                {
                    managedPackages.Add(package);
                }
            }

            // What started Unity in batch mode waits only for this process, so it could not receive the result after a restart.
            if (nativePackages.Any() && UnityEngine.Application.isBatchMode)
            {
                return new OperationResult(
                    OperationState.Cancel,
                    "The editor has to be restarted to change the below packages, because they have native plugins. This is not possible in batch mode. Open the project in the editor, and repair or change them there.\n\n"
                    + string.Join("\n", nativePackages.Select(package => $"{package.ID} {package.Version}"))
                );
            }

            if (IsConfirmToUser)
            {
                Catalogentry[] licensedEntries = await FindEntriesRequiringLicenseAcceptance(installPackages);

                // Only the user can accept a license, so it is not accepted instead of the user.
                if (licensedEntries.Any() && UnityEngine.Application.isBatchMode)
                {
                    return new OperationResult(
                        OperationState.Cancel,
                        "Operation is canceled because the licenses of the below packages have to be accepted, which is not possible in batch mode. Open the project in the editor, and install them there.\n\n"
                        + string.Join("\n", licensedEntries.Select(entry => $"{entry.id} {entry.version} ({entry.licenseUrl})"))
                    );
                }

                if (!ConfirmToUser(installPackages, uninstallPackages, nativePackages, licensedEntries))
                {
                    ret = OperationState.Cancel;
                    return new OperationResult(ret, "Operation is canceled.");
                }
            }

            if (deletePackages.Any())
            {
                EditorUtility.DisplayProgressBar("NuGet importer", "Removing unnecessary packages.", 0.25f);

                if (nativePackages.Any())
                {
                    Process process = await PackageManager.OperateWithNativeAsync(
                        installPackages,
                        managedPackages,
                        nativePackages,
                        rootPackages,
                        operateLock,
                        controller
                    );
                    ret = OperationState.Success;
                    operateLock.result = ret;
                    AssetDatabase.SaveAssets();
                    EditorSceneManager.SaveOpenScenes();
                    process.Start();
                    EditorApplication.Exit(0);
                }

                if (uninstallPackages.Any())
                {
                    await PackageManager.UninstallSelectedPackages(uninstallPackages, operateLock, controller);
                }
            }

            if (changePackages.Any())
            {
                await PackageManager.UninstallSelectedPackages(changePackages, operateLock, controller);
            }

            ICollection<Package> skipped = new List<Package>();
            if (installPackages.Any())
            {
                Task<ICollection<Package>> tasks = PackageManager.InstallSelectPackages(
                    installPackages,
                    _existingAsmNames,
                    operateLock,
                    controller
                );

                _ = PackageManager.DownloadProgress(0.5f, installPackages.Select(package => package.ID.ToString()).ToArray());
                skipped = await tasks;
                if (tasks.IsFaulted)
                {
                    ret = OperationState.Failure;
                    UnityEngine.Debug.LogException(tasks.Exception);
                    EditorUtility.DisplayDialog(
                        "NuGet importer",
                        "Error occured!\nRolls back to before the operation.\nError :\n" + tasks.Exception!.Message,
                        "OK"
                    );
                    await Rollback(controlledPackages, operateLock, controller);
                    return new OperationResult(ret, "Rollback to before operation is complete.");
                }
            }

            if (skipped.Any())
            {
                EditorUtility.DisplayDialog(
                    "NuGet importer",
                    "The below packages are existing in your project so we skipped installing them.\n\n"
                    + skipped.Select(pkg => pkg.ID).Aggregate((now, next) => now + "\n" + next),
                    "OK"
                );
            }

            ret = OperationState.Success;
            return new OperationResult(ret, FinishMessage);
        }

        /// <summary>
        /// <para>Confirm the package change to the user.</para>
        /// <para>ユーザーへパッケージ変更の確認を行う。</para>
        /// </summary>
        /// <param name="installPackages">
        /// <para>New package to be installed.</para>
        /// <para>新たにインストールするパッケージ。</para>
        /// </param>
        /// <param name="uninstallPackages">
        /// <para>Package to uninstall.</para>
        /// <para>アンインストールするパッケージ。</para>
        /// </param>
        /// <param name="nativePackages">
        /// <para>Packages that include native plug-ins in the package to be deleted.</para>
        /// <para>削除するパッケージの中でネイティブプラグインを含むパッケージ。</para>
        /// </param>
        /// <param name="licensedEntries">
        /// <para>catalogEntries of the packages whose licenses the user has to accept.</para>
        /// <para>ユーザーがライセンスに同意する必要のあるパッケージのcatalogEntry。</para>
        /// </param>
        /// <returns>
        /// <para>Return true when the user agrees.</para>
        /// <para>ユーザーが了解したか。</para>
        /// </returns>
        private static bool ConfirmToUser(
            ICollection<Package> installPackages,
            ICollection<Package> uninstallPackages,
            IEnumerable<Package> nativePackages,
            IEnumerable<Catalogentry> licensedEntries
        )
        {
            var builder = new StringBuilder();
            if (uninstallPackages.Any())
            {
                builder.AppendLine("Uninstalling below packages");
                builder.AppendLine();
                builder.AppendLine(
                    string.Join("\n", uninstallPackages.Select(package => $"{package.ID} {package.Version}"))
                );
                builder.AppendLine();
                builder.AppendLine();
            }

            if (installPackages.Any())
            {
                builder.AppendLine("Install or upgrade / downgrade below packages");
                builder.AppendLine();
                builder.AppendLine(
                    string.Join("\n", installPackages.Select(package => $"{package.ID} {package.Version}"))
                );
            }

            // Nobody can answer the dialogs in batch mode, so log them and go on.
            if (UnityEngine.Application.isBatchMode)
            {
                UnityEngine.Debug.Log("NuGet importer: " + builder);
            }
            else if (!EditorUtility.DisplayDialog("NuGet importer", builder.ToString(), "OK", "Cancel"))
            {
                return false;
            }

            ICollection<Package> warningPackages = new List<Package>();

            if (SelectedBuildTarget.ApiCompatibilityLevel == ApiCompatibilityLevel.NET_Standard)
            {
                warningPackages = installPackages
                                  .Where(package => !FrameworkName.STANDARD2_1.Contains(package.TargetFramework))
                                  .ToArray();
            }

            if (warningPackages.Any())
            {
                var warning = "Now the api compatibility level for this project is "
                              + SelectedBuildTarget.ApiCompatibilityLevel.ToString()
                              + ". But below packages are builded for .NETFramework.";
                var packageNames = string.Join("\n", warningPackages.Select(package => package.ID + " " + package.Version));
                if (UnityEngine.Application.isBatchMode)
                {
                    UnityEngine.Debug.LogWarning($"NuGet importer: {warning}\n\n{packageNames}");
                }
                else if (!EditorUtility.DisplayDialog(
                             "Warning from NuGet importer",
                             $"{warning} Do you install them?\n\n{packageNames}",
                             "Install",
                             "Cancel"
                         ))
                {
                    return false;
                }
            }

            if (!installPackages.Any())
            {
                return !nativePackages.Any()
                       || EditorUtility.DisplayDialog(
                           "NuGet importer",
                           "Native plugins were found in the modifying package. You need to restart the editor to modify packages.\n(The current project will be saved and modify packages will be resumed after a restart.)",
                           "Restart",
                           "Cancel"
                       );
            }

            foreach (Catalogentry catalogEntry in licensedEntries)
            {
                var option = EditorUtility.DisplayDialogComplex(
                    "NuGet importer",
                    catalogEntry.id
                    + " "
                    + catalogEntry.version
                    + " need agree license.\nUrl : "
                    + catalogEntry.licenseUrl,
                    "Agree",
                    "Cancel",
                    "Go url"
                );
                switch (option)
                {
                    case 0:
                        break;
                    case 1:
                        return false;
                    case 2:
                        Help.BrowseURL(catalogEntry.licenseUrl);
                        if (!EditorUtility.DisplayDialog(
                                "NuGet importer",
                                catalogEntry.id
                                + " "
                                + catalogEntry.version
                                + " need agree license.\nUrl : "
                                + catalogEntry.licenseUrl,
                                "Agree",
                                "Cancel"
                            ))
                        {
                            return false;
                        }

                        break;
                }
            }

            return !nativePackages.Any()
                   || EditorUtility.DisplayDialog(
                       "NuGet importer",
                       "Native plugins were found in the modifying package. You need to restart the editor to modify packages.\n(The current project will be saved and modify packages will be resumed after a restart.)",
                       "Restart",
                       "Cancel"
                   );
        }

        /// <summary>
        /// <para>Rollback for this operation.</para>
        /// <para>この操作に対するロールバックを行う。</para>
        /// </summary>
        /// <param name="operatorLock">
        /// <para>Lock for this operation.</para>
        /// <para>この操作のために取得したロック。</para>
        /// </param>
        /// <param name="controller">
        /// <para>PackageController used for this operation.</para>
        /// <para>この操作で使用したパッケージコントローラー。</para>
        /// </param>
        protected async Task Rollback(
            ReadOnlyControlledPackages controlledPackages,
            PackageManager.OperateLock operatorLock,
            PackageControllerBase controller = default
        )
        {
            await PackageManager.UninstallSelectedPackages(InstallingPackages, operatorLock, controller);
            IEnumerable<Task<(bool, Package pkg)>> isInstalled = controlledPackages.Installed.Select(
                async pkg => (await PackageManager.IsPackageCorrectlyInstalled(pkg), pkg)
            );
            (bool, Package pkg)[] installedToPackage = await Task.WhenAll(isInstalled);
            IEnumerable<Package> notInstalled = installedToPackage.Where(b => !b.Item1).Select(b => b.pkg);
            await PackageManager.InstallSelectPackages(notInstalled, _existingAsmNames, operatorLock, controller);
        }

        /// <summary>
        /// <para>Operation.</para>
        /// <para>操作内容。</para>
        /// </summary>
        /// <param name="controlledPackages">
        /// <para>List of packages currently under control.</para>
        /// <para>現在制御下にあるパッケージ一覧。</para>
        /// </param>
        /// <returns>
        /// <para>Operation result</para>
        /// <para>操作結果。</para>
        /// </returns>
        protected abstract Task<OperationResult> Operate(
            ReadOnlyControlledPackages controlledPackages,
            PackageManager.OperateLock operateLock
        );
    }
}
