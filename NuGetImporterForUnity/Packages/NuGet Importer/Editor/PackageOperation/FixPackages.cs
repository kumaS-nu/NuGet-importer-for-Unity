using System.Linq;
using System.Threading.Tasks;

using kumaS.NuGetImporter.Editor.DataClasses;

namespace kumaS.NuGetImporter.Editor.PackageOperation
{
    /// <summary>
    /// <para>Fix as follows in package.config.</para>
    /// <para>package.configの通りに修復する。</para>
    /// </summary>
    internal sealed class FixPackages : RepairOperation
    {
        public FixPackages(bool confirm = true)
        {
            IsConfirmToUser = confirm;
        }

        /// <inheritdoc/>
        protected override async Task<OperationResult> Operate(
            ReadOnlyControlledPackages controlledPackages,
            PackageManager.OperateLock operateLock
        )
        {
            Package[] brokenPackages = await PackageManager.FindBrokenPackages(controlledPackages);

            return !brokenPackages.Any()
                ? new OperationResult(
                    OperationState.Cancel,
                    "No packages to repair.\n(If you want to repair the contents of a package, please repair the package individually.)"
                )
                : await Repair(brokenPackages, controlledPackages, operateLock);
        }
    }
}
