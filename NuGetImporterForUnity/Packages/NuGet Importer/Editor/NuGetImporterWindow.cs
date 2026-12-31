using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

using kumaS.NuGetImporter.Editor.DataClasses;

using UnityEditor;

using UnityEngine;

namespace kumaS.NuGetImporter.Editor
{
    /// <summary>
    /// <para>Main window of NuGet importer.</para>
    /// <para>NuGet importerのメインウィンドウ。</para>
    /// </summary>
    public class NuGetImporterWindow : EditorWindow
    {
        private string _inputText = "";
        private int _selected;
        private int _hitPackages;
        private float _progress;
        private string _progressText = "";

        private Vector2 _packagesScroll = Vector2.zero;
        private Vector2 _detailScroll = Vector2.zero;

        /// <summary>
        /// <para>State of adding the next packages to the end of the search result.</para>
        /// <para>検索結果の末尾に、続きのパッケージを加える処理の状態。</para>
        /// </summary>
        private enum AddingState
        {
            Ready,
            Adding,

            // The last attempt failed. The next attempt waits for the user to scroll or search again,
            // because the end of the list is still displayed and every repaint would repeat the request.
            Failed
        }

        // A script reload stops the adding and discards the list, so the state must not be restored after it.
        [NonSerialized]
        private AddingState _addingState;
        private readonly object _lockAddingPackages = new object();

        private int Selected
        {
            get => _selected;
            set
            {
                if (_selected == value)
                {
                    return;
                }

                _selected = value;
                _ = UpdateData();
            }
        }

        private string InputText
        {
            get => _inputText;
            set
            {
                if (_inputText == value)
                {
                    return;
                }

                _inputText = value;
                _dataUpdateRequest.Push(DateTime.Now);
            }
        }

        private readonly string[] _selectedLabel = { "Search packages", "Installed packages" };

        private readonly List<Datum> _searchPackages = new List<Datum>();
        private PackageSummary _summary;
        private Catalog _detail;
        private bool _isAddedSummary;
        private readonly Stack<DateTime> _dataUpdateRequest = new Stack<DateTime>();
        private readonly TimeSpan _throttleTime = TimeSpan.FromMilliseconds(500);

        private void OnEnable()
        {
            _progress = 0;
            if (_inputText == "" && _selected == 0)
            {
                _ = UpdateData();
            }
        }

        internal static void Initialize()
        {
            NuGetImporterWindow[] instance = Resources.FindObjectsOfTypeAll<NuGetImporterWindow>();
            if (instance.Length > 0)
            {
                _ = instance[0].UpdateData();
            }
        }

        [MenuItem("NuGet Importer/Manage packages", false, 0)]
        private static void ShowWindow()
        {
            var isAssets = NuGetImporterSettings.Instance.InstallMethod == InstallMethod.AsAssets;
            if (isAssets != File.Exists(Path.Combine(Application.dataPath, "Packages", "managedPluginList.json")))
            {
                if (EditorUtility.DisplayDialog(
                        "NuGet importer",
                        "The installation method setting does not match the current installation method: UPM (recommended) or Assets ?",
                        "UPM",
                        "Assets"
                    ))
                {
                    NuGetImporterSettings.Instance.InstallMethod = InstallMethod.AsUPM;
                    _ = Operate(PackageManager.ConvertToUPM());
                }
                else
                {
                    NuGetImporterSettings.Instance.InstallMethod = InstallMethod.AsAssets;
                    _ = Operate(PackageManager.ConvertToAssets());
                }

                return;
            }

            NuGetImporterWindow window = GetWindow<NuGetImporterWindow>("NuGet importer");
            if (window.position.width < 1175 || window.position.height < 450)
            {
                window.position = new Rect(0, 0, 1175, 450);
            }

            window.minSize = new Vector2(1175, 450);
        }

        [MenuItem("NuGet Importer/Repair packages", false, 1)]
        private static async void FixPackages()
        {
            OperationResult result = await PackageManager.FixPackagesAsync(false);
            EditorUtility.DisplayDialog("NuGet importer", result.Message, "OK");
        }

        [MenuItem("NuGet Importer/Delete cache", false, 2)]
        private static void DeleteCache()
        {
            NuGet.DeleteCache();
            PackageDataExtensionToGUI.DeleteCache();
        }

        [MenuItem("NuGet Importer/Clean up this plugin", false, 3)]
        private static async void CleanUp()
        {
            if (!EditorUtility.DisplayDialog(
                    "NuGet importer",
                    "!!!!!!!!!!!!!!!!!!\n! WARNING !\n!!!!!!!!!!!!!!!!!!\nThis operation is for when this extension does not work.\n\nIf you execute this operation, NuGet importer will uninstall packages installed through this.",
                    "Clean up",
                    "Cancel"
                ))
            {
                return;
            }

            NuGet.DeleteCache();
            PackageDataExtensionToGUI.DeleteCache();
            OperationResult result = await PackageManager.CleanUp();
            EditorUtility.DisplayDialog("NuGet importer", result.Message, "OK");
        }

        [MenuItem("NuGet Importer/Check update", false, 5)]
        private static async void CheckUpdate()
        {
            string latestVersion;
            try
            {
                using var client = new HttpClient();
                // The GitHub API rejects requests without a User-Agent.
                client.DefaultRequestHeaders.UserAgent.ParseAdd("NuGetImporterForUnity");
                var responseText =
                    await client.GetStringAsync("https://api.github.com/repos/kumaS-nu/NuGet-importer-for-Unity/releases");
                latestVersion = GitHubReleaseList.GetHighestVersion(responseText);
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog(
                    "NuGet importer",
                    "An error occurred while getting the latest version.\n" + e.Message,
                    "OK"
                );
                return;
            }

            Version thisVersion = typeof(NuGetImporterWindow).Assembly.GetName().Version;
            EditorUtility.DisplayDialog(
                "NuGet importer",
                "Now version is "
                + thisVersion.Major
                + "."
                + thisVersion.Minor
                + "."
                + thisVersion.Revision
                + ".\n Latest version is "
                + latestVersion,
                "OK"
            );
        }

        [MenuItem("NuGet Importer/Go to project page", false, 5)]
        private static void GoProjectPage()
        {
            Help.BrowseURL("https://github.com/kumaS-nu/NuGet-importer-for-Unity");
        }

        [SerializeField] private ApiCompatibilityLevel beforeAPI;

        private async void Update()
        {
            if (beforeAPI == default)
            {
                beforeAPI = SelectedBuildTarget.ApiCompatibilityLevel;
            }

            if (beforeAPI != SelectedBuildTarget.ApiCompatibilityLevel
                && PackageManager.ControlledPackages.Installed.Any())
            {
                EditorUtility.DisplayDialog(
                    "NuGet  importer",
                    "You changed script backend. We change the package to fit the current script backend.",
                    "OK"
                );
                beforeAPI = SelectedBuildTarget.ApiCompatibilityLevel;
                OperationResult result = await PackageManager.ReInstallAllPackages(
                    NuGetImporterSettings.Instance.OnlyStable,
                    NuGetImporterSettings.Instance.Method
                );
                EditorUtility.DisplayDialog("NuGet  importer", result.Message, "OK");
                await UpdateInstalledIcons();
                if (_summary != null && _summary.PackageId != null && _summary.PackageId != "")
                {
                    await UpdateSelected(_summary.PackageId);
                }
            }

            if (NuGetImporterSettings.Instance.IsNetworkSavemode)
            {
                if (!_dataUpdateRequest.Any() || DateTime.Now - _dataUpdateRequest.Peek() <= _throttleTime)
                {
                    return;
                }

                _dataUpdateRequest.Clear();
                _ = UpdateData();

                return;
            }

            if (!_dataUpdateRequest.Any())
            {
                return;
            }

            _dataUpdateRequest.Clear();
            _ = UpdateData();
        }

        /// <summary>
        /// <para>Update selected package infomation.</para>
        /// <para>選択されたパッケージ情報（右側の画面のやつ）を更新する。</para>
        /// </summary>
        /// <param name="packageId">
        /// <para>Selected package id.</para>
        /// <para>選択されたパッケージのid。</para>
        /// </param>
        /// <returns>
        /// <para>Task</para>
        /// </returns>
        internal async Task UpdateSelected(CaseInsensitiveString packageId)
        {
            if (_selected == 0)
            {
                ICollection<Datum> pkg = _searchPackages.Where(package => package.id == packageId).ToList();
                if (pkg.Any())
                {
                    _progress = 0.25f;
                    _progressText = "Getting package deteal";
                    await UpdateSelected(pkg.First());
                }
                else
                {
                    _summary = null;
                    _detail = null;
                }
            }
            else
            {
                Package package = PackageManager.Installed.Package.FirstOrDefault(installed => installed.ID == packageId);
                if (package != null)
                {
                    _progress = 0.25f;
                    _progressText = "Getting package deteal";
                    await UpdateSelected(package);
                }
                else
                {
                    _summary = null;
                    _detail = null;
                }
            }

            _progress = 1;
            _progressText = "Finish";
            Repaint();
        }

        /// <summary>
        /// <para>Update selected package infomation.</para>
        /// <para>選択されたパッケージ情報（右側の画面のやつ）を更新する。</para>
        /// </summary>
        /// <param name="data">
        /// <para>Selected package infomation.</para>
        /// <para>選択されたパッケージの情報。</para>
        /// </param>
        /// <returns>
        /// <para>Task</para>
        /// </returns>
        internal async Task UpdateSelected(Datum data)
        {
            string installedVersion = null;
            if (PackageManager.Installed != null && PackageManager.Installed.Package != null)
            {
                ICollection<Package> installed =
                    PackageManager.Installed.Package.Where(package => package.ID == data.id).ToList();
                if (installed.Any())
                {
                    installedVersion = installed.First().Version;
                }
            }

            if (_summary == null)
            {
                _isAddedSummary = true;
            }

            _summary = new PackageSummary(data, installedVersion);
            _detail = null;
            _detail = await NuGet.GetCatalog(data.id);
            Repaint();
        }

        /// <summary>
        /// <para>Update selected package infomation.</para>
        /// <para>選択されたパッケージ情報（右側の画面のやつ）を更新する。</para>
        /// </summary>
        /// <param name="package">
        /// <para>Selected installed package. If its catalog was not obtained at startup, it is obtained here.</para>
        /// <para>選択されたインストール済みのパッケージ。起動時にカタログを取得できていなければ、ここで取得する。</para>
        /// </param>
        /// <returns>
        /// <para>Task</para>
        /// </returns>
        internal async Task UpdateSelected(Package package)
        {
            try
            {
                if (!PackageManager.InstalledCatalog.TryGetValue(package.ID, out Catalog catalog))
                {
                    catalog = await NuGet.GetCatalog(package.ID.ToString());
                }

                if (_summary == null)
                {
                    _isAddedSummary = true;
                }

                _summary = new PackageSummary(catalog, package.Version);
                _detail = catalog;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            Repaint();
        }

        /// <summary>
        /// <para>Update window infomation.</para>
        /// <para>画面の情報を更新する。</para>
        /// </summary>
        /// <returns>
        /// <para>Task</para>
        /// </returns>
        internal async Task UpdateData()
        {
            try
            {
                _progress = 0.25f;
                _progressText = "Getting package list";
                if (_selected == 1)
                {
                    _searchPackages.Clear();
                    _progress = 0.5f;
                    _progressText = "Getting icons";
                    Repaint();
                    await UpdateInstalledIcons();
                    _progress = 1;
                    _progressText = "Finish";
                    Repaint();
                }
                else
                {
                    var searchQuery = _inputText;
                    SearchResult searchResult = await NuGet.SearchPackage(_inputText, prerelease: true);
                    _progress = 0.5f;
                    _progressText = "Getting icons";

                    var tasks = new List<Task>();
                    foreach (Datum search in searchResult.data)
                    {
                        tasks.Add(search.GetIcon());
                    }

                    lock (_searchPackages)
                    {
                        _hitPackages = searchResult.totalHits;
                        _searchPackages.Clear();
                    }

                    AllowAddingAfterFailure();

                    if (_selected == 0)
                    {
                        if (searchQuery == _inputText)
                        {
                            _progress = 0.75f;
                            _progressText = "Organizing datas";
                            lock (_searchPackages)
                            {
                                _searchPackages.AddRange(searchResult.data);
                            }
                        }
                        else
                        {
                            return;
                        }
                    }

                    Repaint();
                    if (_selected == 0 && searchQuery == _inputText)
                    {
                        await Task.WhenAll(tasks);
                        _progress = 1;
                        _progressText = "Finish";
                    }

                    Repaint();
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>
        /// <para>Update the icons of installed packages in the Window.</para>
        /// <para>ウィンドウのインストールされたパッケージのアイコンを更新する。</para>
        /// </summary>
        /// <returns>
        /// <para>Task</para>
        /// </returns>
        internal async Task UpdateInstalledIcons()
        {
            await Task.WhenAll(
                PackageManager.Installed.Package.Select(
                    package => PackageManager.InstalledCatalog.TryGetValue(package.ID, out Catalog catalog)
                               && catalog.FindEntry(package.Version) != null
                        ? catalog.GetIcon(package.Version)
                        : Task.CompletedTask
                )
            );
            Repaint();
        }

        /// <summary>
        /// <para>Get the packages whose ID contains the given text. Uppercase and lowercase letters are not distinguished.</para>
        /// <para>IDに与えられた文字列を含むパッケージを取得する。大文字と小文字は区別しない。</para>
        /// </summary>
        /// <param name="packages">
        /// <para>Packages to be filtered.</para>
        /// <para>絞り込むパッケージ。</para>
        /// </param>
        /// <param name="text">
        /// <para>Text to search for. All packages match an empty text.</para>
        /// <para>探す文字列。空文字のときは、すべてのパッケージが該当する。</para>
        /// </param>
        /// <returns>
        /// <para>Packages whose ID contains the text.</para>
        /// <para>IDに文字列を含むパッケージ。</para>
        /// </returns>
        internal static IEnumerable<Package> FilterPackages(IEnumerable<Package> packages, string text)
        {
            return packages.Where(
                package => package.ID.ToString().IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0
            );
        }

        /// <summary>
        /// <para>Draw the contents of the Window.</para>
        /// <para>ウィンドウの中身を描写。</para>
        /// </summary>
        public void OnGUI()
        {
            var bold = new GUIStyle(EditorStyles.label) { fontStyle = FontStyle.Bold };
            var tasks = new List<Task>();
            Selected = GUILayout.Toolbar(Selected, _selectedLabel);
            using (new EditorGUILayout.VerticalScope("Box"))
            {
                var beforeState = NuGetImporterSettings.Instance.OnlyStable;
                NuGetImporterSettings.Instance.OnlyStable = !GUILayout.Toggle(
                    !NuGetImporterSettings.Instance.OnlyStable,
                    "Include development versions"
                );
                if (beforeState != NuGetImporterSettings.Instance.OnlyStable)
                {
                    _ = UpdateData();
                    GUIUtility.ExitGUI();
                }
            }

            GUILayoutExtention.WrapedLabel("Search", 18);
            Rect progressRect = GUILayoutUtility.GetLastRect();
            if (_progress < 1 && _progress > 0)
            {
                progressRect.x = 100;
                progressRect.width = position.width - progressRect.x - 20;
                progressRect.height = 21;
                EditorGUI.ProgressBar(progressRect, _progress, _progressText);
            }

            var searchStyle = new GUIStyle(EditorStyles.textField) { fontSize = 20, alignment = TextAnchor.MiddleLeft };
            using (new EditorGUILayout.HorizontalScope())
            {
                GUIContent icon = EditorGUIUtility.IconContent("Search Icon");
                GUILayout.Box(icon, GUILayout.Width(30), GUILayout.Height(30));
                InputText = EditorGUILayout.TextField(
                    InputText,
                    searchStyle,
                    GUILayout.Height(30),
                    GUILayout.ExpandWidth(true)
                );
            }

            var sumHeight = float.MaxValue;
            using (new GUILayout.HorizontalScope(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true)))
            {
                using (var packagesScrollView = new GUILayout.ScrollViewScope(
                           _packagesScroll,
                           false,
                           true,
                           GUILayout.ExpandHeight(true),
                           GUILayout.ExpandWidth(true),
                           GUILayout.Width(position.width / 2),
                           GUILayout.MinWidth(position.width / 2)
                       ))
                {
                    // Scrolling down at the bottom does not change the position, so the event is checked too.
                    if (Event.current.type == EventType.ScrollWheel || packagesScrollView.scrollPosition != _packagesScroll)
                    {
                        AllowAddingAfterFailure();
                    }

                    _packagesScroll = packagesScrollView.scrollPosition;
                    if (_selected == 0)
                    {
                        tasks.AddRange(
                            _searchPackages.Select(
                                search => search.ToGUI(
                                    bold,
                                    this,
                                    _summary != null && _summary.PackageId == search.id,
                                    NuGetImporterSettings.Instance.OnlyStable
                                )
                            )
                        );

                        IEnumerable<Datum> isShown = _searchPackages.Where(
                            search => !NuGetImporterSettings.Instance.OnlyStable
                                      || search.versions.Any(
                                          version => !version.version.Contains('-') && version.version[0] != '0'
                                      )
                        );
                        if (isShown.Any())
                        {
                            sumHeight = GUILayoutUtility.GetLastRect().yMax;
                        }
                    }
                    else
                    {
                        if (PackageManager.Installed?.Package != null)
                        {
                            foreach (Package package in FilterPackages(PackageManager.Installed.Package, _inputText))
                            {
                                PackageManager.InstalledCatalog.TryGetValue(package.ID, out Catalog catalog);
                                package.ToGUI(
                                    catalog,
                                    bold,
                                    this,
                                    _summary != null && _summary.PackageId == package.ID
                                );
                            }
                        }
                    }
                }

                var scrollHeight = GUILayoutUtility.GetLastRect().height;
                if (sumHeight - scrollHeight <= _packagesScroll.y && sumHeight != 1 && scrollHeight != 1)
                {
                    _ = SearchAditionalPackage();
                }

                using (var detailScrollView = new GUILayout.ScrollViewScope(
                           _detailScroll,
                           false,
                           true,
                           GUILayout.ExpandHeight(true),
                           GUILayout.ExpandWidth(true),
                           GUILayout.Width(position.width / 2),
                           GUILayout.MaxWidth(position.width / 2)
                       ))
                {
                    _detailScroll = detailScrollView.scrollPosition;
                    if (_isAddedSummary)
                    {
                        _isAddedSummary = false;
                        GUIUtility.ExitGUI();
                    }

                    if (_summary != null)
                    {
                        tasks.Add(
                            _summary.ToGUI(
                                bold,
                                this,
                                _detail != null,
                                NuGetImporterSettings.Instance.OnlyStable,
                                NuGetImporterSettings.Instance.Method
                            )
                        );

                        _detail?.ToDetailGUI(bold, _summary.SelectedVersion);
                    }
                }
            }
        }

        private void AllowAddingAfterFailure()
        {
            lock (_lockAddingPackages)
            {
                if (_addingState == AddingState.Failed)
                {
                    _addingState = AddingState.Ready;
                }
            }
        }

        private async Task SearchAditionalPackage()
        {
            lock (_lockAddingPackages)
            {
                if (_addingState != AddingState.Ready)
                {
                    return;
                }

                _addingState = AddingState.Adding;
            }

            int nowPackages;
            lock (_searchPackages)
            {
                nowPackages = _searchPackages.Count;
            }

            if (nowPackages >= _hitPackages)
            {
                lock (_lockAddingPackages)
                {
                    _addingState = AddingState.Ready;
                }

                return;
            }

            _progress = 0.25f;
            _progressText = "Getting package list";
            var searchQuery = _inputText;
            var isFailed = false;
            try
            {
                SearchResult searchResult = await NuGet.SearchPackage(_inputText, nowPackages, prerelease: true);
                _progress = 0.5f;
                _progressText = "Getting icons";

                var tasks = new List<Task>();
                foreach (Datum search in searchResult.data)
                {
                    tasks.Add(search.GetIcon());
                }

                lock (_searchPackages)
                {
                    _hitPackages = searchResult.totalHits;
                }

                try
                {
                    await Task.WhenAll(tasks);
                }
                catch (Exception e)
                {
                    // The packages are added without the icons that could not be obtained.
                    Debug.LogException(e);
                }

                if (searchQuery == _inputText && _selected == 0 && nowPackages == _searchPackages.Count)
                {
                    _progress = 0.75f;
                    _progressText = "Organizing datas";
                    lock (_searchPackages)
                    {
                        _searchPackages.AddRange(searchResult.data);
                    }
                }
            }
            catch (Exception e)
            {
                // If the search word has changed, the failure has nothing to do with the new list.
                isFailed = searchQuery == _inputText;
                Debug.LogException(e);
            }

            lock (_lockAddingPackages)
            {
                _addingState = isFailed ? AddingState.Failed : AddingState.Ready;
            }

            Repaint();
            if (_selected == 0 && searchQuery == _inputText)
            {
                _progress = 1;
                _progressText = "Finish";
            }
        }

        private static async Task Operate(Task<OperationResult> operation)
        {
            OperationResult result = await operation;
            EditorUtility.DisplayDialog("NuGet importer", result.Message, "OK");
        }
    }
}
