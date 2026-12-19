using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.IO.Path;
using WpfPath = System.Windows.Shapes.Path;

namespace CDriveCleaner
{
    internal sealed class ProcResult
    {
        public int ExitCode;
        public string Output = "";
        public string Error = "";
    }

    internal sealed class DialogSpec
    {
        public string Eyebrow = "";
        public string Title = "";
        public string Subtitle = "";
        public string Hero = "";
        public string HeroLabel = "";
        public string Body = "";
        public string Note = "";
        public string PrimaryText = Localization.T("确定");
        public string SecondaryText = "";
        public bool PrimaryEnabled = true;
        public bool UseDanger;
    }

    internal sealed class MainWindowController
    {
        private readonly Window _window;
        private readonly string _engineDir;
        private readonly string _dataRoot;
        private readonly string _scanScript;
        private readonly string _newPlanScript;
        private readonly string _invokeScript;
        private readonly ObservableCollection<CandidateVm> _safeVms = new ObservableCollection<CandidateVm>();
        private readonly ObservableCollection<CandidateVm> _cautionVms = new ObservableCollection<CandidateVm>();
        private readonly ObservableCollection<CandidateVm> _aiVms = new ObservableCollection<CandidateVm>();
        private ListCollectionView _safeView, _cautionView, _aiView;

        private ScanInfo _lastScan;
        private string _lastScanDir;
        private bool _busy;
        private bool _closing;
        private bool _hasLoaded;
        private bool _suspendSelectionUpdate;
        private string _currentPage = "clean";
        private string _operationKind = "";
        private bool _retryInventory;
        private bool _cancelRequested;
        private string _candidateFilter = "all";
        private string _searchText = "";
        private string _candidateSummaryBase = "";
        private int _minimumAgeDays = 7;
        private double _lastScanSeconds = -1;
        private Process _activeProcess;
        private DispatcherTimer _busyTimer;
        private DateTime _busyStartedUtc;
        private TaskCompletionSource<bool> _dialogTcs;
        private readonly bool _debug = !String.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CDRIVE_CLEANER_DEBUG"));

        // Window chrome and navigation
        private Grid _dragBar;
        private Button _btnClose, _btnMinimize;
        private RadioButton _navClean, _navInventory, _navSettings;
        private TextBlock _brandTitle;
        private Grid _pageClean, _pageInventory, _pageSettings, _statePanel, _dialogOverlay;

        // Overview page
        private Button _btnRescan, _btnOpenReport, _btnSelectSafe, _btnClearSelection, _btnPreview;
        private TextBlock _txtAdmin, _txtUsagePct, _txtFree, _txtVolumeLine, _txtHealth, _txtScanMeta;
        private Border _healthChip, _manualStatCard;
        private Ellipse _healthDot;
        private WpfPath _usageArc;
        private TextBlock _txtSafeStat, _txtSafeCount, _txtCautionStat, _txtCautionCount, _txtManualStat, _txtManualCount;
        private TextBlock _txtCandidateSummary, _txtSafeCountBadge, _txtCautionCountBadge, _txtAiCountBadge;
        private ItemsControl _listSafe, _listCaution, _listAi;
        private Border _noCandidatesPanel;
        private TextBlock _txtSelectionCount, _txtSelectionBytes;
        private Border _filterEmptyPanel;
        private TextBox _txtSearch;
        private TextBlock _txtSearchHint;
        private RadioButton _filterAll, _filterSafe, _filterAi, _filterOther, _age7, _age14, _age30;
        private TextBlock _txtRailSelectionCount, _txtRailSelectionBytes, _txtRailSelectedNames;
        private TextBlock _txtRailFilterCount, _txtAgeInfo;
        private Button _btnFilterClear, _btnRailInventory, _btnRailOpenFolder, _btnRailCopySummary;
        private RadioButton _langZh, _langEn;
        private TextBlock _txtDataFolder;
        private Button _btnSettingsOpenData;

        // Inventory page
        private Button _btnInventoryScan, _btnStartInventory;
        private Border _inventorySummaryBar, _inventoryEmpty;
        private ScrollViewer _inventoryScroll;
        private TextBlock _txtInvTitle, _txtInvSub, _txtInvElapsed, _txtInvErrors, _txtInvLinks, _txtInvFileSub;
        private ItemsControl _invDirList, _invFileList;

        // Busy state
        private TextBlock _txtStateTitle, _txtStateSub;
        private TextBlock _txtStateElapsed;
        private Grid _stateProgress;
        private Border _stateProgressSweep;
        private Button _btnStateRetry, _btnStateCancel;

        // Dialog
        private TextBlock _dlgEyebrow, _dlgTitle, _dlgSubtitle, _dlgHero, _dlgHeroLabel, _dlgBody, _dlgNote;
        private StackPanel _dlgHeroPanel;
        private ScrollViewer _dlgBodyScroll;
        private Button _btnDlgPrimary, _btnDlgSecondary;

        public MainWindowController(Window window)
        {
            _window = window;
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _engineDir = Path.Combine(baseDir, "engine");
            _scanScript = Path.Combine(_engineDir, "scan-c-drive.ps1");
            _newPlanScript = Path.Combine(_engineDir, "new-cleanup-plan.ps1");
            _invokeScript = Path.Combine(_engineDir, "invoke-cleanup.ps1");
            string overrideRoot = Environment.GetEnvironmentVariable("CDRIVE_CLEANER_DATA");
            if (!String.IsNullOrWhiteSpace(overrideRoot))
            {
                _dataRoot = overrideRoot;
            }
            else
            {
                _dataRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CDriveCleaner");
            }

            _minimumAgeDays = LoadMinimumAgeDays();
            Localization.Current = LoadLanguagePreference();
            BindControls();
            Localization.ApplyStatic(_window);
            ApplyBrandTypography();
            ApplyLanguageControls();
            ApplyAgeThresholdToControls();
            WireEvents();
        }

        private T Find<T>(string name) where T : class
        {
            object o = _window.FindName(name);
            T t = o as T;
            if (t == null) { throw new InvalidOperationException("Missing UI element: " + name); }
            return t;
        }

        private void BindControls()
        {
            _dragBar = Find<Grid>("DragBar");
            _btnClose = Find<Button>("BtnClose");
            _btnMinimize = Find<Button>("BtnMinimize");
            _navClean = Find<RadioButton>("NavClean");
            _navInventory = Find<RadioButton>("NavInventory");
            _navSettings = Find<RadioButton>("NavSettings");
            _brandTitle = Find<TextBlock>("BrandTitle");
            _pageClean = Find<Grid>("PageClean");
            _pageInventory = Find<Grid>("PageInventory");
            _pageSettings = Find<Grid>("PageSettings");
            _statePanel = Find<Grid>("StatePanel");
            _dialogOverlay = Find<Grid>("DialogOverlay");

            _btnRescan = Find<Button>("BtnRescan");
            _btnOpenReport = Find<Button>("BtnOpenReport");
            _btnSelectSafe = Find<Button>("BtnSelectSafe");
            _btnClearSelection = Find<Button>("BtnClearSelection");
            _btnPreview = Find<Button>("BtnPreview");
            _txtAdmin = Find<TextBlock>("TxtAdmin");
            _txtUsagePct = Find<TextBlock>("TxtUsagePct");
            _txtFree = Find<TextBlock>("TxtFree");
            _txtVolumeLine = Find<TextBlock>("TxtVolumeLine");
            _txtHealth = Find<TextBlock>("TxtHealth");
            _txtScanMeta = Find<TextBlock>("TxtScanMeta");
            _healthChip = Find<Border>("HealthChip");
            _healthDot = Find<Ellipse>("HealthDot");
            _usageArc = Find<WpfPath>("UsageArc");
            _manualStatCard = Find<Border>("ManualStatCard");
            _txtSafeStat = Find<TextBlock>("TxtSafeStat");
            _txtSafeCount = Find<TextBlock>("TxtSafeCount");
            _txtCautionStat = Find<TextBlock>("TxtCautionStat");
            _txtCautionCount = Find<TextBlock>("TxtCautionCount");
            _txtManualStat = Find<TextBlock>("TxtManualStat");
            _txtManualCount = Find<TextBlock>("TxtManualCount");
            _txtCandidateSummary = Find<TextBlock>("TxtCandidateSummary");
            _txtSafeCountBadge = Find<TextBlock>("TxtSafeCountBadge");
            _txtCautionCountBadge = Find<TextBlock>("TxtCautionCountBadge");
            _txtAiCountBadge = Find<TextBlock>("TxtAiCountBadge");
            _listSafe = Find<ItemsControl>("ListSafe");
            _listCaution = Find<ItemsControl>("ListCaution");
            _listAi = Find<ItemsControl>("ListAi");
            _noCandidatesPanel = Find<Border>("NoCandidatesPanel");
            _filterEmptyPanel = Find<Border>("FilterEmptyPanel");
            _txtSelectionCount = Find<TextBlock>("TxtSelectionCount");
            _txtSelectionBytes = Find<TextBlock>("TxtSelectionBytes");
            _txtSearch = Find<TextBox>("TxtSearch");
            _txtSearchHint = Find<TextBlock>("TxtSearchHint");
            _filterAll = Find<RadioButton>("FilterAll");
            _filterSafe = Find<RadioButton>("FilterSafe");
            _filterAi = Find<RadioButton>("FilterAi");
            _filterOther = Find<RadioButton>("FilterOther");
            _age7 = Find<RadioButton>("Age7");
            _age14 = Find<RadioButton>("Age14");
            _age30 = Find<RadioButton>("Age30");
            _txtRailSelectionCount = Find<TextBlock>("TxtRailSelectionCount");
            _txtRailSelectionBytes = Find<TextBlock>("TxtRailSelectionBytes");
            _txtRailSelectedNames = Find<TextBlock>("TxtRailSelectedNames");
            _txtRailFilterCount = Find<TextBlock>("TxtRailFilterCount");
            _txtAgeInfo = Find<TextBlock>("TxtAgeInfo");
            _btnFilterClear = Find<Button>("BtnClearFilter");
            _btnRailInventory = Find<Button>("BtnRailInventory");
            _btnRailOpenFolder = Find<Button>("BtnRailOpenFolder");
            _btnRailCopySummary = Find<Button>("BtnRailCopySummary");
            _langZh = Find<RadioButton>("LangZh");
            _langEn = Find<RadioButton>("LangEn");
            _txtDataFolder = Find<TextBlock>("TxtDataFolder");
            _btnSettingsOpenData = Find<Button>("BtnSettingsOpenData");
            _txtDataFolder.Text = _dataRoot;

            _btnInventoryScan = Find<Button>("BtnInventoryScan");
            _btnStartInventory = Find<Button>("BtnStartInventory");
            _inventorySummaryBar = Find<Border>("InventorySummaryBar");
            _inventoryEmpty = Find<Border>("InventoryEmpty");
            _inventoryScroll = Find<ScrollViewer>("InventoryScroll");
            _txtInvTitle = Find<TextBlock>("TxtInvTitle");
            _txtInvSub = Find<TextBlock>("TxtInvSub");
            _txtInvElapsed = Find<TextBlock>("TxtInvElapsed");
            _txtInvErrors = Find<TextBlock>("TxtInvErrors");
            _txtInvLinks = Find<TextBlock>("TxtInvLinks");
            _txtInvFileSub = Find<TextBlock>("TxtInvFileSub");
            _invDirList = Find<ItemsControl>("InvDirList");
            _invFileList = Find<ItemsControl>("InvFileList");

            _txtStateTitle = Find<TextBlock>("TxtStateTitle");
            _txtStateSub = Find<TextBlock>("TxtStateSub");
            _txtStateElapsed = Find<TextBlock>("TxtStateElapsed");
            _stateProgress = Find<Grid>("StateProgress");
            _stateProgressSweep = Find<Border>("StateProgressSweep");
            _btnStateRetry = Find<Button>("BtnStateRetry");
            _btnStateCancel = Find<Button>("BtnStateCancel");

            _dlgEyebrow = Find<TextBlock>("DlgEyebrow");
            _dlgTitle = Find<TextBlock>("DlgTitle");
            _dlgSubtitle = Find<TextBlock>("DlgSubtitle");
            _dlgHero = Find<TextBlock>("DlgHero");
            _dlgHeroLabel = Find<TextBlock>("DlgHeroLabel");
            _dlgHeroPanel = Find<StackPanel>("DlgHeroPanel");
            _dlgBody = Find<TextBlock>("DlgBody");
            _dlgBodyScroll = Find<ScrollViewer>("DlgBodyScroll");
            _dlgNote = Find<TextBlock>("DlgNote");
            _btnDlgPrimary = Find<Button>("BtnDlgPrimary");
            _btnDlgSecondary = Find<Button>("BtnDlgSecondary");

            _safeView = new ListCollectionView(_safeVms);
            _cautionView = new ListCollectionView(_cautionVms);
            _aiView = new ListCollectionView(_aiVms);
            _safeView.Filter = CandidatePassesViewFilter;
            _cautionView.Filter = CandidatePassesViewFilter;
            _aiView.Filter = CandidatePassesViewFilter;
            _listSafe.ItemsSource = _safeView;
            _listCaution.ItemsSource = _cautionView;
            _listAi.ItemsSource = _aiView;
            _btnOpenReport.IsEnabled = false;
            _btnRailOpenFolder.IsEnabled = false;
            _btnRailCopySummary.IsEnabled = false;
            _btnRailInventory.IsEnabled = true;
        }

        private void WireEvents()
        {
            _window.Loaded += OnLoaded;
            _window.Closing += OnClosing;
            _btnClose.Click += delegate { _window.Close(); };
            _btnMinimize.Click += delegate { _window.WindowState = WindowState.Minimized; };
            _dragBar.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { _window.DragMove(); } catch (InvalidOperationException) { }
                }
            };
            // Checked (not Click) also responds to UI Automation SelectionItem.Select()
            // and keyboard arrow navigation on the radio group.
            _navClean.Checked += async delegate { await SwitchPageAsync("clean"); };
            _navInventory.Checked += async delegate { await SwitchPageAsync("inventory"); };
            _navSettings.Checked += async delegate { await SwitchPageAsync("settings"); };
            _btnRescan.Click += async delegate { if (_busy) { return; } await StartScanAsync(false); };
            _btnOpenReport.Click += delegate { OpenReport(); };
            _btnSelectSafe.Click += delegate { SelectSafeCandidates(); };
            _btnClearSelection.Click += delegate { ClearSelection(); };
            _btnPreview.Click += delegate(object sender, RoutedEventArgs e)
            {
                DebugLog("BtnPreview.Click; enabled=" + _btnPreview.IsEnabled);
                OnPreviewClick(sender, e);
            };
            _btnInventoryScan.Click += async delegate { if (_busy) { return; } await StartScanAsync(true); };
            _btnStartInventory.Click += async delegate { if (_busy) { return; } await StartScanAsync(true); };
            _btnStateRetry.Click += async delegate { await StartScanAsync(_retryInventory); };
            _btnStateCancel.Click += OnCancelScanClick;
            _txtSearch.TextChanged += delegate
            {
                _searchText = _txtSearch.Text ?? "";
                _txtSearchHint.Visibility = _searchText.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                RefreshCandidateViews();
            };
            _filterAll.Checked += delegate { SetCandidateFilter("all"); };
            _filterSafe.Checked += delegate { SetCandidateFilter("safe"); };
            _filterAi.Checked += delegate { SetCandidateFilter("ai"); };
            _filterOther.Checked += delegate { SetCandidateFilter("other"); };
            _age7.Checked += async delegate { await ChangeAgeThresholdAsync(7); };
            _age14.Checked += async delegate { await ChangeAgeThresholdAsync(14); };
            _age30.Checked += async delegate { await ChangeAgeThresholdAsync(30); };
            _btnFilterClear.Click += delegate { ResetCandidateFilters(); };
            _btnRailInventory.Click += async delegate { if (_busy) { return; } await StartScanAsync(true); };
            _btnRailOpenFolder.Click += delegate { OpenLastScanFolder(); };
            _btnRailCopySummary.Click += delegate { CopyScanSummary(); };
            _langZh.Checked += delegate { ChangeLanguage("zh-CN"); };
            _langEn.Checked += delegate { ChangeLanguage("en"); };
            _btnSettingsOpenData.Click += delegate { OpenFolder(_dataRoot); };
            _btnDlgPrimary.PreviewMouseLeftButtonDown += delegate { DebugLog("BtnDlgPrimary.PreviewMouseLeftButtonDown"); };
            _btnDlgPrimary.PreviewKeyDown += delegate { DebugLog("BtnDlgPrimary.PreviewKeyDown"); };
            _btnDlgPrimary.Click += delegate
            {
                DebugLog("BtnDlgPrimary.Click; dialog='" + _dlgTitle.Text + "' mouse=" + Mouse.LeftButton);
                CloseDialog(true);
            };
            _btnDlgSecondary.Click += delegate
            {
                DebugLog("BtnDlgSecondary.Click; dialog='" + _dlgTitle.Text + "'");
                CloseDialog(false);
            };
        }

        private void DebugLog(string message)
        {
            if (!_debug) { return; }
            try
            {
                File.AppendAllText(Path.Combine(_dataRoot, "ui-debug.log"),
                    DateTime.Now.ToString("HH:mm:ss.fff") + " " + message + "\r\n");
            }
            catch { }
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_hasLoaded) { return; }
            _hasLoaded = true;
            await StartScanAsync(false);
        }

        private void OnClosing(object sender, CancelEventArgs e)
        {
            if (_busy && _operationKind == "clean")
            {
                e.Cancel = true;
                _txtStateSub.Text = T("正在清理已确认的项目，请稍候。完成前请不要关闭窗口。");
                return;
            }
            _closing = true;
            try
            {
                if (_activeProcess != null && !_activeProcess.HasExited) { _activeProcess.Kill(); }
            }
            catch { }
            if (_dialogTcs != null) { _dialogTcs.TrySetResult(false); _dialogTcs = null; }
        }

        private async Task SwitchPageAsync(string page)
        {
            if (_busy) { return; }
            _currentPage = page;
            if (page == "inventory" && _lastScan == null)
            {
                // Still let the static inventory page show its empty state.
            }
            ApplyPageVisibility();
            await Task.FromResult(0);
        }

        private void ApplyPageVisibility()
        {
            if (_busy) { return; }
            _statePanel.Visibility = Visibility.Collapsed;
            _pageClean.Visibility = _currentPage == "clean" ? Visibility.Visible : Visibility.Collapsed;
            _pageInventory.Visibility = _currentPage == "inventory" ? Visibility.Visible : Visibility.Collapsed;
            _pageSettings.Visibility = _currentPage == "settings" ? Visibility.Visible : Visibility.Collapsed;
        }

        // ------------------------------------------------------------------
        // Scans
        // ------------------------------------------------------------------

        private async Task StartScanAsync(bool includeInventory)
        {
            _retryInventory = includeInventory;
            SetBusy(includeInventory ? "inventory" : "scan",
                includeInventory ? T("正在深度盘点 C 盘…") : T("正在只读扫描 C 盘…"),
                includeInventory
                    ? T("首次可能需要几分钟，取决于磁盘与文件数量。可随时点「取消扫描」；取消不会修改任何文件。")
                    : T("只读取文件大小与元数据，不会修改任何文件。"));
            string outDir = null;
            try
            {
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
                outDir = Path.Combine(_dataRoot, "scans", stamp);
                Directory.CreateDirectory(outDir);
                string args = "-OutputDirectory " + Quote(outDir) + " -MinimumAgeDays " +
                              _minimumAgeDays.ToString(CultureInfo.InvariantCulture);
                if (includeInventory) { args += " -Inventory"; }
                ProcResult r = await RunPsAsync(_scanScript, args);
                if (_closing) { return; }
                if (_cancelRequested)
                {
                    TryRemoveScanDirectory(outDir);
                    ClearBusy();
                    _txtScanMeta.Text = T("已取消扫描 · 未修改任何文件");
                    return;
                }
                string scanJson = Path.Combine(outDir, "scan.json");
                if (r.ExitCode != 0 || !File.Exists(scanJson))
                {
                    ShowErrorState(T("扫描没有完成"), DescribeError(r, T("扫描脚本退出，但没有生成结果文件。")), includeInventory);
                    return;
                }
                ScanInfo scan = ScanInfo.Load(scanJson, Path.Combine(outDir, "report.md"));
                _lastScan = scan;
                _lastScanDir = outDir;
                _minimumAgeDays = scan.MinimumAgeDays;
                ApplyAgeThresholdToControls();
                _lastScanSeconds = (DateTime.UtcNow - _busyStartedUtc).TotalSeconds;
                ApplyScan(scan);
                _btnOpenReport.IsEnabled = true;
                _btnRailOpenFolder.IsEnabled = true;
                _btnRailCopySummary.IsEnabled = true;
                _btnRailCopySummary.Content = T("复制扫描摘要");
                if (includeInventory)
                {
                    _currentPage = "inventory";
                    _navInventory.IsChecked = true;
                    _navClean.IsChecked = false;
                }
                ClearBusy();
            }
            catch (Exception ex)
            {
                if (_cancelRequested)
                {
                    TryRemoveScanDirectory(outDir);
                    ClearBusy();
                    _txtScanMeta.Text = T("已取消扫描 · 未修改任何文件");
                }
                else if (!_closing) { ShowErrorState(T("扫描时出现异常"), ex.Message, includeInventory); }
            }
        }

        private static void TryRemoveScanDirectory(string directory)
        {
            if (String.IsNullOrEmpty(directory)) { return; }
            try { if (Directory.Exists(directory)) { Directory.Delete(directory, true); } }
            catch { }
        }

        private void SetBusy(string kind, string title, string subtitle)
        {
            _busy = true;
            _operationKind = kind;
            _cancelRequested = false;
            _busyStartedUtc = DateTime.UtcNow;
            _pageClean.Visibility = Visibility.Collapsed;
            _pageInventory.Visibility = Visibility.Collapsed;
            _statePanel.Visibility = Visibility.Visible;
            _txtStateTitle.Text = title;
            _txtStateSub.Text = subtitle;
            _stateProgress.Visibility = Visibility.Visible;
            StartStateSweep();
            _btnStateRetry.Visibility = Visibility.Collapsed;
            _btnStateCancel.IsEnabled = true;
            _btnStateCancel.Visibility = (kind == "scan" || kind == "inventory") ? Visibility.Visible : Visibility.Collapsed;
            _txtStateElapsed.Visibility = Visibility.Visible;
            _txtStateElapsed.Text = T("已用时 0 秒");
            if (_busyTimer == null)
            {
                _busyTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
                _busyTimer.Tick += OnBusyTimerTick;
            }
            _busyTimer.Start();
            _age7.IsEnabled = false;
            _age14.IsEnabled = false;
            _age30.IsEnabled = false;
            _navClean.IsEnabled = false;
            _navInventory.IsEnabled = false;
        }

        private void ClearBusy()
        {
            _busy = false;
            _cancelRequested = false;
            _operationKind = "";
            _navClean.IsEnabled = true;
            _navInventory.IsEnabled = true;
            _age7.IsEnabled = true;
            _age14.IsEnabled = true;
            _age30.IsEnabled = true;
            _statePanel.Visibility = Visibility.Collapsed;
            StopStateSweep();
            StopBusyTimer();
            ApplyPageVisibility();
            UpdateSelectionSummary();
        }

        private void ShowErrorState(string title, string detail, bool retryInventory)
        {
            _busy = true;
            _operationKind = "error";
            _retryInventory = retryInventory;
            _pageClean.Visibility = Visibility.Collapsed;
            _pageInventory.Visibility = Visibility.Collapsed;
            _statePanel.Visibility = Visibility.Visible;
            _txtStateTitle.Text = title;
            _txtStateSub.Text = detail;
            _stateProgress.Visibility = Visibility.Collapsed;
            StopStateSweep();
            StopBusyTimer();
            _btnStateRetry.Visibility = Visibility.Visible;
            _navClean.IsEnabled = false;
            _navInventory.IsEnabled = false;
        }

        private void OnBusyTimerTick(object sender, EventArgs e)
        {
            if (!_busy) { StopBusyTimer(); return; }
            _txtStateElapsed.Text = F("已用时 {0}", FormatDuration((DateTime.UtcNow - _busyStartedUtc).TotalSeconds));
        }

        private void StopBusyTimer()
        {
            if (_busyTimer != null) { _busyTimer.Stop(); }
            _txtStateElapsed.Visibility = Visibility.Collapsed;
        }

        private void OnCancelScanClick(object sender, RoutedEventArgs e)
        {
            if (!_busy || (_operationKind != "scan" && _operationKind != "inventory")) { return; }
            _cancelRequested = true;
            _btnStateCancel.IsEnabled = false;
            _txtStateTitle.Text = T("正在取消只读扫描…");
            _txtStateSub.Text = T("马上停止扫描；不会修改或删除任何文件。");
            try
            {
                if (_activeProcess != null && !_activeProcess.HasExited) { _activeProcess.Kill(); }
            }
            catch { }
            DebugLog("Cancel scan requested");
        }

        private void StartStateSweep()
        {
            TranslateTransform transform = _stateProgressSweep.RenderTransform as TranslateTransform;
            if (transform == null) { return; }
            DoubleAnimation animation = new DoubleAnimation(-90.0, 270.0, new Duration(TimeSpan.FromSeconds(1.25)));
            animation.RepeatBehavior = RepeatBehavior.Forever;
            transform.BeginAnimation(TranslateTransform.XProperty, animation);
        }

        private void StopStateSweep()
        {
            TranslateTransform transform = _stateProgressSweep.RenderTransform as TranslateTransform;
            if (transform != null) { transform.BeginAnimation(TranslateTransform.XProperty, null); }
        }

        private static string FormatDuration(double seconds)
        {
            int total = (int)Math.Round(seconds);
            if (total >= 60)
            {
                return F("{0} 分 {1} 秒", total / 60, total % 60);
            }
            return F("{0} 秒", total);
        }

        private async Task<ProcResult> RunPsAsync(string scriptPath, string arguments)
        {
            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.System);
            string powershell = Path.Combine(winDir, @"WindowsPowerShell\v1.0\powershell.exe");
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = powershell;
            psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -File " + Quote(scriptPath) + " " + arguments;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.WorkingDirectory = _engineDir;
            psi.StandardOutputEncoding = new UTF8Encoding(false);
            psi.StandardErrorEncoding = new UTF8Encoding(false);
            Process proc = new Process();
            proc.StartInfo = psi;
            proc.Start();
            _activeProcess = proc;
            try
            {
                Task<string> outTask = proc.StandardOutput.ReadToEndAsync();
                Task<string> errTask = proc.StandardError.ReadToEndAsync();
                await Task.Run(delegate { proc.WaitForExit(); });
                ProcResult r = new ProcResult();
                r.Output = await outTask;
                r.Error = await errTask;
                r.ExitCode = proc.ExitCode;
                return r;
            }
            finally
            {
                if (ReferenceEquals(_activeProcess, proc)) { _activeProcess = null; }
                proc.Dispose();
            }
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        private static string T(string zh)
        {
            return Localization.T(zh);
        }

        private static string F(string zh, params object[] args)
        {
            return Localization.F(zh, args);
        }

        private static string DescribeError(ProcResult r, string fallback)
        {
            string detail = ((r.Error ?? "") + "\n" + (r.Output ?? "")).Trim();
            if (detail.Length == 0) { detail = F("{0}（退出码：{1}）", fallback, r.ExitCode); }
            if (detail.Length > 1500) { detail = detail.Substring(detail.Length - 1500); }
            return detail;
        }

        private void ApplyScan(ScanInfo scan)
        {
            _lastScan = scan;
            _safeVms.Clear();
            _cautionVms.Clear();
            _aiVms.Clear();
            long safeTotal = 0;
            long cautionTotal = 0;
            int safeCount = 0;
            int cautionCount = 0;
            foreach (CandidateInfo c in scan.Candidates)
            {
                if (c.EligibleBytes <= 0) { continue; }
                CandidateVm vm = new CandidateVm(c);
                vm.PropertyChanged += OnCandidatePropertyChanged;
                if (c.Tier == "caution")
                {
                    if (c.Category == "AI 工具缓存") { _aiVms.Add(vm); }
                    else { _cautionVms.Add(vm); }
                    cautionTotal += c.EligibleBytes;
                    cautionCount++;
                }
                else
                {
                    _safeVms.Add(vm);
                    safeTotal += c.EligibleBytes;
                    safeCount++;
                }
            }
            int safeSelectable = _safeVms.Count(v => v.Selectable);
            int cautionSelectable = _cautionVms.Count(v => v.Selectable);
            int aiSelectable = _aiVms.Count(v => v.Selectable);
            _txtSafeStat.Text = Fmt.Bytes(safeTotal);
            _txtSafeCount.Text = F("{0} 项 · 当前可选 {1} 项", safeCount, safeSelectable);
            _txtCautionStat.Text = Fmt.Bytes(cautionTotal);
            _txtCautionCount.Text = F("{0} 项 · 当前可选 {1} 项", cautionCount, cautionSelectable + aiSelectable);

            long manualBytes = 0;
            int manualSized = 0;
            foreach (ManualFinding f in scan.ManualFindings)
            {
                if (f.Bytes.HasValue)
                {
                    manualBytes += f.Bytes.Value;
                    manualSized++;
                }
            }
            if (manualSized > 0)
            {
                _manualStatCard.Visibility = Visibility.Visible;
                _txtManualStat.Text = Fmt.Bytes(manualBytes);
                _txtManualCount.Text = F("{0} 项 · 仅报告", manualSized);
            }
            else
            {
                _manualStatCard.Visibility = Visibility.Collapsed;
            }

            _txtAdmin.Text = scan.IsAdministrator ? T("管理员权限") : T("普通权限");
            _candidateSummaryBase = F("{0} 项安全档 · {1} 项谨慎档", safeCount, cautionCount);
            _txtSafeCountBadge.Text = F("可选 {0} / {1}", safeSelectable, safeCount);
            _txtCautionCountBadge.Text = F("可选 {0} / {1}", cautionSelectable, _cautionVms.Count);
            _txtAiCountBadge.Text = F("可选 {0} / {1}", aiSelectable, _aiVms.Count);
            _noCandidatesPanel.Visibility = (safeCount + cautionCount == 0) ? Visibility.Visible : Visibility.Collapsed;
            RefreshCandidateViews();

            ApplyVolume(scan);
            if (_lastScanSeconds >= 0) { _txtScanMeta.Text += F(" · 耗时 {0}", FormatDuration(_lastScanSeconds)); }
            UpdateSelectionSummary();
            RenderInventory(scan);
        }

        private void _safeSectionVisibility(int safeCount)
        {
            // The section wrapper is the first child StackPanel in the scroll stack.
            StackPanel safeSection = Find<StackPanel>("SafeSection");
            if (safeSection != null) { safeSection.Visibility = safeCount > 0 ? Visibility.Visible : Visibility.Collapsed; }
        }

        private void _cautionSectionVisibility(int cautionCount)
        {
            StackPanel cautionSection = Find<StackPanel>("CautionSection");
            if (cautionSection != null) { cautionSection.Visibility = cautionCount > 0 ? Visibility.Visible : Visibility.Collapsed; }
        }

        private void _aiSectionVisibility(int aiCount)
        {
            StackPanel aiSection = Find<StackPanel>("AiSection");
            if (aiSection != null) { aiSection.Visibility = aiCount > 0 ? Visibility.Visible : Visibility.Collapsed; }
        }

        private void ApplyVolume(ScanInfo scan)
        {
            VolumeInfo v = scan.Volume;
            if (v.TotalBytes <= 0) { return; }
            double usedRatio = (double)v.UsedBytes / (double)v.TotalBytes;
            double usedPct = usedRatio * 100.0;
            _txtFree.Text = Fmt.Gb(v.FreeBytes);
            _txtVolumeLine.Text = F("共 {0} · 已用 {1}", Fmt.Bytes(v.TotalBytes), Fmt.Bytes(v.UsedBytes));
            _txtUsagePct.Text = usedPct.ToString("0.0", CultureInfo.InvariantCulture) + "%";
            _usageArc.Data = BuildArc(75, 75, 57, usedRatio);
            if (usedPct >= 90.0)
            {
                _txtHealth.Text = T("空间偏紧");
                _txtHealth.Foreground = Palette.Make("#FFD0AD");
                _healthDot.Fill = Palette.Warm;
                _healthChip.Background = Palette.Make("#3A2522");
                _usageArc.Stroke = Palette.Gradient("#FFC36B", "#FF7D8F");
            }
            else if (usedPct >= 80.0)
            {
                _txtHealth.Text = T("需要留意");
                _txtHealth.Foreground = Palette.Make("#FBE0A0");
                _healthDot.Fill = Palette.Amber;
                _healthChip.Background = Palette.Make("#302917");
                _usageArc.Stroke = Palette.Gradient("#F8D36A", "#F8A84A");
            }
            else
            {
                _txtHealth.Text = T("空间充足");
                _txtHealth.Foreground = Palette.Make("#A1F3EB");
                _healthDot.Fill = Palette.Teal;
                _healthChip.Background = Palette.Make("#123534");
                _usageArc.Stroke = Palette.Gradient("#3DDCFF", "#4D93FF");
            }
            DateTime created;
            if (DateTime.TryParse(scan.CreatedAt, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out created))
            {
                _txtScanMeta.Text = F("只读扫描 · {0}", created.ToLocalTime().ToString("HH:mm:ss"));
            }
            else
            {
                _txtScanMeta.Text = T("只读扫描完成");
            }
        }

        private static Geometry BuildArc(double cx, double cy, double radius, double fraction)
        {
            StreamGeometry geometry = new StreamGeometry();
            if (fraction <= 0) { return geometry; }
            if (fraction > 0.9999) { fraction = 0.9999; }
            double startAngle = -90.0;
            double sweep = 360.0 * fraction;
            Point p0 = PointOnCircle(cx, cy, radius, startAngle);
            Point p1 = PointOnCircle(cx, cy, radius, startAngle + sweep);
            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(p0, false, false);
                context.ArcTo(p1, new Size(radius, radius), 0, sweep > 180.0,
                    SweepDirection.Clockwise, true, false);
            }
            geometry.Freeze();
            return geometry;
        }

        private static Point PointOnCircle(double cx, double cy, double radius, double degrees)
        {
            double rad = degrees * Math.PI / 180.0;
            return new Point(cx + radius * Math.Cos(rad), cy + radius * Math.Sin(rad));
        }

        private void OnCandidatePropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "IsSelected" && !_suspendSelectionUpdate)
            {
                UpdateSelectionSummary();
            }
        }

        private List<CandidateVm> AllCandidates()
        {
            List<CandidateVm> all = new List<CandidateVm>();
            all.AddRange(_safeVms);
            all.AddRange(_cautionVms);
            all.AddRange(_aiVms);
            return all;
        }

        private List<CandidateVm> SelectedCandidates()
        {
            return AllCandidates().Where(v => v.IsSelected && v.Selectable).ToList();
        }

        private void UpdateSelectionSummary()
        {
            List<CandidateVm> selected = SelectedCandidates();
            long bytes = 0;
            foreach (CandidateVm v in selected) { bytes += v.Info.EligibleBytes; }
            _txtSelectionCount.Text = F("已选择 {0} 项", selected.Count);
            _txtSelectionBytes.Text = F("预计可清理 {0} · 预览前不会删除任何文件", Fmt.Bytes(bytes));
            _txtRailSelectionCount.Text = F("{0} 项", selected.Count);
            _txtRailSelectionBytes.Text = F("预计可清理 {0}", Fmt.Bytes(bytes));
            if (selected.Count == 0)
            {
                _txtRailSelectedNames.Text = T("尚未选择任何项目");
                _txtRailSelectedNames.Foreground = Palette.Make("#5F7A98");
            }
            else
            {
                List<string> names = new List<string>();
                foreach (CandidateVm v in selected) { names.Add(v.Title); }
                string joined = String.Join(" · ", names.Take(4).ToArray());
                if (names.Count > 4) { joined += F("  … +{0} 项", names.Count - 4); }
                _txtRailSelectedNames.Text = joined;
                _txtRailSelectedNames.Foreground = Palette.Make("#B7D5ED");
            }
            _btnRailCopySummary.Content = T("复制扫描摘要");
            _btnPreview.IsEnabled = selected.Count > 0 && !_busy;
            _btnClearSelection.IsEnabled = selected.Count > 0 && !_busy;
            _btnSelectSafe.IsEnabled = _safeVms.Any(v => v.Selectable) && !_busy;
        }

        private void SelectSafeCandidates()
        {
            if (_busy) { return; }
            _suspendSelectionUpdate = true;
            try
            {
                foreach (CandidateVm v in _safeVms)
                {
                    if (v.Selectable) { v.IsSelected = true; }
                }
            }
            finally { _suspendSelectionUpdate = false; }
            UpdateSelectionSummary();
        }

        private void ClearSelection()
        {
            if (_busy) { return; }
            _suspendSelectionUpdate = true;
            try
            {
                foreach (CandidateVm v in AllCandidates()) { v.IsSelected = false; }
            }
            finally { _suspendSelectionUpdate = false; }
            UpdateSelectionSummary();
        }

        private bool CandidatePassesViewFilter(object item)
        {
            CandidateVm vm = item as CandidateVm;
            if (vm == null) { return false; }
            bool categoryMatch;
            if (_candidateFilter == "safe") { categoryMatch = vm.Tier == "safe"; }
            else if (_candidateFilter == "ai")
            {
                categoryMatch = vm.Tier == "caution" && vm.Info.Category == "AI 工具缓存";
            }
            else if (_candidateFilter == "other")
            {
                categoryMatch = vm.Tier == "caution" && vm.Info.Category != "AI 工具缓存";
            }
            else { categoryMatch = true; }
            if (!categoryMatch) { return false; }
            string term = (_searchText ?? "").Trim();
            if (term.Length == 0) { return true; }
            string haystack = vm.Title + " " + vm.Id + " " + vm.Description + " " + vm.Tradeoff + " " +
                              vm.Info.Category;
            return haystack.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void RefreshCandidateViews()
        {
            if (_safeView == null) { return; }
            _safeView.Refresh();
            _cautionView.Refresh();
            _aiView.Refresh();
            int safeVisible = _safeView.Cast<CandidateVm>().Count();
            int cautionVisible = _cautionView.Cast<CandidateVm>().Count();
            int aiVisible = _aiView.Cast<CandidateVm>().Count();
            int visible = safeVisible + cautionVisible + aiVisible;
            int total = _safeVms.Count + _cautionVms.Count + _aiVms.Count;
            _safeSectionVisibility(safeVisible);
            _cautionSectionVisibility(cautionVisible);
            _aiSectionVisibility(aiVisible);
            bool filtered = _candidateFilter != "all" || !String.IsNullOrWhiteSpace(_searchText);
            _txtCandidateSummary.Text = filtered ? F("显示 {0} / {1} 项", visible, total) : _candidateSummaryBase;
            _txtRailFilterCount.Text = filtered ? F("显示 {0} / {1} 项", visible, total) : F("全部 {0} 项", total);
            _filterEmptyPanel.Visibility = (total > 0 && visible == 0) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SetCandidateFilter(string filter)
        {
            if (_candidateFilter == filter) { return; }
            _candidateFilter = filter;
            RefreshCandidateViews();
            DebugLog("Candidate filter: " + filter);
        }

        private void ResetCandidateFilters()
        {
            _candidateFilter = "all";
            _searchText = "";
            if (!String.IsNullOrEmpty(_txtSearch.Text)) { _txtSearch.Text = ""; }
            if (_filterAll.IsChecked != true) { _filterAll.IsChecked = true; }
            RefreshCandidateViews();
        }

        private int LoadMinimumAgeDays()
        {
            try
            {
                string path = Path.Combine(_dataRoot, "ui-settings.txt");
                if (File.Exists(path))
                {
                    int days;
                    if (Int32.TryParse(File.ReadAllText(path).Trim(), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out days) && (days == 7 || days == 14 || days == 30))
                    {
                        return days;
                    }
                }
            }
            catch { }
            return 7;
        }

        private void SaveMinimumAgeDays()
        {
            try
            {
                Directory.CreateDirectory(_dataRoot);
                File.WriteAllText(Path.Combine(_dataRoot, "ui-settings.txt"),
                    _minimumAgeDays.ToString(CultureInfo.InvariantCulture));
            }
            catch { }
        }

        private void ApplyAgeThresholdToControls()
        {
            if (_age7 == null) { return; }
            _age7.IsChecked = _minimumAgeDays == 7;
            _age14.IsChecked = _minimumAgeDays == 14;
            _age30.IsChecked = _minimumAgeDays == 30;
            _txtAgeInfo.Text = F("只清理早于 {0} 天的文件；修改后自动重新扫描。", _minimumAgeDays);
        }

        private async Task ChangeAgeThresholdAsync(int days)
        {
            if (_busy) { ApplyAgeThresholdToControls(); return; }
            if (_minimumAgeDays == days) { return; }
            _minimumAgeDays = days;
            SaveMinimumAgeDays();
            ApplyAgeThresholdToControls();
            DebugLog("MinimumAgeDays changed to " + days);
            await StartScanAsync(false);
        }

        private string LoadLanguagePreference()
        {
            try
            {
                string path = Path.Combine(_dataRoot, "ui-language.txt");
                if (File.Exists(path))
                {
                    string saved = File.ReadAllText(path).Trim();
                    if (saved == "en" || saved == "zh-CN") { return saved; }
                }
            }
            catch { }
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? "zh-CN" : "en";
        }

        private void SaveLanguagePreference()
        {
            try
            {
                Directory.CreateDirectory(_dataRoot);
                File.WriteAllText(Path.Combine(_dataRoot, "ui-language.txt"), Localization.Current);
            }
            catch { }
        }

        private void ApplyBrandTypography()
        {
            _brandTitle.FontSize = Localization.IsEnglish ? 15.0 : 18.0;
        }

        private void ApplyLanguageControls()
        {
            if (_langZh == null) { return; }
            _langZh.IsChecked = Localization.Current != "en";
            _langEn.IsChecked = Localization.Current == "en";
        }

        private void ChangeLanguage(string language)
        {
            if (language != "en" && language != "zh-CN") { return; }
            if (Localization.Current == language) { return; }
            Localization.Current = language;
            SaveLanguagePreference();
            Localization.ApplyStatic(_window);
            ApplyBrandTypography();
            ApplyLanguageControls();
            RefreshAfterLanguageChange();
            DebugLog("Language changed to " + language);
        }

        private void RefreshAfterLanguageChange()
        {
            List<string> selectedIds = SelectedCandidates().Select(v => v.Id).ToList();
            if (_lastScan != null) { ApplyScan(_lastScan); }
            if (selectedIds.Count > 0)
            {
                _suspendSelectionUpdate = true;
                try
                {
                    foreach (CandidateVm v in AllCandidates())
                    {
                        if (v.Selectable && selectedIds.Contains(v.Id)) { v.IsSelected = true; }
                    }
                }
                finally { _suspendSelectionUpdate = false; }
            }
            UpdateSelectionSummary();
            ApplyAgeThresholdToControls();
        }

        private void OpenLastScanFolder()
        {
            DebugLog("OpenLastScanFolder: " + _lastScanDir);
            OpenFolder(_lastScanDir);
        }

        private void OpenFolder(string directory)
        {
            if (String.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory)) { return; }
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + directory + "\""));
            }
            catch { }
        }

        private void CopyScanSummary()
        {
            if (_lastScan == null) { return; }
            List<CandidateVm> selected = SelectedCandidates();
            StringBuilder text = new StringBuilder();
            text.AppendLine(T("C 盘清理 · 只读扫描摘要"));
            text.AppendLine(F("C 盘可用：{0} / {1}", Fmt.Bytes(_lastScan.Volume.FreeBytes),
                Fmt.Bytes(_lastScan.Volume.TotalBytes)));
            long safeBytes = 0;
            foreach (CandidateVm v in _safeVms) { safeBytes += v.Info.EligibleBytes; }
            long cautionBytes = 0;
            foreach (CandidateVm v in _cautionVms) { cautionBytes += v.Info.EligibleBytes; }
            foreach (CandidateVm v in _aiVms) { cautionBytes += v.Info.EligibleBytes; }
            text.AppendLine(F("安全档：{0} 项 · {1}", _safeVms.Count, Fmt.Bytes(safeBytes)));
            text.AppendLine(F("谨慎档：{0} 项 · {1}", _cautionVms.Count + _aiVms.Count, Fmt.Bytes(cautionBytes)));
            text.AppendLine(F("年龄阈值：仅清理早于 {0} 天的文件", _minimumAgeDays));
            text.AppendLine(F("当前已选择：{0} 项", selected.Count));
            foreach (CandidateVm v in selected)
            {
                text.AppendLine("  • " + v.Title + " (" + v.Id + ")  " + Fmt.Bytes(v.Info.EligibleBytes));
            }
            text.AppendLine(T("尚未删除任何文件。"));
            try
            {
                Clipboard.SetText(text.ToString());
                _btnRailCopySummary.Content = T("已复制到剪贴板 ✓");
            }
            catch
            {
                _btnRailCopySummary.Content = T("复制失败，请重试");
            }
            DebugLog("CopyScanSummary: selected=" + selected.Count);
        }

        // ------------------------------------------------------------------
        // Inventory
        // ------------------------------------------------------------------

        private void RenderInventory(ScanInfo scan)
        {
            if (scan == null || scan.Inventory == null)
            {
                _inventorySummaryBar.Visibility = Visibility.Collapsed;
                _inventoryEmpty.Visibility = Visibility.Visible;
                _inventoryScroll.Visibility = Visibility.Collapsed;
                _btnInventoryScan.Content = T("开始盘点");
                _invDirList.ItemsSource = null;
                _invFileList.ItemsSource = null;
                return;
            }

            InventoryInfo inv = scan.Inventory;
            _inventorySummaryBar.Visibility = Visibility.Visible;
            _inventoryEmpty.Visibility = Visibility.Collapsed;
            _inventoryScroll.Visibility = Visibility.Visible;
            _btnInventoryScan.Content = T("重新盘点");

            DateTime created;
            if (DateTime.TryParse(scan.CreatedAt, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out created))
            {
                _txtInvSub.Text = F("扫描于 {0} · 文件逻辑大小，并非 NTFS 实际分配字节",
                    created.ToLocalTime().ToString("HH:mm:ss"));
            }
            else
            {
                _txtInvSub.Text = T("文件逻辑大小，并非 NTFS 实际分配字节");
            }
            _txtInvElapsed.Text = FormatDuration(inv.ElapsedSeconds);
            _txtInvErrors.Text = Fmt.Count(inv.AccessErrors);
            _txtInvLinks.Text = Fmt.Count(inv.ReparseSkipped);
            _txtInvFileSub.Text = F("阈值 ≥ {0} MB · 仅报告，不可一键删除", inv.LargeFileThresholdMB);

            List<UsageRowVm> dirRows = new List<UsageRowVm>();
            long maxDir = inv.Directories.Count > 0 ? Math.Max(1, inv.Directories[0].Bytes) : 1;
            foreach (InventoryDir dir in inv.Directories.Take(8))
            {
                UsageRowVm vm = new UsageRowVm();
                vm.Name = dir.Path;
                vm.FullPath = dir.Path;
                vm.SizeText = Fmt.Bytes(dir.Bytes);
                vm.Percent = Math.Min(100.0, Math.Max(0.0, dir.Bytes * 100.0 / maxDir));
                vm.BarBrush = Palette.DirectoryBar;
                dirRows.Add(vm);
            }
            _invDirList.ItemsSource = dirRows;

            List<UsageRowVm> fileRows = new List<UsageRowVm>();
            long maxFile = inv.TopFiles.Count > 0 ? Math.Max(1, inv.TopFiles[0].Bytes) : 1;
            foreach (TopFile file in inv.TopFiles.Take(8))
            {
                UsageRowVm vm = new UsageRowVm();
                vm.Name = file.Path;
                vm.FullPath = file.Path;
                vm.SizeText = Fmt.Bytes(file.Bytes);
                vm.Percent = Math.Min(100.0, Math.Max(0.0, file.Bytes * 100.0 / maxFile));
                vm.BarBrush = Palette.FileBar;
                fileRows.Add(vm);
            }
            _invFileList.ItemsSource = fileRows;
        }

        // ------------------------------------------------------------------
        // Dialogs
        // ------------------------------------------------------------------

        private async Task<bool> ShowDialogAsync(DialogSpec spec)
        {
            DebugLog("ShowDialogAsync ENTER: " + spec.Title);
            _dlgEyebrow.Text = spec.Eyebrow;
            _dlgTitle.Text = spec.Title;
            _dlgSubtitle.Text = spec.Subtitle;
            _dlgSubtitle.Visibility = String.IsNullOrEmpty(spec.Subtitle) ? Visibility.Collapsed : Visibility.Visible;
            _dlgHeroPanel.Visibility = String.IsNullOrEmpty(spec.Hero) ? Visibility.Collapsed : Visibility.Visible;
            _dlgHero.Text = spec.Hero;
            _dlgHeroLabel.Text = spec.HeroLabel;
            _dlgHeroLabel.Visibility = String.IsNullOrEmpty(spec.HeroLabel) ? Visibility.Collapsed : Visibility.Visible;
            _dlgBody.Text = spec.Body;
            _dlgBodyScroll.Visibility = String.IsNullOrEmpty(spec.Body) ? Visibility.Collapsed : Visibility.Visible;
            _dlgNote.Text = spec.Note;
            _dlgNote.Visibility = String.IsNullOrEmpty(spec.Note) ? Visibility.Collapsed : Visibility.Visible;
            _btnDlgPrimary.Content = spec.PrimaryText;
            _btnDlgPrimary.IsEnabled = spec.PrimaryEnabled;
            object resource = _window.FindResource(spec.UseDanger ? "DangerButtonStyle" : "PrimaryButtonStyle");
            _btnDlgPrimary.Style = resource as Style;
            _btnDlgSecondary.Content = String.IsNullOrEmpty(spec.SecondaryText) ? T("返回") : spec.SecondaryText;
            _btnDlgSecondary.Visibility = String.IsNullOrEmpty(spec.SecondaryText) ? Visibility.Collapsed : Visibility.Visible;
            _dialogTcs = new TaskCompletionSource<bool>();
            _dialogOverlay.Visibility = Visibility.Visible;
            _btnDlgPrimary.Focus();
            bool result = await _dialogTcs.Task;
            DebugLog("ShowDialogAsync RESUME: " + spec.Title + " -> " + result);
            _dialogTcs = null;
            return result;
        }

        private void CloseDialog(bool result)
        {
            if (_dialogTcs == null) { return; }
            DebugLog("CloseDialog: " + result + " title='" + _dlgTitle.Text + "'");
            TaskCompletionSource<bool> tcs = _dialogTcs;
            _dialogTcs = null;
            _dialogOverlay.Visibility = Visibility.Collapsed;
            tcs.TrySetResult(result);
        }

        private async Task ShowErrorDialogAsync(string title, string detail)
        {
            DialogSpec spec = new DialogSpec();
            spec.Eyebrow = T("操作未完成");
            spec.Title = title;
            spec.Body = String.IsNullOrWhiteSpace(detail) ? T("没有更多错误信息。") : detail;
            spec.PrimaryText = T("知道了");
            spec.SecondaryText = "";
            spec.PrimaryEnabled = true;
            await ShowDialogAsync(spec);
        }

        private static string StatusLabel(string status)
        {
            switch (status)
            {
                case "cleaned": return T("已清理");
                case "partial": return T("部分完成");
                case "failed": return T("失败");
                case "preview": return T("等待确认");
                case "skipped-needs-admin": return T("跳过：需要管理员");
                case "skipped-process-running": return T("跳过：相关应用正在运行");
                case "skipped-no-eligible": return T("跳过：没有符合条件的文件");
                case "skipped-no-roots": return T("跳过：目录不可用");
                default: return status;
            }
        }

        private async void OnPreviewClick(object sender, RoutedEventArgs e)
        {
            if (_busy || _lastScan == null) { return; }
            List<CandidateVm> selected = SelectedCandidates();
            if (selected.Count == 0) { return; }
            bool hasCaution = selected.Any(v => v.Tier == "caution");
            if (hasCaution)
            {
                List<CandidateVm> cautious = selected.Where(v => v.Tier == "caution").ToList();
                long cautiousBytes = 0;
                foreach (CandidateVm v in cautious) { cautiousBytes += v.Info.EligibleBytes; }
                StringBuilder lines = new StringBuilder();
                foreach (CandidateVm v in cautious)
                {
                    lines.Append("• ").Append(v.Title).Append(" (").Append(v.Id).Append(")  ").Append(Fmt.Bytes(v.Info.EligibleBytes)).Append("\n");
                    lines.Append("   ").Append(v.Tradeoff).Append("\n\n");
                }
                DialogSpec cautionSpec = new DialogSpec();
                cautionSpec.Eyebrow = T("谨慎档确认");
                cautionSpec.Title = T("请确认你接受这些项目的代价");
                cautionSpec.Subtitle = T("谨慎档仍可重建，但可能让你下次重新下载或等待更久。");
                cautionSpec.Hero = Fmt.Bytes(cautiousBytes);
                cautionSpec.HeroLabel = F("谨慎档预计可清理 · 共 {0} 项", cautious.Count);
                cautionSpec.Body = lines.ToString().Trim();
                cautionSpec.Note = T("点「继续预览」后仍然只是只读预览，还需要下一步明确确认才会删除文件。");
                cautionSpec.PrimaryText = T("我明白，继续预览");
                cautionSpec.SecondaryText = T("返回重选");
                cautionSpec.PrimaryEnabled = true;
                bool cautionAccepted = await ShowDialogAsync(cautionSpec);
                DebugLog("caution dialog returned: " + cautionAccepted);
                if (_closing || !cautionAccepted) { return; }
            }

            string planPath = null;
            CleanupResultInfo preview = null;
            string previewErrorTitle = null;
            string previewErrorDetail = null;
            try
            {
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
                planPath = Path.Combine(_lastScanDir, "ui-plan-" + stamp + ".json");
                SetBusy("preview", T("正在生成清理预览…"), T("正在只读重算符合条件的文件，不会删除任何内容。"));
                string ids = String.Join(",", selected.Select(v => v.Id).ToArray());
                string args = "-ScanJson " + Quote(_lastScan.JsonPath) + " -ItemIds " + Quote(ids) +
                              " -OutputPath " + Quote(planPath) + " -UserConfirmed";
                if (hasCaution) { args += " -AcceptCaution"; }
                ProcResult planResult = await RunPsAsync(_newPlanScript, args);
                if (_closing) { return; }
                if (planResult.ExitCode != 0 || !File.Exists(planPath))
                {
                    previewErrorTitle = T("创建清理计划失败");
                    previewErrorDetail = DescribeError(planResult, T("计划脚本没有生成计划文件。"));
                }
                else
                {
                    ProcResult previewResult = await RunPsAsync(_invokeScript, "-PlanPath " + Quote(planPath));
                    if (_closing) { return; }
                    string previewFile = LatestFile(_lastScanDir, "cleanup-preview-*.json");
                    if (previewResult.ExitCode != 0 || previewFile == null)
                    {
                        previewErrorTitle = T("生成预览失败");
                        previewErrorDetail = DescribeError(previewResult, T("预览脚本没有生成结果文件。"));
                    }
                    else
                    {
                        preview = CleanupResultInfo.Load(previewFile);
                    }
                }
            }
            catch (Exception ex)
            {
                previewErrorTitle = T("预览时出现异常");
                previewErrorDetail = ex.Message;
            }
            if (_closing) { return; }
            ClearBusy();
            if (previewErrorTitle != null)
            {
                await ShowErrorDialogAsync(previewErrorTitle, previewErrorDetail);
                return;
            }
            long previewFiles = 0;
            long previewBytes = 0;
            int previewableItems = 0;
            int skippedItems = 0;
            StringBuilder body = new StringBuilder();
            foreach (CleanupItemInfo item in preview.Items)
            {
                previewFiles += item.EligibleFiles;
                previewBytes += item.EligibleBytes;
                if (item.Status == "preview") { previewableItems++; }
                else { skippedItems++; }
                body.Append("• ").Append(Localization.TargetTitleById(item.Id, item.Title)).Append("  ").Append(Fmt.Bytes(item.EligibleBytes))
                    .Append(F(" / {0} 个文件", Fmt.Count(item.EligibleFiles)))
                    .Append("  —  ").Append(StatusLabel(item.Status)).Append("\n");
            }
            DialogSpec previewSpec = new DialogSpec();
            previewSpec.Eyebrow = T("预览 · 尚未删除任何文件");
            previewSpec.Title = T("清理预览");
            previewSpec.Subtitle = T("请核对下面将处理的文件和数量。现在还没有删除任何文件。");
            previewSpec.Hero = Fmt.Bytes(previewBytes);
            previewSpec.HeroLabel = F("预计清理逻辑大小 · {0} 个文件 / {1} 项", Fmt.Count(previewFiles), preview.Items.Count);
            previewSpec.Body = body.ToString().Trim();
            previewSpec.Note = T("点击「确认清理」才会真正删除符合年龄阈值的文件；未选中的项目不会受影响。") +
                               (skippedItems > 0 ? F(" 有 {0} 项会被跳过，详见上方状态。", skippedItems) : "");
            previewSpec.PrimaryText = previewFiles > 0 ? T("确认清理") : T("没有可清理的文件");
            previewSpec.PrimaryEnabled = previewFiles > 0;
            previewSpec.UseDanger = true;
            previewSpec.SecondaryText = T("返回重选");
            bool proceed = await ShowDialogAsync(previewSpec);
            DebugLog("preview dialog returned: " + proceed);
            if (_closing || !proceed) { return; }

            DebugLog("about to request ConfirmClean for plan: " + planPath);
            string cleanErrorTitle = null;
            string cleanErrorDetail = null;
            CleanupResultInfo result = null;
            try
            {
                SetBusy("clean", T("正在清理已确认的项目…"), T("只处理刚才计划里的白名单项目；完成前请不要关闭窗口。"));
                ProcResult cleanResult = await RunPsAsync(_invokeScript,
                    "-PlanPath " + Quote(planPath) + " -ConfirmClean");
                if (_closing) { return; }
                string resultFile = LatestFile(_lastScanDir, "cleanup-result-*.json");
                if (cleanResult.ExitCode != 0 || resultFile == null)
                {
                    cleanErrorTitle = T("清理脚本没有正常完成");
                    cleanErrorDetail = DescribeError(cleanResult, T("清理脚本没有生成结果文件。"));
                }
                else
                {
                    result = CleanupResultInfo.Load(resultFile);
                }
            }
            catch (Exception ex)
            {
                cleanErrorTitle = T("清理时出现异常");
                cleanErrorDetail = ex.Message;
            }
            if (_closing) { return; }
            ClearBusy();
            if (cleanErrorTitle != null)
            {
                await ShowErrorDialogAsync(cleanErrorTitle, cleanErrorDetail);
                if (!_closing) { await StartScanAsync(false); }
                return;
            }
            await ShowResultDialogAsync(result);
            DebugLog("result dialog returned; refreshing scan");
            if (!_closing) { await StartScanAsync(false); }
        }

        private async Task ShowResultDialogAsync(CleanupResultInfo result)
        {
            CleanupSummaryInfo s = result.Summary;
            bool hasDeletion = s.TotalDeletedFiles > 0;
            bool hasFailure = s.TotalFailedFiles > 0;
            int skipped = 0;
            foreach (CleanupItemInfo item in result.Items)
            {
                if (item.Status.StartsWith("skipped", StringComparison.OrdinalIgnoreCase)) { skipped++; }
            }
            DialogSpec spec = new DialogSpec();
            if (hasDeletion && !hasFailure)
            {
                spec.Eyebrow = T("清理完成");
                spec.Title = T("C 盘清理完成");
            }
            else if (hasDeletion)
            {
                spec.Eyebrow = T("部分完成");
                spec.Title = T("有一些文件没有处理");
            }
            else
            {
                spec.Eyebrow = T("没有完成删除");
                spec.Title = T("没有删除任何文件");
            }
            spec.Subtitle = T("已按你确认的清单执行；下面是可核对的结果。");
            spec.Hero = Fmt.Bytes(s.TotalDeletedBytes);
            spec.HeroLabel = F("成功删除的文件逻辑大小 · {0} 个文件", Fmt.Count(s.TotalDeletedFiles));
            StringBuilder body = new StringBuilder();
            if (s.FreeBytesBefore.HasValue && s.FreeBytesAfter.HasValue)
            {
                body.Append(F("• C 盘可用：{0} → {1}（实测 {2}）\n", Fmt.Bytes(s.FreeBytesBefore.Value),
                    Fmt.Bytes(s.FreeBytesAfter.Value), Fmt.SignedBytes(s.FreeBytesDelta)));
            }
            body.Append(F("• 成功删除 {0} 个文件；失败 {1} 个", Fmt.Count(s.TotalDeletedFiles), Fmt.Count(s.TotalFailedFiles)));
            if (skipped > 0) { body.Append(F("；跳过 {0} 项", skipped)); }
            body.Append("\n");
            foreach (CleanupItemInfo item in result.Items)
            {
                body.Append("• ").Append(Localization.TargetTitleById(item.Id, item.Title))
                    .Append("  —  ").Append(StatusLabel(item.Status));
                if (item.DeletedFiles > 0) { body.Append(F(" · 已删 {0}", Fmt.Bytes(item.DeletedBytes))); }
                if (item.FailedFiles > 0) { body.Append(F(" · 失败 {0} 个", Fmt.Count(item.FailedFiles))); }
                body.Append("\n");
            }
            spec.Body = body.ToString().Trim();
            spec.Note = T("「删除文件逻辑大小」是成功删除文件的 Length 之和；「可用空间实测变化」来自磁盘读数，可能受系统后台写入影响，两者不保证相等。");
            if (skipped > 0) { spec.Note += T(" 被跳过的项目可以稍后重新扫描、选择并再次确认清理。"); }
            spec.PrimaryText = T("完成");
            spec.SecondaryText = "";
            spec.PrimaryEnabled = true;
            await ShowDialogAsync(spec);
        }

        private void OpenReport()
        {
            if (_lastScan == null || String.IsNullOrEmpty(_lastScan.ReportPath)) { return; }
            string error = null;
            try
            {
                if (!File.Exists(_lastScan.ReportPath)) { throw new FileNotFoundException(T("找不到报告文件。"), _lastScan.ReportPath); }
                ProcessStartInfo psi = new ProcessStartInfo(_lastScan.ReportPath);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
            if (error != null)
            {
                Task unused = ShowErrorDialogAsync(T("无法打开完整报告"), error);
            }
        }

        private static string LatestFile(string directory, string searchPattern)
        {
            if (!Directory.Exists(directory)) { return null; }
            string[] files = Directory.GetFiles(directory, searchPattern);
            if (files.Length == 0) { return null; }
            Array.Sort(files, delegate(string a, string b)
            {
                return File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a));
            });
            return files[0];
        }
    }
}
