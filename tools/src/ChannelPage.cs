using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace HeiMaoUV32Tool
{
    public sealed class ChannelRowVM : INotifyPropertyChanged
    {
        public static readonly string[] ModOptions = { "自动", "FM", "NFM", "AM", "USB" };
        public static readonly string[] PwrOptions = { "全局", "0.2W", "2W", "5W", "10W" };
        public static readonly string[] ToneTypeOptions = { "关闭", "模拟", "数字N", "数字I" };
        public static readonly string[] OffValOptions = { "—" };
        public static readonly string[] CtcssOptions;
        public static readonly string[] DcsNOptions;
        public static readonly string[] DcsIOptions;
        public static readonly string[] ZoneOptions;

        static ChannelRowVM()
        {
            CtcssOptions = RadioProtocol.StdTones.Select(t => t.ToString("0.0", CultureInfo.InvariantCulture) + " Hz").ToArray();
            DcsNOptions = RadioProtocol.StdDcsCodes.Select(d => "D" + Convert.ToString(d, 8).PadLeft(3, '0') + "N").ToArray();
            DcsIOptions = RadioProtocol.StdDcsCodes.Select(d => "D" + Convert.ToString(d, 8).PadLeft(3, '0') + "I").ToArray();
            ZoneOptions = new string[16];
            ZoneOptions[0] = "无";
            for (int i = 1; i <= 15; i++) ZoneOptions[i] = "分区" + i;
        }

        public static string[] GetChoicesForMode(SubToneMode m)
        {
            if (m == SubToneMode.Ctcss) return CtcssOptions;
            if (m == SubToneMode.DcsN) return DcsNOptions;
            if (m == SubToneMode.DcsI) return DcsIOptions;
            return OffValOptions;
        }

        public static SubToneMode ParseModeLabel(string lbl)
        {
            if (lbl == "模拟") return SubToneMode.Ctcss;
            if (lbl == "数字N") return SubToneMode.DcsN;
            if (lbl == "数字I") return SubToneMode.DcsI;
            return SubToneMode.Off;
        }

        public static string FormatModeLabel(SubToneMode m)
        {
            int idx = (int)m;
            return idx >= 0 && idx < ToneTypeOptions.Length ? ToneTypeOptions[idx] : "关闭";
        }

        private ushort _number = 1;
        private string _name = "438.500";
        private string _rxText = "438.50000";
        private string _shiftText = "0";
        private string _modText = "自动";
        private string _pwrText = "全局";
        private SubToneMode _rxMode = SubToneMode.Off;
        private int _rxIdx = 8; // default 88.5 Hz when switched to CTCSS
        private SubToneMode _txMode = SubToneMode.Off;
        private int _txIdx = 8;
        private bool _noTx;
        private bool _skip;
        private int _zone;

        public event PropertyChangedEventHandler PropertyChanged;
        private void Notify(string prop) { if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(prop)); }

        public ushort Number { get { return _number; } set { if (_number != value) { _number = value; Notify("Number"); } } }
        public string Name { get { return _name; } set { string v = value ?? ""; if (_name != v) { _name = v; Notify("Name"); } } }
        public string RxText
        {
            get { return _rxText; }
            set
            {
                double d;
                string v = (value ?? "").Trim();
                if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                    v = Math.Max(18.0, Math.Min(1300.0, d)).ToString("0.00000", CultureInfo.InvariantCulture);
                if (_rxText != v) { _rxText = v; Notify("RxText"); }
            }
        }
        public string ShiftText
        {
            get { return _shiftText; }
            set
            {
                double d;
                string v = (value ?? "").Trim();
                if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                    v = Math.Abs(d) < 0.00001 ? "0" : d.ToString("+0.000;-0.000;0", CultureInfo.InvariantCulture);
                else if (v == "") v = "0";
                if (_shiftText != v) { _shiftText = v; Notify("ShiftText"); }
            }
        }
        public string ModText { get { return _modText; } set { if (_modText != value) { _modText = value ?? "自动"; Notify("ModText"); } } }
        public string PowerText { get { return _pwrText; } set { if (_pwrText != value) { _pwrText = value ?? "全局"; Notify("PowerText"); } } }

        // Independent RX Sub-tone (100% dropdown-driven!)
        public SubToneMode RxMode
        {
            get { return _rxMode; }
            set
            {
                if (_rxMode != value)
                {
                    bool wasDcs = _rxMode == SubToneMode.DcsN || _rxMode == SubToneMode.DcsI;
                    bool isDcs = value == SubToneMode.DcsN || value == SubToneMode.DcsI;
                    _rxMode = value;
                    if (value == SubToneMode.Ctcss && _rxIdx >= CtcssOptions.Length) _rxIdx = 8;
                    else if (isDcs && !wasDcs) _rxIdx = 0;
                    Notify("RxMode"); Notify("RxTypeText"); Notify("RxToneChoices"); Notify("RxToneVal"); Notify("RxToneEnabled");
                }
            }
        }
        public string RxTypeText { get { return FormatModeLabel(_rxMode); } set { RxMode = ParseModeLabel(value); } }
        public string[] RxToneChoices { get { return GetChoicesForMode(_rxMode); } }
        public bool RxToneEnabled { get { return _rxMode != SubToneMode.Off; } }
        public string RxToneVal
        {
            get
            {
                var ch = GetChoicesForMode(_rxMode);
                if (_rxMode == SubToneMode.Off) return ch[0];
                return ch[Math.Max(0, Math.Min(ch.Length - 1, _rxIdx))];
            }
            set
            {
                if (_rxMode == SubToneMode.Off || string.IsNullOrEmpty(value)) return;
                var ch = GetChoicesForMode(_rxMode);
                int idx = Array.IndexOf(ch, value);
                if (idx >= 0 && _rxIdx != idx) { _rxIdx = idx; Notify("RxToneVal"); }
            }
        }

        // Independent TX Sub-tone (100% dropdown-driven!)
        public SubToneMode TxMode
        {
            get { return _txMode; }
            set
            {
                if (_txMode != value)
                {
                    bool wasDcs = _txMode == SubToneMode.DcsN || _txMode == SubToneMode.DcsI;
                    bool isDcs = value == SubToneMode.DcsN || value == SubToneMode.DcsI;
                    _txMode = value;
                    if (value == SubToneMode.Ctcss && _txIdx >= CtcssOptions.Length) _txIdx = 8;
                    else if (isDcs && !wasDcs) _txIdx = 0;
                    Notify("TxMode"); Notify("TxTypeText"); Notify("TxToneChoices"); Notify("TxToneVal"); Notify("TxToneEnabled");
                }
            }
        }
        public string TxTypeText { get { return FormatModeLabel(_txMode); } set { TxMode = ParseModeLabel(value); } }
        public string[] TxToneChoices { get { return GetChoicesForMode(_txMode); } }
        public bool TxToneEnabled { get { return _txMode != SubToneMode.Off; } }
        public string TxToneVal
        {
            get
            {
                var ch = GetChoicesForMode(_txMode);
                if (_txMode == SubToneMode.Off) return ch[0];
                return ch[Math.Max(0, Math.Min(ch.Length - 1, _txIdx))];
            }
            set
            {
                if (_txMode == SubToneMode.Off || string.IsNullOrEmpty(value)) return;
                var ch = GetChoicesForMode(_txMode);
                int idx = Array.IndexOf(ch, value);
                if (idx >= 0 && _txIdx != idx) { _txIdx = idx; Notify("TxToneVal"); }
            }
        }

        public bool NoTx { get { return _noTx; } set { if (_noTx != value) { _noTx = value; Notify("NoTx"); } } }
        public bool Skip { get { return _skip; } set { if (_skip != value) { _skip = value; Notify("Skip"); } } }
        public int Zone
        {
            get { return _zone; }
            set { int v = Math.Max(0, Math.Min(15, value)); if (_zone != v) { _zone = v; Notify("Zone"); Notify("ZoneText"); } }
        }
        public string ZoneText
        {
            get { return ZoneOptions[_zone]; }
            set { int idx = Array.IndexOf(ZoneOptions, value); if (idx >= 0) Zone = idx; }
        }

        public void SetRxToneDirect(SubToneMode mode, int idx)
        {
            _rxMode = mode;
            var ch = GetChoicesForMode(mode);
            _rxIdx = mode == SubToneMode.Off ? 0 : Math.Max(0, Math.Min(ch.Length - 1, idx));
            Notify("RxMode"); Notify("RxTypeText"); Notify("RxToneChoices"); Notify("RxToneVal"); Notify("RxToneEnabled");
        }

        public void SetTxToneDirect(SubToneMode mode, int idx)
        {
            _txMode = mode;
            var ch = GetChoicesForMode(mode);
            _txIdx = mode == SubToneMode.Off ? 0 : Math.Max(0, Math.Min(ch.Length - 1, idx));
            Notify("TxMode"); Notify("TxTypeText"); Notify("TxToneChoices"); Notify("TxToneVal"); Notify("TxToneEnabled");
        }

        public int RxIdx { get { return _rxIdx; } }
        public int TxIdx { get { return _txIdx; } }

        public static ChannelRowVM FromEntry(ChannelEntry c)
        {
            var r = new ChannelRowVM
            {
                Number = c.Number,
                Name = c.Name ?? "",
                RxText = c.RxMhz.ToString("0.00000", CultureInfo.InvariantCulture),
                ShiftText = Math.Abs(c.ShiftMhz) < 0.00001 ? "0" : c.ShiftMhz.ToString("+0.000;-0.000;0", CultureInfo.InvariantCulture),
                ModText = ModOptions[c.Mod < ModOptions.Length ? c.Mod : 0],
                PowerText = PwrOptions[c.Power < PwrOptions.Length ? c.Power : 0],
                NoTx = c.NoTx,
                Skip = c.Skip,
                Zone = c.Zone <= 15 ? c.Zone : 0
            };
            r.SetRxToneDirect(c.RxToneMode, c.RxToneIdx);
            r.SetTxToneDirect(c.TxToneMode, c.TxToneIdx);
            return r;
        }

        public ChannelEntry ToEntry(int fallbackNum)
        {
            var c = new ChannelEntry();
            c.Number = Number > 0 ? Number : (ushort)fallbackNum;
            c.Name = Name ?? "";
            double rx; if (!double.TryParse(RxText, NumberStyles.Float, CultureInfo.InvariantCulture, out rx)) rx = 438.5;
            c.RxMhz = Math.Max(18.0, Math.Min(1300.0, rx));
            double sh; double.TryParse(ShiftText, NumberStyles.Float, CultureInfo.InvariantCulture, out sh);
            c.ShiftMhz = sh;
            int mi = Array.IndexOf(ModOptions, ModText); c.Mod = (byte)(mi >= 0 ? mi : 0);
            int pi = Array.IndexOf(PwrOptions, PowerText); c.Power = (byte)(pi >= 0 ? pi : 0);
            c.RxToneMode = _rxMode; c.RxToneIdx = _rxIdx;
            c.TxToneMode = _txMode; c.TxToneIdx = _txIdx;
            c.NoTx = NoTx;
            c.Skip = Skip;
            c.Zone = (byte)Math.Max(0, Math.Min(15, Zone));
            return c;
        }

        public ChannelRowVM Clone(ushort nextNum)
        {
            var r = new ChannelRowVM
            {
                Number = nextNum, Name = Name, RxText = RxText, ShiftText = ShiftText,
                ModText = ModText, PowerText = PowerText, NoTx = NoTx, Skip = Skip, Zone = Zone
            };
            r.SetRxToneDirect(_rxMode, _rxIdx);
            r.SetTxToneDirect(_txMode, _txIdx);
            return r;
        }
    }

    public sealed class ChannelPage : Grid
    {
        public readonly ObservableCollection<ChannelRowVM> Rows = new ObservableCollection<ChannelRowVM>();
        private readonly ICollectionView _view;
        private readonly DataGrid _grid;
        private readonly WpfSegmented _segMode;
        private readonly UIElement _chView;
        private readonly UIElement _zoneView;
        private readonly TextBox _txtSearch;
        private readonly ComboBox _cbZoneFilter;
        private readonly TextBlock _lblStats;
        private readonly Border _batchBar;
        private readonly TextBlock _lblBatchTitle;
        private readonly ComboBox _cbBatchZone, _cbBatchPwr, _cbBatchMod, _cbBatchNoTx;
        private readonly ComboBox _cbBatchRxType, _cbBatchRxVal, _cbBatchTxType, _cbBatchTxVal;
        private readonly TextBox[] _zoneInputs = new TextBox[15];
        private readonly TextBlock[] _zoneCountBadges = new TextBlock[15];
        private bool _updatingFilter;

        public event Action RequestReadFromRadio;
        public event Action RequestWriteToRadio;
        public event Action RequestImportCsv;
        public event Action RequestExportCsv;

        public ChannelPage()
        {
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Rows.Add(new ChannelRowVM { Number = 1, Name = "438.500", RxText = "438.50000" });
            _view = CollectionViewSource.GetDefaultView(Rows);

            // ---- Top Bar ----
            var topBar = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            _segMode = new WpfSegmented("信道列表 (1–1000)", "15 个中文分区") { Width = 280 };
            DockPanel.SetDock(_segMode, Dock.Left);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            actions.Children.Add(WpfTheme.MakeBtn("导入 CSV", "BtnSoft", (s, e) => { if (RequestImportCsv != null) RequestImportCsv(); }, "folder", new Thickness(0, 0, 6, 0)));
            actions.Children.Add(WpfTheme.MakeBtn("导出 CSV", "BtnSoft", (s, e) => { if (RequestExportCsv != null) RequestExportCsv(); }, null, new Thickness(0, 0, 14, 0)));
            actions.Children.Add(WpfTheme.MakeBtn("从手台读频", "BtnBlue", (s, e) => { if (RequestReadFromRadio != null) RequestReadFromRadio(); }, null, new Thickness(0, 0, 8, 0)));
            actions.Children.Add(WpfTheme.MakeBtn("写频到手台", "BtnGreen", (s, e) => { if (RequestWriteToRadio != null) RequestWriteToRadio(); }));
            DockPanel.SetDock(actions, Dock.Right);

            topBar.Children.Add(_segMode);
            topBar.Children.Add(actions);
            Grid.SetRow(topBar, 0);
            Children.Add(topBar);

            // ---- View 1: High-Capacity Channel Manager Card ----
            var chRoot = new Grid();
            chRoot.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            chRoot.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            chRoot.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Row 0: Search + Zone Filter + Quick Ops
            var toolStrip = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var searchBoxWrap = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(245, 245, 250)),
                BorderBrush = WpfTheme.BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
                Width = 195, Height = 30, Padding = new Thickness(8, 0, 6, 0), Margin = new Thickness(0, 0, 8, 0)
            };
            var sDock = new DockPanel();
            var icSearch = WpfTheme.Icon("search", 13, WpfTheme.BrSub);
            ((FrameworkElement)icSearch).Margin = new Thickness(0, 0, 6, 0);
            DockPanel.SetDock(icSearch, Dock.Left);
            _txtSearch = new TextBox
            {
                BorderThickness = new Thickness(0), Background = Brushes.Transparent,
                FontFamily = WpfTheme.UiFont, FontSize = 12, VerticalContentAlignment = VerticalAlignment.Center
            };
            var lblHint = new TextBlock
            {
                Text = "搜索名称 / 频率 / 亚音...", FontFamily = WpfTheme.UiFont, FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(160, 160, 172)), VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false
            };
            var searchHost = new Grid(); searchHost.Children.Add(lblHint); searchHost.Children.Add(_txtSearch);
            _txtSearch.TextChanged += (s, e) => { lblHint.Visibility = string.IsNullOrEmpty(_txtSearch.Text) ? Visibility.Visible : Visibility.Collapsed; RefreshFilter(); };
            sDock.Children.Add(icSearch); sDock.Children.Add(searchHost);
            searchBoxWrap.Child = sDock;
            DockPanel.SetDock(searchBoxWrap, Dock.Left);

            _cbZoneFilter = new ComboBox { Style = (Style)Application.Current.Resources["AppleComboBox"], Width = 140, Margin = new Thickness(0, 0, 8, 0) };
            _cbZoneFilter.SelectionChanged += (s, e) => { if (!_updatingFilter) RefreshFilter(); };
            DockPanel.SetDock(_cbZoneFilter, Dock.Left);

            var quickOps = new StackPanel { Orientation = Orientation.Horizontal };
            quickOps.Children.Add(MakeMiniBtn("+ 新增", "BtnSoft", (s, e) => AddChannel()));
            quickOps.Children.Add(MakeMiniBtn("复制", "BtnSoft", (s, e) => DuplicateSelected(), "copy"));
            quickOps.Children.Add(MakeMiniBtn("", "BtnSoft", (s, e) => MoveSelected(-1), "up", "上移选中信道"));
            quickOps.Children.Add(MakeMiniBtn("", "BtnSoft", (s, e) => MoveSelected(1), "down", "下移选中信道"));
            quickOps.Children.Add(MakeMiniBtn("重排编号", "BtnSoft", (s, e) => RenumberAll(), null, "按当前列表顺序重编 1..N"));
            quickOps.Children.Add(MakeMiniBtn("批量设置", "BtnSoft", (s, e) => ToggleBatchBar(), null, "批量下拉设置多条信道的收发亚音/分区/功率/调制"));
            quickOps.Children.Add(MakeMiniBtn("删除", "BtnDangerSoft", (s, e) => DeleteSelected(), "trash"));
            DockPanel.SetDock(quickOps, Dock.Left);

            _lblStats = new TextBlock { FontFamily = WpfTheme.UiFont, FontSize = 11.5, Foreground = WpfTheme.BrSub, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            DockPanel.SetDock(_lblStats, Dock.Right);

            toolStrip.Children.Add(searchBoxWrap); toolStrip.Children.Add(_cbZoneFilter); toolStrip.Children.Add(quickOps); toolStrip.Children.Add(_lblStats);
            Grid.SetRow(toolStrip, 0);
            chRoot.Children.Add(toolStrip);

            // Row 1: Contextual 100%-Dropdown Batch-Edit Bar (Zero Manual Typing!)
            _batchBar = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(238, 245, 255)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(196, 222, 255)),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9),
                Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(0, 0, 0, 8),
                Visibility = Visibility.Collapsed
            };
            var bRows = new StackPanel();
            var bLine1 = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            _lblBatchTitle = new TextBlock { Text = "批量设置：", FontFamily = WpfTheme.UiFont, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = WpfTheme.BrBlue, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            DockPanel.SetDock(_lblBatchTitle, Dock.Left);

            var bFields1 = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _cbBatchZone = MakeBatchCombo(116, "分区不变", "无 (0)", "分区 1", "分区 2", "分区 3", "分区 4", "分区 5", "分区 6", "分区 7", "分区 8", "分区 9", "分区 10", "分区 11", "分区 12", "分区 13", "分区 14", "分区 15");
            _cbBatchPwr = MakeBatchCombo(102, "功率不变", "全局", "0.2W", "2W", "5W", "10W");
            _cbBatchMod = MakeBatchCombo(102, "调制不变", "自动", "FM", "NFM", "AM", "USB");
            _cbBatchNoTx = MakeBatchCombo(104, "禁发不变", "允许发射", "禁止发射");
            bFields1.Children.Add(_cbBatchZone); bFields1.Children.Add(_cbBatchPwr); bFields1.Children.Add(_cbBatchMod); bFields1.Children.Add(_cbBatchNoTx);

            var bActionBtns = new StackPanel { Orientation = Orientation.Horizontal };
            var btnSyncTxToRx = WpfTheme.MakeBtn("发→收同亚音", "BtnSoft", (s, e) => CopyTxToneToRxSelected(), null, new Thickness(0, 0, 6, 0));
            btnSyncTxToRx.Padding = new Thickness(10, 4, 10, 4); btnSyncTxToRx.FontSize = 11.5; btnSyncTxToRx.ToolTip = "将选中行的发射亚音一键复制到接收亚音";
            var btnApplyBatch = WpfTheme.MakeBtn("应用到选中行", "BtnBlue", (s, e) => ApplyBatchEdit());
            btnApplyBatch.Padding = new Thickness(12, 4, 12, 4); btnApplyBatch.FontSize = 11.5;
            bActionBtns.Children.Add(btnSyncTxToRx); bActionBtns.Children.Add(btnApplyBatch);
            DockPanel.SetDock(bActionBtns, Dock.Right);

            bLine1.Children.Add(_lblBatchTitle); bLine1.Children.Add(bActionBtns); bLine1.Children.Add(bFields1);

            var bLine2 = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            bLine2.Children.Add(new TextBlock { Text = "接收亚音:", FontSize = 11.5, Foreground = WpfTheme.BrSub, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) });
            _cbBatchRxType = MakeBatchCombo(114, "收类型不变", "关闭", "模拟", "数字N", "数字I");
            _cbBatchRxVal = MakeBatchCombo(112, "—"); _cbBatchRxVal.IsEnabled = false;
            _cbBatchRxType.SelectionChanged += (s, e) => PopulateBatchToneVal(_cbBatchRxType, _cbBatchRxVal);
            bLine2.Children.Add(_cbBatchRxType); bLine2.Children.Add(_cbBatchRxVal);

            bLine2.Children.Add(new TextBlock { Text = "发射亚音:", FontSize = 11.5, Foreground = WpfTheme.BrSub, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 5, 0) });
            _cbBatchTxType = MakeBatchCombo(114, "发类型不变", "关闭", "模拟", "数字N", "数字I");
            _cbBatchTxVal = MakeBatchCombo(112, "—"); _cbBatchTxVal.IsEnabled = false;
            _cbBatchTxType.SelectionChanged += (s, e) => PopulateBatchToneVal(_cbBatchTxType, _cbBatchTxVal);
            bLine2.Children.Add(_cbBatchTxType); bLine2.Children.Add(_cbBatchTxVal);

            bRows.Children.Add(bLine1); bRows.Children.Add(bLine2);
            _batchBar.Child = bRows;
            Grid.SetRow(_batchBar, 1);
            chRoot.Children.Add(_batchBar);

            // Row 2: Virtualized DataGrid with 4 Pure-Dropdown Sub-Tone Columns (Zero Manual Typing!)
            _grid = new DataGrid
            {
                Style = (Style)Application.Current.Resources["AppleDataGrid"],
                ItemsSource = _view,
                EnableRowVirtualization = true,
                EnableColumnVirtualization = false
            };
            VirtualizingPanel.SetIsVirtualizing(_grid, true);
            VirtualizingPanel.SetVirtualizationMode(_grid, VirtualizationMode.Recycling);

            var cellTbStyle = (Style)Application.Current.Resources["AppleCellTextBlock"];
            var cellEditStyle = (Style)Application.Current.Resources["AppleCellTextBox"];
            _grid.Columns.Add(new DataGridTextColumn { Header = "序号", Binding = new Binding("Number") { UpdateSourceTrigger = UpdateSourceTrigger.LostFocus }, Width = new DataGridLength(54), MinWidth = 50, ElementStyle = cellTbStyle, EditingElementStyle = cellEditStyle });
            _grid.Columns.Add(new DataGridTextColumn { Header = "信道名称(中文)", Binding = new Binding("Name") { UpdateSourceTrigger = UpdateSourceTrigger.LostFocus }, Width = new DataGridLength(1.3, DataGridLengthUnitType.Star), MinWidth = 132, ElementStyle = cellTbStyle, EditingElementStyle = cellEditStyle });
            _grid.Columns.Add(new DataGridTextColumn { Header = "接收频率(MHz)", Binding = new Binding("RxText") { UpdateSourceTrigger = UpdateSourceTrigger.LostFocus }, Width = new DataGridLength(1.0, DataGridLengthUnitType.Star), MinWidth = 114, ElementStyle = cellTbStyle, EditingElementStyle = cellEditStyle });
            _grid.Columns.Add(new DataGridTextColumn { Header = "频差", Binding = new Binding("ShiftText") { UpdateSourceTrigger = UpdateSourceTrigger.LostFocus }, Width = new DataGridLength(78), MinWidth = 72, ElementStyle = cellTbStyle, EditingElementStyle = cellEditStyle });
            _grid.Columns.Add(MakeFixedComboColumn("调制", ChannelRowVM.ModOptions, "ModText", 74));
            _grid.Columns.Add(MakeFixedComboColumn("功率", ChannelRowVM.PwrOptions, "PowerText", 72));
            _grid.Columns.Add(MakeFixedComboColumn("收亚音类型", ChannelRowVM.ToneTypeOptions, "RxTypeText", 88));
            _grid.Columns.Add(MakeDynamicToneColumn("收亚音值", "RxToneChoices", "RxToneVal", "RxToneEnabled", 104));
            _grid.Columns.Add(MakeFixedComboColumn("发亚音类型", ChannelRowVM.ToneTypeOptions, "TxTypeText", 88));
            _grid.Columns.Add(MakeDynamicToneColumn("发亚音值", "TxToneChoices", "TxToneVal", "TxToneEnabled", 104));
            _grid.Columns.Add(MakeCheckColumn("禁发", "NoTx", 48));
            _grid.Columns.Add(MakeCheckColumn("扫跳", "Skip", 48));
            _grid.Columns.Add(MakeFixedComboColumn("分区", ChannelRowVM.ZoneOptions, "ZoneText", 82));

            _grid.SelectionChanged += (s, e) => UpdateSelectionUi();
            _grid.PreviewKeyDown += OnGridKeyDown;

            var gridWrap = new Border
            {
                BorderBrush = WpfTheme.BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10),
                ClipToBounds = true, Child = _grid
            };
            Grid.SetRow(gridWrap, 2);
            chRoot.Children.Add(gridWrap);

            _chView = WpfTheme.Card(null, chRoot);
            Grid.SetRow(_chView, 1);

            // ---- View 2: 15 Chinese Zones Card ----
            var zGrid = new Grid();
            for (int c = 0; c < 3; c++) zGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int r = 0; r < 5; r++) zGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            for (int i = 0; i < 15; i++)
            {
                var cell = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(249, 249, 253)),
                    BorderBrush = WpfTheme.BrDivider, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10),
                    Margin = new Thickness(6), Padding = new Thickness(12, 8, 12, 8), VerticalAlignment = VerticalAlignment.Center
                };
                var dock = new DockPanel();
                var topLine = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
                var badge = new TextBlock { Text = "0 信道", FontFamily = WpfTheme.UiFont, FontSize = 11, Foreground = WpfTheme.BrBlue };
                DockPanel.SetDock(badge, Dock.Right);
                topLine.Children.Add(badge);
                topLine.Children.Add(new TextBlock { Text = "分区 " + (i + 1).ToString("00"), FontFamily = WpfTheme.UiFont, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = WpfTheme.BrText });
                DockPanel.SetDock(topLine, Dock.Top);

                var tb = new TextBox { Style = (Style)Application.Current.Resources["AppleTextBox"], MaxLength = 11, Height = 30 };
                tb.TextChanged += (s, e) => RebuildZoneFilterDropdown();
                _zoneInputs[i] = tb;
                _zoneCountBadges[i] = badge;

                dock.Children.Add(topLine); dock.Children.Add(tb);
                cell.Child = dock;
                Grid.SetColumn(cell, i / 5); Grid.SetRow(cell, i % 5);
                zGrid.Children.Add(cell);
            }
            _zoneView = WpfTheme.Card("15 个中文分区名称（每个最多 5 个汉字 / 11 字节，写频时随信道一并写入）", zGrid);
            _zoneView.Visibility = Visibility.Collapsed;
            Grid.SetRow(_zoneView, 1);

            Children.Add(_chView);
            Children.Add(_zoneView);

            _segMode.SelectedIndexChanged += (s, e) =>
            {
                bool isCh = _segMode.SelectedIndex == 0;
                _chView.Visibility = isCh ? Visibility.Visible : Visibility.Collapsed;
                _zoneView.Visibility = isCh ? Visibility.Collapsed : Visibility.Visible;
                if (!isCh) UpdateZoneBadges();
            };

            RebuildZoneFilterDropdown();
            _view.Filter = FilterRow;
            UpdateSelectionUi();
        }

        private DataGridTemplateColumn MakeFixedComboColumn(string header, string[] items, string bindProp, double width)
        {
            var col = new DataGridTemplateColumn { Header = header, Width = new DataGridLength(width), MinWidth = width };
            var f = new FrameworkElementFactory(typeof(ComboBox));
            f.SetValue(FrameworkElement.StyleProperty, Application.Current.Resources["AppleCellCombo"]);
            f.SetValue(ComboBox.ItemsSourceProperty, items);
            f.SetBinding(ComboBox.SelectedItemProperty, new Binding(bindProp) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            col.CellTemplate = new DataTemplate { VisualTree = f };
            return col;
        }

        private DataGridTemplateColumn MakeDynamicToneColumn(string header, string choicesProp, string valProp, string enabledProp, double width)
        {
            var col = new DataGridTemplateColumn { Header = header, Width = new DataGridLength(width), MinWidth = width };
            var f = new FrameworkElementFactory(typeof(ComboBox));
            f.SetValue(FrameworkElement.StyleProperty, Application.Current.Resources["AppleCellCombo"]);
            f.SetValue(Control.FontFamilyProperty, WpfTheme.MonoFont);
            f.SetBinding(ComboBox.ItemsSourceProperty, new Binding(choicesProp));
            f.SetBinding(ComboBox.SelectedItemProperty, new Binding(valProp) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            f.SetBinding(UIElement.IsEnabledProperty, new Binding(enabledProp));
            col.CellTemplate = new DataTemplate { VisualTree = f };
            return col;
        }

        private DataGridTemplateColumn MakeCheckColumn(string header, string bindProp, double width)
        {
            var col = new DataGridTemplateColumn { Header = header, Width = new DataGridLength(width) };
            var f = new FrameworkElementFactory(typeof(CheckBox));
            f.SetValue(FrameworkElement.StyleProperty, Application.Current.Resources["AppleCellCheck"]);
            f.SetBinding(ToggleButton.IsCheckedProperty, new Binding(bindProp) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            col.CellTemplate = new DataTemplate { VisualTree = f };
            return col;
        }

        private void PopulateBatchToneVal(ComboBox typeCb, ComboBox valCb)
        {
            valCb.Items.Clear();
            int idx = typeCb.SelectedIndex;
            if (idx <= 1) // 不变 or 关闭
            {
                valCb.Items.Add("—"); valCb.SelectedIndex = 0; valCb.IsEnabled = false;
                return;
            }
            SubToneMode mode = idx == 2 ? SubToneMode.Ctcss : idx == 3 ? SubToneMode.DcsN : SubToneMode.DcsI;
            foreach (var s in ChannelRowVM.GetChoicesForMode(mode)) valCb.Items.Add(s);
            valCb.SelectedIndex = mode == SubToneMode.Ctcss ? 8 : 0; // default 88.5 Hz or D023
            valCb.IsEnabled = true;
        }

        private Button MakeMiniBtn(string text, string styleKey, RoutedEventHandler click, string icon = null, string tip = null)
        {
            var b = WpfTheme.MakeBtn(text, styleKey, click, icon, new Thickness(0, 0, 5, 0));
            b.Padding = new Thickness(string.IsNullOrEmpty(text) ? 7 : 8, 5, string.IsNullOrEmpty(text) ? 7 : 8, 5);
            b.Height = 30;
            b.FontSize = 11.5;
            if (tip != null) b.ToolTip = tip;
            return b;
        }

        private ComboBox MakeBatchCombo(double width, params string[] items)
        {
            var cb = new ComboBox { Style = (Style)Application.Current.Resources["AppleComboBox"], Width = width, Height = 27, FontSize = 11.5, Margin = new Thickness(0, 0, 6, 0) };
            foreach (var it in items) cb.Items.Add(it);
            cb.SelectedIndex = 0;
            return cb;
        }

        private void RebuildZoneFilterDropdown()
        {
            _updatingFilter = true;
            int prev = _cbZoneFilter.SelectedIndex;
            _cbZoneFilter.Items.Clear();
            _cbZoneFilter.Items.Add("全部分区");
            _cbZoneFilter.Items.Add("未分组 (0)");
            for (int i = 0; i < 15; i++)
            {
                string zn = (_zoneInputs[i] != null ? _zoneInputs[i].Text.Trim() : "");
                _cbZoneFilter.Items.Add(string.IsNullOrEmpty(zn) ? ("分区 " + (i + 1)) : ("分区 " + (i + 1) + " · " + zn));
            }
            _cbZoneFilter.SelectedIndex = (prev >= 0 && prev < _cbZoneFilter.Items.Count) ? prev : 0;
            _updatingFilter = false;
        }

        private bool FilterRow(object obj)
        {
            var r = obj as ChannelRowVM;
            if (r == null) return false;
            int zf = _cbZoneFilter != null ? _cbZoneFilter.SelectedIndex : 0;
            if (zf == 1 && r.Zone != 0) return false;
            if (zf >= 2 && r.Zone != (zf - 1)) return false;

            string q = (_txtSearch != null ? (_txtSearch.Text ?? "") : "").Trim();
            if (q.Length > 0)
            {
                bool hit = (r.Name != null && r.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                        || (r.RxText != null && r.RxText.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                        || (r.RxToneVal != null && r.RxToneVal.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                        || (r.TxToneVal != null && r.TxToneVal.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                        || r.Number.ToString().IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                if (!hit) return false;
            }
            return true;
        }

        private void RefreshFilter() { _view.Refresh(); UpdateSelectionUi(); }

        private void UpdateSelectionUi()
        {
            int shown = 0; foreach (var _ in _view) shown++;
            int sel = _grid.SelectedItems.Count;
            _lblStats.Text = sel > 0
                ? string.Format("显示 {0}/{1} · 已选 {2}", shown, Rows.Count, sel)
                : string.Format("共 {0} 个信道", Rows.Count);
            if (sel >= 2)
            {
                _lblBatchTitle.Text = string.Format("批量设置已选 {0} 条：", sel);
                _batchBar.Visibility = Visibility.Visible;
            }
            else if (sel == 0 && _batchBar.Visibility == Visibility.Visible)
                _lblBatchTitle.Text = "批量设置（请多选行）：";
        }

        private void ToggleBatchBar()
        {
            _batchBar.Visibility = _batchBar.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            int sel = _grid.SelectedItems.Count;
            _lblBatchTitle.Text = sel > 0 ? string.Format("批量设置已选 {0} 条：", sel) : "批量设置（按住 Ctrl/Shift 多选）：";
        }

        private void CopyTxToneToRxSelected()
        {
            var sel = _grid.SelectedItems.Cast<ChannelRowVM>().ToList();
            if (sel.Count == 0) { MessageBox.Show("请先选择要同步亚音的信道行！", "提示"); return; }
            foreach (var r in sel) r.SetRxToneDirect(r.TxMode, r.TxIdx);
        }

        private void ApplyBatchEdit()
        {
            var sel = _grid.SelectedItems.Cast<ChannelRowVM>().ToList();
            if (sel.Count == 0) { MessageBox.Show("请先在表格中选择要批量修改的信道行（Ctrl/Shift 多选或 Ctrl+A 全选）", "提示"); return; }
            foreach (var r in sel)
            {
                if (_cbBatchZone.SelectedIndex > 0) r.Zone = _cbBatchZone.SelectedIndex - 1;
                if (_cbBatchPwr.SelectedIndex > 0) r.PowerText = ChannelRowVM.PwrOptions[_cbBatchPwr.SelectedIndex - 1];
                if (_cbBatchMod.SelectedIndex > 0) r.ModText = ChannelRowVM.ModOptions[_cbBatchMod.SelectedIndex - 1];
                if (_cbBatchNoTx.SelectedIndex == 1) r.NoTx = false;
                else if (_cbBatchNoTx.SelectedIndex == 2) r.NoTx = true;
                if (_cbBatchRxType.SelectedIndex > 0)
                {
                    SubToneMode m = (SubToneMode)(_cbBatchRxType.SelectedIndex - 1);
                    r.SetRxToneDirect(m, Math.Max(0, _cbBatchRxVal.SelectedIndex));
                }
                if (_cbBatchTxType.SelectedIndex > 0)
                {
                    SubToneMode m = (SubToneMode)(_cbBatchTxType.SelectedIndex - 1);
                    r.SetTxToneDirect(m, Math.Max(0, _cbBatchTxVal.SelectedIndex));
                }
            }
            RefreshFilter();
            UpdateZoneBadges();
        }

        private void AddChannel()
        {
            if (Rows.Count >= 1000) { MessageBox.Show("手台最多支持 1000 个外置信道。", "已达上限"); return; }
            ushort nextNum = (ushort)(Rows.Count == 0 ? 1 : Rows.Max(x => x.Number) + 1);
            int curZone = _cbZoneFilter.SelectedIndex >= 2 ? (_cbZoneFilter.SelectedIndex - 1) : 0;
            var item = new ChannelRowVM { Number = nextNum, Name = "新信道 " + nextNum, RxText = "438.50000", Zone = curZone };
            Rows.Add(item);
            _grid.SelectedItem = item;
            _grid.ScrollIntoView(item);
            UpdateSelectionUi();
        }

        private void DuplicateSelected()
        {
            var sel = _grid.SelectedItems.Cast<ChannelRowVM>().ToList();
            if (sel.Count == 0) return;
            ushort nextNum = (ushort)(Rows.Count == 0 ? 1 : Rows.Max(x => x.Number) + 1);
            ChannelRowVM lastAdded = null;
            foreach (var src in sel)
            {
                if (Rows.Count >= 1000) break;
                int insertAt = Rows.IndexOf(src) + 1;
                lastAdded = src.Clone(nextNum++);
                Rows.Insert(Math.Min(Rows.Count, insertAt), lastAdded);
            }
            if (lastAdded != null) { _grid.SelectedItem = lastAdded; _grid.ScrollIntoView(lastAdded); }
            UpdateSelectionUi();
        }

        private void MoveSelected(int delta)
        {
            if (_grid.SelectedItems.Count != 1) return;
            var item = _grid.SelectedItem as ChannelRowVM;
            if (item == null) return;
            int idx = Rows.IndexOf(item);
            int target = idx + delta;
            if (target < 0 || target >= Rows.Count) return;
            Rows.Move(idx, target);
            _grid.SelectedItem = item;
            _grid.ScrollIntoView(item);
        }

        private void RenumberAll()
        {
            for (int i = 0; i < Rows.Count; i++) Rows[i].Number = (ushort)(i + 1);
            UpdateSelectionUi();
        }

        private void DeleteSelected()
        {
            var sel = _grid.SelectedItems.Cast<ChannelRowVM>().ToList();
            if (sel.Count == 0) return;
            if (sel.Count >= 10 && MessageBox.Show("确定删除选中的 " + sel.Count + " 个信道吗？", "批量删除确认", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            foreach (var r in sel) Rows.Remove(r);
            UpdateSelectionUi();
        }

        private void OnGridKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete && !(Keyboard.FocusedElement is TextBox)) { DeleteSelected(); e.Handled = true; }
            else if (e.Key == Key.D && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control) { DuplicateSelected(); e.Handled = true; }
        }

        private void UpdateZoneBadges()
        {
            int[] counts = new int[16];
            foreach (var r in Rows) if (r.Zone >= 0 && r.Zone <= 15) counts[r.Zone]++;
            for (int i = 0; i < 15; i++) _zoneCountBadges[i].Text = counts[i + 1] + " 信道";
        }

        public void LoadData(List<ChannelEntry> channels, string[] zones)
        {
            Rows.Clear();
            if (channels != null) foreach (var c in channels) Rows.Add(ChannelRowVM.FromEntry(c));
            if (zones != null) for (int i = 0; i < 15 && i < zones.Length; i++) _zoneInputs[i].Text = zones[i] ?? "";
            RebuildZoneFilterDropdown();
            UpdateZoneBadges();
            RefreshFilter();
        }

        public Tuple<List<ChannelEntry>, string[]> ExportData()
        {
            _grid.CommitEdit(DataGridEditingUnit.Cell, true);
            _grid.CommitEdit(DataGridEditingUnit.Row, true);
            var list = new List<ChannelEntry>(Rows.Count);
            for (int i = 0; i < Rows.Count; i++) list.Add(Rows[i].ToEntry(i + 1));
            var zones = new string[15];
            for (int i = 0; i < 15; i++) zones[i] = _zoneInputs[i].Text ?? "";
            return Tuple.Create(list, zones);
        }
    }
}
