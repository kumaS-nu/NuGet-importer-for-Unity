using System.Threading.Tasks;

using kumaS.NuGetImporter.Editor.DataClasses;

namespace kumaS.NuGetImporter.Editor.PackageOperation
{
    /// <summary>
    /// <para>Processes the startup process after a reboot.</para>
    /// <para>再起動を行った後の起動時の処理を行う。</para>
    /// </summary>
    internal sealed class RebootProcess : OperatePackage
    {
        protected override string FinishMessage { get => "The package operation finished."; }
        private readonly RestartInfo _restartInfo;

        public RebootProcess(RestartInfo restartInfo)
        {
            IsConfirmToUser = false;
            _restartInfo = restartInfo;
        }

        /// <inheritdoc/>
        protected override Task<OperationResult> Operate(
            ReadOnlyControlledPackages controlledPackages,
            PackageManager.OperateLock operateLock
        )
        {
            return ManipulatePackages(
                _restartInfo.Root,
                _restartInfo.Install,
                _restartInfo.Uninstall,
                controlledPackages,
                operateLock
            );
        }
    }
}
