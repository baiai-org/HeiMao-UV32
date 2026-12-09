using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace HeiMaoUV32Tool
{
    public sealed class MainWindow : Window
    {
        private readonly WpfNavItem[] _navItems = new WpfNavItem[6];
        private readonly UIElement[] _pages = new UIElement[6];
        private readonly TextBlock _lblPageTitle, _lblPageSub;
        private readonly Ellipse _sideDot;
        private readonly TextBlock _lblSideDev, _lblSideSub;
        private readonly ComboBox _cbPort;
        private readonly Button _btnConnect;

        // Bottom slim bar + collapsible log drawer
        private readonly CheckBox _tgMonitor;
        private readonly TextBlock _lblTelemetry, _lblLastStatus;
        private readonly ProgressBar _prog;
        private readonly Border _logDrawer;
        private readonly TextBox _txtLog;
        private readonly Button _btnLogToggle;
        private readonly DispatcherTimer _tmrPoll;
        private RadioProtocol _monLink;
        private bool _busy;

        // Page 1 metrics
        private TextBlock _mVer, _mFlash, _mBoot, _mChRog;

        // Page 2
        private ChannelPage _chPage;

        // Page 3 (Dual 6-band EQ)
        private WpfEqCard _eqRx, _eqTx;

        // Page 4 (Params & Keys — unified 72-byte config)
        private RadioConfig _cfg = new RadioConfig();
        private ComboBox _cbTxPwr, _cbTxMode, _cbStep, _cbSql, _cbSqAlgo, _cbDemod, _cbTot, _cbScram, _cbScanMode, _cbScanGrp;
        private ComboBox _cbVox, _cbMic, _cbAudGain, _cbTheme, _cbBl, _cbTz, _cbKnob, _cbAprsIv, _cbAprsReg;
        private CheckBox _tgWideRx, _tgAmFix, _tgBusy, _tgTail, _tgBurst, _tgDual, _tgFmW, _tgCid, _tgBt, _tgGps, _tgSaver;
        private Slider _slBri;
        private TextBlock _lblBriVal, _lblRogerLinkVal;
        private TextBox _txtMdc, _txtAprsCall, _txtAprsSsid;
        private ComboBox[] _cbKeys = new ComboBox[15];

        // Page 5 (Boot screen & custom real-PCM / notes boot audio)
        private WpfSegmented _segBootMode, _segBootAudMode;
        private UIElement _pnlBootPic, _pnlBootText, _pnlBootAudPcm, _pnlBootAudNotes;
        private CheckBox _tgBootBanner;
        private TextBox _txtBootL1, _txtBootL2, _txtJingleNotes;
        private ComboBox _cbJinglePreset;
        private Image _imgBoot;
        private WpfWaveformTrimmer _bootTrimmer;
        private TextBlock _lblBootAudInfo;
        private float[] _bootRawAudio;
        private string _bootAudioName = "";
        private byte[] _bootHmbaBlob;
        private byte[] _curBootBlob;
        private System.Drawing.Bitmap _customRawImg;

        // Page 6 (Roger Beep Studio)
        private ComboBox _cbRogerLib;
        private TextBlock _lblRogerDesc, _lblAudioInfo;
        private WpfSegmented _segCustomRoger;
        private UIElement _pnlRogAudio, _pnlRogNotes;
        private WpfWaveformTrimmer _trimmer;
        private CheckBox _tgSnapNotes;
        private TextBox _txtCustomNotes;
        private float[] _loadedRawAudio;
        private string _loadedAudioName = "";
        private byte[] _convertedHmr3;

        private static readonly string[] PageTitles = {
            "概览与刷机", "信道与中文分区", "双向 6 段均衡器 (EQ)", "整机参数与 15 键自定义", "开机画面与开机音", "发射尾音工作室"
        };
        private static readonly string[] PageSubs = {
            "一键免按键刷入 HeiMao-UV32 v1.7.2 固件、中文字库、超清黑猫图与整机无损备份",
            "收发亚音全选项分离（模拟/数字N/数字I 零手填）· 支持 1–1000 中文信道搜索、分区筛选与批量设置",
            "已移除冲突的「音色风格」，底层锁定纯净基准，手台听感与发话音色 100% 由 EQ 掌控",
            "射频、音频、显示、APRS 与 15 键短/长按同包统一读写，连接后自动同步手台真实值",
            "HMP2 原生 240×320 超清黑猫图 / 纯全屏呼号 + 16 kHz IMA-ADPCM 广播级真人原声开机音（最长 4.5s）",
            "12 套经典厂商尾音手台直切 + 防混叠防破音稳态双音 / MIDI 尾音槽 (0x1A7000)"
        };
        private static readonly string[] KeySlotLabels = {
            "P1 短按", "P1 长按", "P2 短按", "P2 长按",
            "上侧 SK1 短按", "上侧 SK1 长按", "下侧 SK2 短按", "下侧 SK2 长按",
            "返回键 短按", "返回键 长按", "* 键短按", "* 键长按",
            "# 键短按", "# 键长按", "OK 键长按"
        };
        private static readonly string[] KeyActLabels = {
            "关闭 (无功能)", "频/信切换 (VFO/CH)", "A/B 段切换", "监听 (Monitor)", "FM 收音机", "切换发射功率",
            "切换步进", "开始/停止扫描", "双频守候", "倒频 (REV)", "锁定键盘", "频差设置",
            "切换分区", "实用工具箱", "信道管理", "实时频谱仪", "一键测频", "自定义扫频",
            "APRS 位置", "CW 发报机", "SSTV 慢扫", "POCSAG 寻呼", "精密 S 表", "GPS 定位"
        };

        public MainWindow()
        {
            Title = "HeiMao-UV32 Studio  v1.7.2";
            Width = 1360; Height = 820;
            MinWidth = 1140; MinHeight = 700;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = WpfTheme.BrCanvas;
            FontFamily = WpfTheme.UiFont;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            try
            {
                byte[] icoBytes = RadioProtocol.GetEmbeddedResource("heimao.ico");
                if (icoBytes != null && icoBytes.Length > 0)
                {
                    var ms = new MemoryStream(icoBytes);
                    Icon = BitmapFrame.Create(ms, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                }
            }
            catch { }

            _curBootBlob = RadioProtocol.GetEmbeddedResource("heimao-boot.bin");

            var shell = new Grid();
            shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(214) });
            shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // ==================== Left macOS Sidebar ====================
            var sideOuter = new Border
            {
                Background = WpfTheme.BrSidebar,
                BorderBrush = WpfTheme.BrBorder,
                BorderThickness = new Thickness(0, 0, 1, 0),
                Padding = new Thickness(14, 18, 14, 14)
            };
            var sideDock = new DockPanel();

            // Brand header
            var brand = new StackPanel { Margin = new Thickness(6, 0, 0, 18) };
            brand.Children.Add(new TextBlock { Text = "HeiMao-UV32", FontSize = 19, FontWeight = FontWeights.Bold, Foreground = WpfTheme.BrViolet });
            brand.Children.Add(new TextBlock { Text = "Open Firmware Studio · v1.7.2", FontSize = 11.5, Foreground = WpfTheme.BrSub, Margin = new Thickness(0, 2, 0, 0) });
            DockPanel.SetDock(brand, Dock.Top);
            sideDock.Children.Add(brand);

            // Bottom Connected Device Card
            var devCard = new Border
            {
                Background = WpfTheme.BrCard,
                BorderBrush = WpfTheme.BrBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 10, 12, 10),
                Effect = WpfTheme.SoftCardShadow()
            };
            var devStack = new StackPanel();
            var dotRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _sideDot = new Ellipse { Width = 9, Height = 9, Fill = new SolidColorBrush(Color.FromRgb(180, 180, 192)), Margin = new Thickness(0, 0, 7, 0) };
            _lblSideDev = new TextBlock { Text = "未连接手台", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = WpfTheme.BrText };
            dotRow.Children.Add(_sideDot); dotRow.Children.Add(_lblSideDev);
            _lblSideSub = new TextBlock { Text = "点击右上角「连接并同步」", FontSize = 11, Foreground = WpfTheme.BrSub, Margin = new Thickness(0, 4, 0, 0), TextWrapping = TextWrapping.Wrap };
            devStack.Children.Add(dotRow); devStack.Children.Add(_lblSideSub);
            devCard.Child = devStack;
            DockPanel.SetDock(devCard, Dock.Bottom);
            sideDock.Children.Add(devCard);

            // 6 Navigation Items
            var navStack = new StackPanel();
            string[] navIcons = { "bolt", "radio", "eq", "sliders", "screen", "wave" };
            string[] navNames = { "概览与刷机", "信道与分区", "双向 6 段 EQ", "参数与按键", "开机图与开机音", "发射尾音库" };
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                var ni = new WpfNavItem(navIcons[i], navNames[i]);
                ni.Clicked += (s, e) => SwitchPage(idx);
                _navItems[i] = ni;
                navStack.Children.Add(ni);
            }
            sideDock.Children.Add(navStack);
            sideOuter.Child = sideDock;
            Grid.SetColumn(sideOuter, 0);
            shell.Children.Add(sideOuter);

            // ==================== Right Content Area ====================
            var rightGrid = new Grid();
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Top Header
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Page Host
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Collapsible Log Drawer
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 36px Slim Status Bar

            // Top Header Bar
            var topBar = new DockPanel { Margin = new Thickness(22, 14, 22, 10) };
            var connRight = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            connRight.Children.Add(new TextBlock { Text = "写频线", FontSize = 12, Foreground = WpfTheme.BrSub, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            _cbPort = new ComboBox { Style = (Style)Application.Current.Resources["AppleComboBox"], Width = 225, Margin = new Thickness(0, 0, 6, 0) };
            var btnRef = WpfTheme.MakeBtn("", "BtnSoft", (s, e) => RefreshPorts(), "refresh", new Thickness(0, 0, 8, 0));
            btnRef.Padding = new Thickness(8, 6, 8, 6); btnRef.ToolTip = "刷新串口列表";
            _btnConnect = WpfTheme.MakeBtn("连接并同步", "BtnBlue", (s, e) => RunTask("连接并同步手台", DoConnectAndSync));
            _btnConnect.Padding = new Thickness(16, 7, 16, 7);
            connRight.Children.Add(_cbPort); connRight.Children.Add(btnRef); connRight.Children.Add(_btnConnect);
            DockPanel.SetDock(connRight, Dock.Right);

            var titleStack = new StackPanel();
            _lblPageTitle = new TextBlock { Text = PageTitles[0], FontSize = 19, FontWeight = FontWeights.Bold, Foreground = WpfTheme.BrText };
            _lblPageSub = new TextBlock { Text = PageSubs[0], FontSize = 11.5, Foreground = WpfTheme.BrSub, Margin = new Thickness(0, 2, 0, 0) };
            titleStack.Children.Add(_lblPageTitle); titleStack.Children.Add(_lblPageSub);
            topBar.Children.Add(connRight);
            topBar.Children.Add(titleStack);
            Grid.SetRow(topBar, 0);
            rightGrid.Children.Add(topBar);

            // Pages Host
            var pageHost = new Grid { Margin = new Thickness(22, 2, 22, 12) };
            _pages[0] = BuildPageOverviewAndFlash();
            _pages[1] = BuildPageChannels();
            _pages[2] = BuildPageEq();
            _pages[3] = BuildPageParamsAndKeys();
            _pages[4] = BuildPageBoot();
            _pages[5] = BuildPageRoger();
            foreach (var pg in _pages) { pg.Visibility = Visibility.Collapsed; pageHost.Children.Add(pg); }
            Grid.SetRow(pageHost, 1);
            rightGrid.Children.Add(pageHost);

            // Collapsible Log Drawer (Hidden by default -> clean, spacious Apple UX!)
            _logDrawer = new Border
            {
                Background = WpfTheme.BrGlass,
                BorderBrush = WpfTheme.BrBorder,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Height = 128,
                Padding = new Thickness(14, 8, 14, 8),
                Visibility = Visibility.Collapsed
            };
            var logDock = new DockPanel();
            var logBtns = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(10, 0, 0, 0) };
            var bClr = WpfTheme.MakeBtn("清空", "BtnSoft", (s, e) => _txtLog.Clear(), null, new Thickness(0, 0, 0, 6));
            bClr.Padding = new Thickness(10, 4, 10, 4); bClr.FontSize = 11;
            var bCpy = WpfTheme.MakeBtn("复制", "BtnSoft", (s, e) => { if (!string.IsNullOrEmpty(_txtLog.Text)) Clipboard.SetText(_txtLog.Text); });
            bCpy.Padding = new Thickness(10, 4, 10, 4); bCpy.FontSize = 11;
            logBtns.Children.Add(bClr); logBtns.Children.Add(bCpy);
            DockPanel.SetDock(logBtns, Dock.Right);
            _txtLog = new TextBox
            {
                IsReadOnly = true,
                AcceptsReturn = true,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = new SolidColorBrush(Color.FromRgb(152, 240, 184)),
                FontFamily = WpfTheme.MonoFont,
                FontSize = 11.5
            };
            logDock.Children.Add(logBtns);
            logDock.Children.Add(_txtLog);
            _logDrawer.Child = logDock;
            Grid.SetRow(_logDrawer, 2);
            rightGrid.Children.Add(_logDrawer);

            // Slim 36px Apple Status Bar
            var botBar = new Border
            {
                Background = WpfTheme.BrCard,
                BorderBrush = WpfTheme.BrBorder,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Height = 36,
                Padding = new Thickness(18, 0, 18, 0)
            };
            var botDock = new DockPanel();
            _tgMonitor = new CheckBox { Style = (Style)Application.Current.Resources["AppleToggle"], Content = "实时监控", Margin = new Thickness(0, 0, 14, 0) };
            _tgMonitor.Checked += (s, e) => _tmrPoll.Start();
            _tgMonitor.Unchecked += (s, e) => { _tmrPoll.Stop(); CloseMonitorLink(); _lblTelemetry.Text = "待机"; _lblTelemetry.Foreground = WpfTheme.BrSub; };
            DockPanel.SetDock(_tgMonitor, Dock.Left);

            _lblTelemetry = new TextBlock { Text = "待机", FontFamily = WpfTheme.MonoFont, FontSize = 11.5, Foreground = WpfTheme.BrSub, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(_lblTelemetry, Dock.Left);

            _btnLogToggle = WpfTheme.MakeBtn("展开日志", "BtnSoft", (s, e) =>
            {
                bool show = _logDrawer.Visibility != Visibility.Visible;
                _logDrawer.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                _btnLogToggle.Content = show ? "收起日志" : "展开日志";
            });
            _btnLogToggle.Padding = new Thickness(10, 3, 10, 3); _btnLogToggle.FontSize = 11; _btnLogToggle.Height = 24;
            DockPanel.SetDock(_btnLogToggle, Dock.Right);

            _prog = new ProgressBar { Width = 130, Height = 6, Maximum = 100, Foreground = WpfTheme.BrBlue, Background = WpfTheme.BrPill, BorderThickness = new Thickness(0), Margin = new Thickness(10, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };
            DockPanel.SetDock(_prog, Dock.Right);

            _lblLastStatus = new TextBlock { Text = "就绪 · 内置 HeiMao-UV32 v1.7.2 固件、中文字库与超清黑猫图", FontSize = 11.5, Foreground = WpfTheme.BrSub, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(12, 0, 10, 0), TextTrimming = TextTrimming.CharacterEllipsis };

            botDock.Children.Add(_tgMonitor);
            botDock.Children.Add(_lblTelemetry);
            botDock.Children.Add(_btnLogToggle);
            botDock.Children.Add(_prog);
            botDock.Children.Add(_lblLastStatus);
            botBar.Child = botDock;
            Grid.SetRow(botBar, 3);
            rightGrid.Children.Add(botBar);

            Grid.SetColumn(rightGrid, 1);
            shell.Children.Add(rightGrid);
            Content = shell;

            _tmrPoll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1100) };
            _tmrPoll.Tick += OnPollTimer;

            RefreshPorts();
            LoadConfigToUi(_cfg);
            UpdateBootPreview();
            SwitchPage(0);
            LogMsg("HeiMao-UV32 Studio v1.7.2 (中继发射防断续 · 中继接收不丢开头/不漏话 · 省电/双守/亚音深度优化) 已启动。");
        }

        private void SwitchPage(int idx)
        {
            for (int i = 0; i < 6; i++)
            {
                _navItems[i].Selected = (i == idx);
                _pages[i].Visibility = (i == idx) ? Visibility.Visible : Visibility.Collapsed;
            }
            _lblPageTitle.Text = PageTitles[idx];
            _lblPageSub.Text = PageSubs[idx];
        }

        // ==================== PAGE 0: 概览与刷机 ====================
        private UIElement BuildPageOverviewAndFlash()
        {
            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Top 4 crisp metric cards
            var mGrid = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            for (int i = 0; i < 4; i++) mGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            mGrid.Children.Add(MakeMetricTile("当前手台固件", "未连接", WpfTheme.BrViolet, out _mVer, 0));
            mGrid.Children.Add(MakeMetricTile("SPI Flash 与中文字库", "等待同步", WpfTheme.BrBlue, out _mFlash, 1));
            mGrid.Children.Add(MakeMetricTile("当前开机画面", "等待同步", WpfTheme.BrCyan, out _mBoot, 2));
            mGrid.Children.Add(MakeMetricTile("外置信道与尾音槽", "等待同步", WpfTheme.BrGreen, out _mChRog, 3));
            Grid.SetRow(mGrid, 0);
            root.Children.Add(mGrid);

            // Bottom 2 balanced cards (Flash | Backup)
            var bGrid = new Grid();
            bGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.22, GridUnitType.Star) });
            bGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.78, GridUnitType.Star) });

            int fwLen = (RadioProtocol.GetEmbeddedResource("HeiMao-UV32.bin") ?? new byte[0]).Length;
            int hzLen = (RadioProtocol.GetEmbeddedResource("wavex-hz-font.bin") ?? new byte[0]).Length;
            int picLen = (RadioProtocol.GetEmbeddedResource("heimao-boot.bin") ?? new byte[0]).Length;

            var fStack = new StackPanel();
            var btnAll = WpfTheme.MakeBtn("一键工厂全量刷机（清空所有数据 + 刷入 v1.7.2 固件/字库/黑猫图）", "BtnViolet", (s, e) =>
            {
                if (MessageBox.Show(
                    "「一键工厂全量刷机」将彻底清空手台所有历史数据：\n" +
                    "• 清除全部外置信道与 15 个中文分区\n" +
                    "• 清除历史参数、频差、15 键自定义、自定义开机音与尾音\n" +
                    "• 恢复 v1.7.2 全新出厂默认值（2.5kHz步进 / 双守开 / 收发人声EQ / 省电关）\n" +
                    "• 全新写入 v1.7.2 固件 + GB2312 字库 + HMP2 超清黑猫图\n\n" +
                    "（不会破坏出厂射频校准；若需保留信道请先点右侧导出备份，或使用「仅刷内置固件」无损升级）\n\n确定要执行工厂全新刷机吗？",
                    "工厂全新刷机确认", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                    RunTask("一键工厂全量刷机", DoFlashAll);
            }, "bolt");
            btnAll.Height = 46; btnAll.FontSize = 14; btnAll.Margin = new Thickness(0, 2, 0, 12);
            fStack.Children.Add(btnAll);

            var subBtns = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            for (int i = 0; i < 3; i++) subBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var bFw = WpfTheme.MakeBtn("仅刷内置 v1.7.2 固件", "BtnBlue", (s, e) => RunTask("刷入内置固件", () => DoFlashFw(RadioProtocol.GetEmbeddedResource("HeiMao-UV32.bin"))), null, new Thickness(0, 0, 6, 0));
            bFw.Height = 36;
            var bExt = WpfTheme.MakeBtn("刷入外部 .bin...", "BtnSoft", (s, e) => { var ofd = new OpenFileDialog { Filter = "UV-32 固件 (*.bin)|*.bin" }; if (ofd.ShowDialog() == true) RunTask("刷入外部固件", () => DoFlashFw(File.ReadAllBytes(ofd.FileName))); }, null, new Thickness(3, 0, 3, 0));
            bExt.Height = 36;
            var bHz = WpfTheme.MakeBtn("仅补刷中文字库", "BtnSoft", (s, e) => RunTask("写入中文字库", DoFlashFontOnly), null, new Thickness(6, 0, 0, 0));
            bHz.Height = 36;
            Grid.SetColumn(bFw, 0); Grid.SetColumn(bExt, 1); Grid.SetColumn(bHz, 2);
            subBtns.Children.Add(bFw); subBtns.Children.Add(bExt); subBtns.Children.Add(bHz);
            fStack.Children.Add(subBtns);

            var infoBox = new Border { Background = new SolidColorBrush(Color.FromRgb(247, 247, 252)), CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 11, 14, 11) };
            infoBox.Child = new TextBlock
            {
                FontSize = 12,
                Foreground = WpfTheme.BrSub,
                LineHeight = 22,
                TextWrapping = TextWrapping.Wrap,
                Text = string.Format(
                    "• 免按键软进刷机：已运行 HeiMao / WaveX 固件时自动重启进入 Bootloader，全程无需按手台键。\n" +
                    "• 原厂固件首次刷入：点击上方按钮后，关闭手台再重新开机即可自动捕获并刷入。\n" +
                    "• 内置最新资源：HeiMao-UV32 v1.7.2 ({0:N0} B) · GB2312 字库 ({1:N0} B) · HMP2 超清黑猫图 ({2:N0} B)", fwLen, hzLen, picLen)
            };
            fStack.Children.Add(infoBox);

            var cFlash = WpfTheme.Card("固件刷写中心", fStack, new Thickness(0, 0, 8, 0));
            Grid.SetColumn(cFlash, 0);

            var bkStack = new StackPanel();
            var btnExp = WpfTheme.MakeBtn("导出整机无损备份 (.hmbackup)", "BtnGreen", (s, e) =>
            {
                var sfd = new SaveFileDialog { Filter = "HeiMao 整机备份 (*.hmbackup)|*.hmbackup", FileName = "HeiMao-UV32-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".hmbackup" };
                if (sfd.ShowDialog() == true) RunTask("导出整机备份", () => DoFullBackup(sfd.FileName));
            });
            btnExp.Height = 42; btnExp.Margin = new Thickness(0, 2, 0, 10);
            var btnImp = WpfTheme.MakeBtn("从备份文件一键还原 (.hmbackup)", "BtnOrange", (s, e) =>
            {
                var ofd = new OpenFileDialog { Filter = "HeiMao 整机备份 (*.hmbackup)|*.hmbackup" };
                if (ofd.ShowDialog() == true) RunTask("还原整机备份", () => DoFullRestore(ofd.FileName));
            });
            btnImp.Height = 42; btnImp.Margin = new Thickness(0, 0, 0, 14);
            var bkTip = new Border { Background = new SolidColorBrush(Color.FromRgb(247, 247, 252)), CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 10, 12, 10) };
            bkTip.Child = new TextBlock
            {
                FontSize = 12,
                Foreground = WpfTheme.BrSub,
                LineHeight = 21,
                TextWrapping = TextWrapping.Wrap,
                Text = "单文件完整打包：\n• 1000 信道表与 15 个中文分区\n• 整机射频/系统/APRS 参数与 15 键映射\n• 双向 6 段 EQ 曲线、超清开机图与 3 声部尾音"
            };
            bkStack.Children.Add(btnExp); bkStack.Children.Add(btnImp); bkStack.Children.Add(bkTip);

            var cBak = WpfTheme.Card("整机备份与还原", bkStack, new Thickness(8, 0, 0, 0));
            Grid.SetColumn(cBak, 1);

            bGrid.Children.Add(cFlash); bGrid.Children.Add(cBak);
            Grid.SetRow(bGrid, 1);
            root.Children.Add(bGrid);
            return root;
        }

        private Border MakeMetricTile(string label, string initial, Brush accent, out TextBlock valBlock, int col)
        {
            var bd = new Border
            {
                Background = WpfTheme.BrCard,
                BorderBrush = WpfTheme.BrBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 11, 14, 11),
                Margin = new Thickness(col == 0 ? 0 : 6, 0, col == 3 ? 0 : 6, 0),
                Effect = WpfTheme.SoftCardShadow()
            };
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = label, FontSize = 11.5, Foreground = WpfTheme.BrSub });
            valBlock = new TextBlock { Text = initial, FontSize = 14.5, FontWeight = FontWeights.Bold, Foreground = accent, Margin = new Thickness(0, 4, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            sp.Children.Add(valBlock);
            bd.Child = sp;
            Grid.SetColumn(bd, col);
            return bd;
        }

        // ==================== PAGE 1: 信道与分区 ====================
        private UIElement BuildPageChannels()
        {
            _chPage = new ChannelPage();
            _chPage.RequestReadFromRadio += () => RunTask("读取信道与分区", DoReadChannels);
            _chPage.RequestWriteToRadio += () => RunTask("写入信道与分区", DoWriteChannels);
            _chPage.RequestImportCsv += DoImportCsv;
            _chPage.RequestExportCsv += DoExportCsv;
            return _chPage;
        }

        // ==================== PAGE 2: 双向 6 段 EQ ====================
        private UIElement BuildPageEq()
        {
            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var bar = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            var btns = new StackPanel { Orientation = Orientation.Horizontal };
            btns.Children.Add(WpfTheme.MakeBtn("从手台读取 EQ", "BtnBlue", (s, e) => RunTask("读取整机参数与 EQ", DoReadConfig), null, new Thickness(0, 0, 8, 0)));
            btns.Children.Add(WpfTheme.MakeBtn("应用并写入手台", "BtnGreen", (s, e) => { PullUiToConfig(); RunTask("写入双向 EQ 到手台", DoWriteConfig); }));
            DockPanel.SetDock(btns, Dock.Right);
            var tip = new Border { Background = new SolidColorBrush(Color.FromRgb(238, 245, 255)), CornerRadius = new CornerRadius(9), Padding = new Thickness(12, 7, 12, 7), Margin = new Thickness(0, 0, 12, 0) };
            tip.Child = new TextBlock { Text = "统一 5 档（标准 / 人声 / 高音 / 柔和 / 自定义）与手台菜单实时一致；高音档为 -8,-6,0,+4,+6,+6 dB，接收端强制保留 FM 去加重。", FontSize = 12, Foreground = WpfTheme.BrBlue, VerticalAlignment = VerticalAlignment.Center };
            bar.Children.Add(btns);
            bar.Children.Add(tip);
            Grid.SetRow(bar, 0);
            root.Children.Add(bar);

            var eqGrid = new Grid();
            eqGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            eqGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _eqRx = new WpfEqCard("接收 EQ · 6 段 ±12 dB", "同步手台菜单「接收EQ」· 调节外放听感清晰度与厚度", WpfTheme.CCyan, false) { Margin = new Thickness(0, 0, 8, 0) };
            _eqTx = new WpfEqCard("发射 EQ · 6 段 ±12 dB", "同步手台菜单「发射EQ」· 调节对方听到的发话音色", WpfTheme.COrange, true) { Margin = new Thickness(8, 0, 0, 0) };
            Grid.SetColumn(_eqRx, 0); Grid.SetColumn(_eqTx, 1);
            eqGrid.Children.Add(_eqRx); eqGrid.Children.Add(_eqTx);
            Grid.SetRow(eqGrid, 1);
            root.Children.Add(eqGrid);
            return root;
        }

        // ==================== PAGE 3: 整机参数与 15 键自定义 ====================
        private UIElement BuildPageParamsAndKeys()
        {
            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var bar = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            var seg = new WpfSegmented("射频 · 音频 · 系统 · APRS", "15 键短按 / 长按自定义") { Width = 380 };
            DockPanel.SetDock(seg, Dock.Left);

            var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var bDefKeys = WpfTheme.MakeBtn("恢复默认按键", "BtnSoft", (s, e) =>
            {
                byte[] def = { 1, 14, 2, 5, 4, 16, 3, 15, 13, 6, 9, 10, 7, 8, 13 };
                for (int i = 0; i < 15; i++) _cbKeys[i].SelectedIndex = def[i];
            }, null, new Thickness(0, 0, 10, 0));
            bDefKeys.Visibility = Visibility.Collapsed;
            btns.Children.Add(bDefKeys);
            btns.Children.Add(WpfTheme.MakeBtn("从手台读取全部", "BtnBlue", (s, e) => RunTask("读取整机参数与按键", DoReadConfig), null, new Thickness(0, 0, 8, 0)));
            btns.Children.Add(WpfTheme.MakeBtn("写入全部到手台", "BtnGreen", (s, e) => { PullUiToConfig(); RunTask("写入整机参数与按键", DoWriteConfig); }));
            DockPanel.SetDock(btns, Dock.Right);
            bar.Children.Add(seg); bar.Children.Add(btns);
            Grid.SetRow(bar, 0);
            root.Children.Add(bar);

            // Sub-view A: 3 Clean Balanced Cards
            var pGrid = new Grid();
            for (int i = 0; i < 3; i++) pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Card 1: RF & Scan
            var tRf = MakeFormGrid(12);
            _cbTxPwr = AddFormCombo(tRf, 0, "发射功率", "0.2W", "2W", "5W", "10W");
            _cbTxMode = AddFormCombo(tRf, 1, "发射频段", "18-660 全频", "宽频开放", "仅业余段", "禁止发射");
            _cbStep = AddFormCombo(tRf, 2, "步进频率", "0.5 kHz", "1 kHz", "2.5 kHz", "5 kHz", "6.25 kHz", "8.33 kHz", "10 kHz", "12.5 kHz", "25 kHz", "50 kHz", "100 kHz");
            _cbSql = AddFormCombo(tRf, 3, "静噪等级", "0 (常开)", "1", "2", "3", "4", "5", "6", "7", "8", "9");
            _cbSqAlgo = AddFormCombo(tRf, 4, "静噪算法", "经典纯RSSI", "原厂芯片(推荐)");
            _cbDemod = AddFormCombo(tRf, 5, "调制模式", "自动", "宽带 FM", "窄带 NFM", "AM 航空", "USB 单边带");
            _cbTot = AddFormCombo(tRf, 6, "发射限时", "3 分钟", "关闭", "30 秒", "1 分钟", "2 分钟", "5 分钟");
            _cbScanMode = AddFormCombo(tRf, 7, "扫描恢复", "CO (载波)", "TO (限时5秒)", "SE (遇台停)");
            _cbScanGrp = AddFormCombo(tRf, 8, "扫描分组", "全部", "业余", "GMRS", "航空", "其他");
            _tgWideRx = AddFormToggle(tRf, 9, "宽频接收 (18–1300 MHz)");
            _tgAmFix = AddFormToggle(tRf, 10, "AM Fix 航空自动增益");
            _tgBusy = AddFormToggle(tRf, 11, "遇忙禁发 (BCL)");
            var cRf = WpfTheme.Card("射频与扫描", tRf, new Thickness(0, 0, 7, 0));
            Grid.SetColumn(cRf, 0);

            // Card 2: Audio & Signaling (Clean: NO SoundStyle, NO duplicate Roger dropdown!)
            var tAu = MakeFormGrid(11);
            _cbMic = AddFormCombo(tAu, 0, "话筒增益", "1 级", "2 级", "3 级", "4 级", "5 级", "自动压扩");
            _cbAudGain = AddFormCombo(tAu, 1, "接收增益", "标准", "偏低", "高增益");
            _cbVox = AddFormCombo(tAu, 2, "声控 VOX", "关闭", "1 级", "2 级", "3 级", "4 级", "5 级");
            _cbScram = AddFormCombo(tAu, 3, "语音加密", "关闭", "1 档", "2 档", "3 档", "4 档", "5 档", "6 档", "7 档", "8 档", "9 档", "10 档");
            _txtMdc = AddFormText(tAu, 4, "MDC1200 ID", "1234", 4, true);
            _tgTail = AddFormToggle(tAu, 5, "发射尾音消除 (55Hz)");
            _tgBurst = AddFormToggle(tAu, 6, "1750 Hz 中继导频");
            _tgCid = AddFormToggle(tAu, 7, "MDC1200 来电显示");
            _tgDual = AddFormToggle(tAu, 8, "A/B 双频守候");
            _tgFmW = AddFormToggle(tAu, 9, "FM 收音机背景守候");

            // Quick link pill to Roger Beep Studio (keeps single source of truth!)
            var rogPill = new Border { Background = new SolidColorBrush(Color.FromRgb(245, 245, 252)), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6, 10, 6), VerticalAlignment = VerticalAlignment.Center };
            var rogDock = new DockPanel();
            var bGoRog = WpfTheme.MakeBtn("去调整 →", "BtnSoft", (s, e) => SwitchPage(5));
            bGoRog.Padding = new Thickness(8, 3, 8, 3); bGoRog.FontSize = 11;
            DockPanel.SetDock(bGoRog, Dock.Right);
            _lblRogerLinkVal = new TextBlock { Text = "当前尾音：经典双音", FontSize = 11.5, Foreground = WpfTheme.BrSub, VerticalAlignment = VerticalAlignment.Center };
            rogDock.Children.Add(bGoRog); rogDock.Children.Add(_lblRogerLinkVal);
            rogPill.Child = rogDock;
            Grid.SetRow(rogPill, 10); Grid.SetColumnSpan(rogPill, 2);
            tAu.Children.Add(rogPill);

            var cAu = WpfTheme.Card("音频与信令", tAu, new Thickness(7, 0, 7, 0));
            Grid.SetColumn(cAu, 1);

            // Card 3: Display, System & APRS
            var tSy = MakeFormGrid(12);
            _cbTheme = AddFormCombo(tSy, 0, "界面主题", "暗夜蓝", "宝峰经典", "战术军绿", "白昼护眼", "琥珀夜视", "自定义");
            _cbBl = AddFormCombo(tSy, 1, "背光时长", "30 秒", "60 秒", "常亮", "15 秒");

            // Brightness sleek horizontal slider
            var briLb = new TextBlock { Text = "屏幕亮度", FontSize = 12, Foreground = WpfTheme.BrSub, VerticalAlignment = VerticalAlignment.Center };
            var briDock = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
            _lblBriVal = new TextBlock { Text = "100%", FontFamily = WpfTheme.MonoFont, FontSize = 11.5, Width = 38, TextAlignment = TextAlignment.Right, Foreground = WpfTheme.BrBlue, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(_lblBriVal, Dock.Right);
            _slBri = new Slider { Minimum = 5, Maximum = 100, Value = 100, TickFrequency = 5, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center };
            _slBri.ValueChanged += (s, e) => _lblBriVal.Text = ((int)_slBri.Value) + "%";
            briDock.Children.Add(_lblBriVal); briDock.Children.Add(_slBri);
            Grid.SetRow(briLb, 2); Grid.SetColumn(briLb, 0);
            Grid.SetRow(briDock, 2); Grid.SetColumn(briDock, 1);
            tSy.Children.Add(briLb); tSy.Children.Add(briDock);

            _cbKnob = AddFormCombo(tSy, 3, "顶部旋钮", "切换信道", "切换分区");
            var tzList = new List<string>();
            for (int i = 0; i <= 26; i++) tzList.Add(string.Format("UTC{0}{1:00}", i < 12 ? "-" : "+", Math.Abs(i - 12)));
            tzList.AddRange(new[] { "NDT(-3:30)", "UTC+3:30", "UTC+4:30", "UTC+5:30", "UTC+9:30" });
            _cbTz = AddFormCombo(tSy, 4, "系统时区", tzList.ToArray());
            _tgBt = AddFormToggle(tSy, 5, "蓝牙模块电源");
            _tgGps = AddFormToggle(tSy, 6, "GPS 后台常开");
            _tgSaver = AddFormToggle(tSy, 7, "电池省电模式");
            _txtAprsCall = AddFormText(tSy, 8, "APRS 呼号", "", 6, true);
            _txtAprsSsid = AddFormText(tSy, 9, "APRS SSID", "7", 2, true);
            _cbAprsIv = AddFormCombo(tSy, 10, "信标间隔", "仅手动", "1 分钟", "2 分钟", "5 分钟", "10 分钟", "30 分钟");
            _cbAprsReg = AddFormCombo(tSy, 11, "地区频点", "北美 144.390", "欧洲 144.800", "澳洲 145.175", "新西兰 144.575", "中日 144.640", "巴西 145.570", "欧洲70cm 432.500");
            var cSy = WpfTheme.Card("显示 · 系统 · APRS", tSy, new Thickness(7, 0, 0, 0));
            Grid.SetColumn(cSy, 2);

            pGrid.Children.Add(cRf); pGrid.Children.Add(cAu); pGrid.Children.Add(cSy);

            // Sub-view B: 15 Keys Customization
            var kGrid = new Grid();
            kGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            kGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int r = 0; r < 8; r++) kGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            for (int i = 0; i < 15; i++)
            {
                var row = new DockPanel { Margin = new Thickness(12, 4, 20, 4), VerticalAlignment = VerticalAlignment.Center };
                var lb = new TextBlock { Text = KeySlotLabels[i], Width = 112, FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = WpfTheme.BrText, VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(lb, Dock.Left);
                var cb = new ComboBox { Style = (Style)Application.Current.Resources["AppleComboBox"] };
                foreach (var a in KeyActLabels) cb.Items.Add(a);
                cb.SelectedIndex = 0;
                _cbKeys[i] = cb;
                row.Children.Add(lb); row.Children.Add(cb);
                Grid.SetColumn(row, i / 8); Grid.SetRow(row, i % 8);
                kGrid.Children.Add(row);
            }
            var cKeys = WpfTheme.Card("全部 15 个可编程实体按键槽位（与手台第 5 类「按键」菜单完全同步）", kGrid);
            cKeys.Visibility = Visibility.Collapsed;

            seg.SelectedIndexChanged += (s, e) =>
            {
                bool isParams = seg.SelectedIndex == 0;
                pGrid.Visibility = isParams ? Visibility.Visible : Visibility.Collapsed;
                cKeys.Visibility = isParams ? Visibility.Collapsed : Visibility.Visible;
                bDefKeys.Visibility = isParams ? Visibility.Collapsed : Visibility.Visible;
            };

            var body = new Grid();
            body.Children.Add(pGrid); body.Children.Add(cKeys);
            Grid.SetRow(body, 1);
            root.Children.Add(body);
            return root;
        }

        private Grid MakeFormGrid(int rows)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(86) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int r = 0; r < rows; r++) g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            return g;
        }

        private ComboBox AddFormCombo(Grid g, int row, string label, params string[] items)
        {
            var lb = new TextBlock { Text = label, FontSize = 12, Foreground = WpfTheme.BrSub, VerticalAlignment = VerticalAlignment.Center };
            var cb = new ComboBox { Style = (Style)Application.Current.Resources["AppleComboBox"], Height = 28, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
            foreach (var it in items) cb.Items.Add(it);
            cb.SelectedIndex = 0;
            Grid.SetRow(lb, row); Grid.SetColumn(lb, 0);
            Grid.SetRow(cb, row); Grid.SetColumn(cb, 1);
            g.Children.Add(lb); g.Children.Add(cb);
            return cb;
        }

        private CheckBox AddFormToggle(Grid g, int row, string label)
        {
            var tg = new CheckBox { Style = (Style)Application.Current.Resources["AppleToggle"], Content = label, FontSize = 12 };
            Grid.SetRow(tg, row); Grid.SetColumn(tg, 0); Grid.SetColumnSpan(tg, 2);
            g.Children.Add(tg);
            return tg;
        }

        private TextBox AddFormText(Grid g, int row, string label, string defVal, int maxLen, bool mono)
        {
            var lb = new TextBlock { Text = label, FontSize = 12, Foreground = WpfTheme.BrSub, VerticalAlignment = VerticalAlignment.Center };
            var tb = new TextBox { Style = (Style)Application.Current.Resources["AppleTextBox"], Text = defVal, MaxLength = maxLen, Height = 28, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
            if (mono) tb.FontFamily = WpfTheme.MonoFont;
            Grid.SetRow(lb, row); Grid.SetColumn(lb, 0);
            Grid.SetRow(tb, row); Grid.SetColumn(tb, 1);
            g.Children.Add(lb); g.Children.Add(tb);
            return tb;
        }

        // ==================== PAGE 4: 开机画面与开机音 ====================
        private UIElement BuildPageBoot()
        {
            var root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(360) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left: UV-32 Realistic Screen Preview
            var bezel = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(22, 24, 34)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(58, 62, 82)),
                BorderThickness = new Thickness(3),
                CornerRadius = new CornerRadius(18),
                Padding = new Thickness(12),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _imgBoot = new Image { Width = 240, Height = 320, Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(_imgBoot, BitmapScalingMode.HighQuality);
            bezel.Child = _imgBoot;

            var prevStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            prevStack.Children.Add(bezel);
            prevStack.Children.Add(new TextBlock { Text = "UV-32 1:1 实机屏幕预览 (240 × 320)", FontSize = 11.5, Foreground = WpfTheme.BrSub, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) });
            var cPrev = WpfTheme.Card("实机屏幕预览", prevStack, new Thickness(0, 0, 8, 0));
            Grid.SetColumn(cPrev, 0);
            root.Children.Add(cPrev);

            // Right: Top = Boot Screen Settings; Bottom = Dual-Mode Boot Audio (Real PCM WAV/MP3 | Pure Sine Notes)
            var rGrid = new Grid();
            rGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(0.95, GridUnitType.Star) });
            rGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.05, GridUnitType.Star) });

            var bootBody = new DockPanel();
            _segBootMode = new WpfSegmented("图片开机模式 (HMP2 240×320)", "纯全屏呼号文字") { Margin = new Thickness(0, 0, 0, 14) };
            _segBootMode.SelectedIndexChanged += (s, e) =>
            {
                bool isPic = _segBootMode.SelectedIndex == 0;
                _pnlBootPic.Visibility = isPic ? Visibility.Visible : Visibility.Collapsed;
                _pnlBootText.Visibility = isPic ? Visibility.Collapsed : Visibility.Visible;
                UpdateBootPreview();
            };
            DockPanel.SetDock(_segBootMode, Dock.Top);

            var btnWrBoot = WpfTheme.MakeBtn("写入当前开机画面到手台", "BtnViolet", (s, e) => RunTask("写入开机画面", DoWriteBootScreen));
            btnWrBoot.Height = 40; btnWrBoot.FontSize = 13.5;
            DockPanel.SetDock(btnWrBoot, Dock.Bottom);

            // Picture options
            var picPanel = new StackPanel();
            var picBtnRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            picBtnRow.Children.Add(WpfTheme.MakeBtn("选择本地图片...", "BtnBlue", (s, e) =>
            {
                var ofd = new OpenFileDialog { Filter = "图片 (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp" };
                if (ofd.ShowDialog() == true)
                {
                    if (_customRawImg != null) _customRawImg.Dispose();
                    using (var img = System.Drawing.Image.FromFile(ofd.FileName)) _customRawImg = new System.Drawing.Bitmap(img);
                    UpdateBootPreview();
                }
            }, "folder", new Thickness(0, 0, 10, 0)));
            picBtnRow.Children.Add(WpfTheme.MakeBtn("恢复黑猫默认图", "BtnSoft", (s, e) =>
            {
                if (_customRawImg != null) { _customRawImg.Dispose(); _customRawImg = null; }
                _curBootBlob = RadioProtocol.GetEmbeddedResource("heimao-boot.bin");
                UpdateBootPreview();
            }));
            picPanel.Children.Add(picBtnRow);
            _tgBootBanner = new CheckBox { Style = (Style)Application.Current.Resources["AppleToggle"], Content = "底部叠加 HeiMao-UV32 标识条", IsChecked = true, Margin = new Thickness(0, 0, 0, 12) };
            _tgBootBanner.Checked += (s, e) => { if (_customRawImg != null) UpdateBootPreview(); };
            _tgBootBanner.Unchecked += (s, e) => { if (_customRawImg != null) UpdateBootPreview(); };
            picPanel.Children.Add(_tgBootBanner);
            picPanel.Children.Add(new TextBlock { Text = "HMP2 极清无损 RLE 压缩：保持 240×320 原生满屏清晰度，仅占约 68 KB，写入快、开机秒亮屏。", FontSize = 12, Foreground = WpfTheme.BrSub, TextWrapping = TextWrapping.Wrap });
            _pnlBootPic = picPanel;

            // Full-screen text options
            var txtPanel = new StackPanel { Visibility = Visibility.Collapsed };
            txtPanel.Children.Add(new TextBlock { Text = "第 1 行 呼号（最多 11 字节）", FontSize = 12, Foreground = WpfTheme.BrSub, Margin = new Thickness(0, 0, 0, 5) });
            _txtBootL1 = new TextBox { Style = (Style)Application.Current.Resources["AppleTextBox"], Text = "BG0XXX", MaxLength = 11, Height = 32, FontFamily = WpfTheme.MonoFont, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) };
            _txtBootL1.TextChanged += (s, e) => { if (_segBootMode.SelectedIndex == 1) UpdateBootPreview(); };
            txtPanel.Children.Add(_txtBootL1);
            txtPanel.Children.Add(new TextBlock { Text = "第 2 行 欢迎语（支持中文 / 英文）", FontSize = 12, Foreground = WpfTheme.BrSub, Margin = new Thickness(0, 0, 0, 5) });
            _txtBootL2 = new TextBox { Style = (Style)Application.Current.Resources["AppleTextBox"], Text = "73 DE HEIMAO", MaxLength = 23, Height = 32, Margin = new Thickness(0, 0, 0, 10) };
            _txtBootL2.TextChanged += (s, e) => { if (_segBootMode.SelectedIndex == 1) UpdateBootPreview(); };
            txtPanel.Children.Add(_txtBootL2);
            txtPanel.Children.Add(new TextBlock { Text = "纯全屏极简文字显示，不叠加任何背景图或旧 Logo。", FontSize = 12, Foreground = WpfTheme.BrSub });
            _pnlBootText = txtPanel;

            var modeWrap = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            modeWrap.Children.Add(_pnlBootPic); modeWrap.Children.Add(_pnlBootText);
            bootBody.Children.Add(_segBootMode);
            bootBody.Children.Add(btnWrBoot);
            bootBody.Children.Add(modeWrap);
            var cBoot = WpfTheme.Card("开机画面设置", bootBody, new Thickness(8, 0, 0, 8));
            Grid.SetRow(cBoot, 0);

            // Boot Audio Card: Mode 0 = Custom Real-PCM WAV/MP3 (up to 4.5s); Mode 1 = Preset & Pure-Sine Notes
            var jRoot = new DockPanel();
            _segBootAudMode = new WpfSegmented("上传音频 (WAV / MP3 真人原声 · 最长 4.5s)", "预设与正弦音符编曲") { Margin = new Thickness(0, 0, 0, 10), Height = 32 };
            _segBootAudMode.SelectedIndexChanged += (s, e) =>
            {
                bool isPcm = _segBootAudMode.SelectedIndex == 0;
                _pnlBootAudPcm.Visibility = isPcm ? Visibility.Visible : Visibility.Collapsed;
                _pnlBootAudNotes.Visibility = isPcm ? Visibility.Collapsed : Visibility.Visible;
            };
            DockPanel.SetDock(_segBootAudMode, Dock.Top);

            // Sub-panel A: Real 8 kHz PCM Boot Audio Upload & Waveform Trimmer
            var pcmDock = new DockPanel();
            var pcmTop = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var pcmBtns = new StackPanel { Orientation = Orientation.Horizontal };
            pcmBtns.Children.Add(WpfTheme.MakeBtn("上传 WAV / MP3", "BtnViolet", (s, e) => DoLoadBootAudioFile(), "folder", new Thickness(0, 0, 8, 0)));
            pcmBtns.Children.Add(WpfTheme.MakeBtn("试听开机原声", "BtnSoft", (s, e) => { if (_bootHmbaBlob != null) AudioAndImage.PlayHmbaAsync(_bootHmbaBlob); }, "play", new Thickness(0, 0, 8, 0)));
            DockPanel.SetDock(pcmBtns, Dock.Left);
            var bWrPcm = WpfTheme.MakeBtn("写入真人开机音 (0x19C000)", "BtnGreen", (s, e) =>
            {
                if (_bootHmbaBlob == null) { MessageBox.Show("请先上传 WAV 或 MP3 音频文件！"); return; }
                RunTask("写入真人原声开机音", DoWriteBootAudioPcm);
            });
            DockPanel.SetDock(bWrPcm, Dock.Right);
            pcmTop.Children.Add(pcmBtns); pcmTop.Children.Add(bWrPcm);
            DockPanel.SetDock(pcmTop, Dock.Top);

            _lblBootAudInfo = new TextBlock
            {
                Text = "硬件原生对齐：16 kHz 4-bit IMA-ADPCM + Blackman-Sinc 抗混叠 + 连续 SPI 流式直驱 96 kHz PWM DAC，媲美手机外放！",
                FontSize = 11.5, Foreground = WpfTheme.BrSub, Margin = new Thickness(0, 6, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis
            };
            DockPanel.SetDock(_lblBootAudInfo, Dock.Bottom);

            _bootTrimmer = new WpfWaveformTrimmer
            {
                SampleRate = 16000.0,
                MaxSliceSec = 4.5,
                EmptyHint = "点击上方「上传 WAV / MP3」，拖动紫线截取 0.2s ~ 4.5s 广播级 16 kHz 开机原声",
                Height = 82
            };
            _bootTrimmer.RangeChanged += (s, e) => ReconvertBootAudioSlice();
            pcmDock.Children.Add(pcmTop); pcmDock.Children.Add(_lblBootAudInfo); pcmDock.Children.Add(_bootTrimmer);
            _pnlBootAudPcm = pcmDock;

            // Sub-panel B: Presets & Pure-Sine Notes
            var notesDock = new DockPanel { Visibility = Visibility.Collapsed };
            var jTop = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var jBtns = new StackPanel { Orientation = Orientation.Horizontal };
            jBtns.Children.Add(WpfTheme.MakeBtn("试听", "BtnSoft", (s, e) => AudioAndImage.PlayNotesAsync(AudioAndImage.ParseNotesText(_txtJingleNotes.Text, 16)), "play", new Thickness(8, 0, 6, 0)));
            jBtns.Children.Add(WpfTheme.MakeBtn("写入正弦开机音", "BtnGreen", (s, e) => RunTask("写入正弦开机音", DoWriteBootJingle)));
            DockPanel.SetDock(jBtns, Dock.Right);
            _cbJinglePreset = new ComboBox { Style = (Style)Application.Current.Resources["AppleComboBox"] };
            foreach (var jp in AudioAndImage.JinglePresets) _cbJinglePreset.Items.Add(jp.Item1);
            _cbJinglePreset.SelectedIndex = 0;
            _cbJinglePreset.SelectionChanged += (s, e) => { if (_cbJinglePreset.SelectedIndex >= 0) _txtJingleNotes.Text = AudioAndImage.JinglePresets[_cbJinglePreset.SelectedIndex].Item2; };
            jTop.Children.Add(jBtns); jTop.Children.Add(_cbJinglePreset);
            DockPanel.SetDock(jTop, Dock.Top);

            _txtJingleNotes = new TextBox
            {
                Style = (Style)Application.Current.Resources["AppleTextBox"],
                Text = AudioAndImage.JinglePresets[0].Item2,
                FontFamily = WpfTheme.MonoFont,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalContentAlignment = VerticalAlignment.Top,
                Padding = new Thickness(10, 8, 10, 8)
            };
            notesDock.Children.Add(jTop); notesDock.Children.Add(_txtJingleNotes);
            _pnlBootAudNotes = notesDock;

            var baWrap = new Grid();
            baWrap.Children.Add(_pnlBootAudPcm); baWrap.Children.Add(_pnlBootAudNotes);
            jRoot.Children.Add(_segBootAudMode); jRoot.Children.Add(baWrap);
            var cJin = WpfTheme.Card("自定义开机音（秒进主界面 · 真人原声 / 纯正弦和弦）", jRoot, new Thickness(8, 8, 0, 0));
            Grid.SetRow(cJin, 1);

            rGrid.Children.Add(cBoot); rGrid.Children.Add(cJin);
            Grid.SetColumn(rGrid, 1);
            root.Children.Add(rGrid);
            return root;
        }

        // ==================== PAGE 5: 发射尾音工作室 ====================
        private UIElement BuildPageRoger()
        {
            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Top Card: 16-option Classic Manufacturer Library
            var clStack = new StackPanel();
            var clRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var clBtns = new StackPanel { Orientation = Orientation.Horizontal };
            clBtns.Children.Add(WpfTheme.MakeBtn("电脑试听", "BtnSoft", (s, e) =>
            {
                var rp = _cbRogerLib.SelectedItem as RogerPreset;
                if (rp != null && rp.Notes.Length > 0) AudioAndImage.PlayNotesAsync(rp.Notes);
                else if (rp != null && rp.Id == 15 && _convertedHmr3 != null) AudioAndImage.PlayHmrAsync(_convertedHmr3);
            }, "play", new Thickness(10, 0, 8, 0)));
            clBtns.Children.Add(WpfTheme.MakeBtn("设为手台当前尾音", "BtnBlue", (s, e) =>
            {
                int id = _cbRogerLib.SelectedIndex;
                if (id < 0) return;
                _cfg.Roger = (byte)id;
                UpdateRogerLinkLabel();
                RunTask("切换手台尾音", () =>
                {
                    using (var rp = OpenRadio()) { rp.OpenLink(); var cur = rp.ReadConfig(); cur.Roger = (byte)id; rp.WriteConfig(cur); rp.QuitLink(); }
                    LogMsg("已切换手台发射尾音为：" + AudioAndImage.RogerPresets[id].Name);
                });
            }));
            DockPanel.SetDock(clBtns, Dock.Right);

            _cbRogerLib = new ComboBox { Style = (Style)Application.Current.Resources["AppleComboBox"], Height = 34 };
            foreach (var rp in AudioAndImage.RogerPresets) _cbRogerLib.Items.Add(rp);
            _cbRogerLib.SelectedIndex = 3;
            _cbRogerLib.SelectionChanged += (s, e) =>
            {
                var rp = _cbRogerLib.SelectedItem as RogerPreset;
                if (rp != null) _lblRogerDesc.Text = "说明：" + rp.Desc;
            };
            clRow.Children.Add(clBtns); clRow.Children.Add(_cbRogerLib);
            _lblRogerDesc = new TextBlock { Text = "说明：" + AudioAndImage.RogerPresets[3].Desc, FontSize = 12, Foreground = WpfTheme.BrSub };
            clStack.Children.Add(clRow); clStack.Children.Add(_lblRogerDesc);
            var cLib = WpfTheme.Card("12 套经典厂商尾音库（手台菜单「发射尾音」可直接切换）", clStack, new Thickness(0, 0, 0, 12));
            Grid.SetRow(cLib, 0);
            root.Children.Add(cLib);

            // Bottom Card: Custom 3-Voice Slot (0x1A7000)
            var custDock = new DockPanel();
            _segCustomRoger = new WpfSegmented("上传 WAV / MP3 或导入 MIDI（3 声部 166fps 追踪）", "纯净音符编曲（零失真）") { Margin = new Thickness(0, 0, 0, 12) };
            _segCustomRoger.SelectedIndexChanged += (s, e) =>
            {
                bool isAudio = _segCustomRoger.SelectedIndex == 0;
                _pnlRogAudio.Visibility = isAudio ? Visibility.Visible : Visibility.Collapsed;
                _pnlRogNotes.Visibility = isAudio ? Visibility.Collapsed : Visibility.Visible;
            };
            DockPanel.SetDock(_segCustomRoger, Dock.Top);

            var wrBar = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
            var btnWrRog = WpfTheme.MakeBtn("写入自定义尾音槽 (0x1A7000) 并激活", "BtnOrange", (s, e) =>
            {
                if (_segCustomRoger.SelectedIndex == 1)
                {
                    var notes = AudioAndImage.ParseNotesText(_txtCustomNotes.Text, 32);
                    if (notes.Length == 0) { MessageBox.Show("请填写有效音符（如 880:55, 1319:100）"); return; }
                    int nf, fms; _convertedHmr3 = AudioAndImage.NotesToHmr3(notes, out nf, out fms);
                }
                if (_convertedHmr3 == null) { MessageBox.Show("请先上传 WAV/MP3 或导入 .mid 文件！"); return; }
                RunTask("写入 3 声部自定义尾音", DoWriteCustomRoger);
            });
            btnWrRog.Height = 38; btnWrRog.Padding = new Thickness(20, 6, 20, 6);
            DockPanel.SetDock(btnWrRog, Dock.Right);
            _lblAudioInfo = new TextBlock { Text = "提示：BK4819 射频芯片无 PCM 发射总线（仅双正弦合成），推荐导入 .mid 旋律、音符或清晰电子音；真人原声请用「开机音」功能。", FontSize = 11.5, Foreground = WpfTheme.BrSub, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 14, 0) };
            wrBar.Children.Add(btnWrRog); wrBar.Children.Add(_lblAudioInfo);
            DockPanel.SetDock(wrBar, Dock.Bottom);

            // Audio / MIDI mode
            var audioStack = new StackPanel();
            var aBtnBar = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            var leftBtns = new StackPanel { Orientation = Orientation.Horizontal };
            leftBtns.Children.Add(WpfTheme.MakeBtn("上传 WAV / MP3", "BtnViolet", (s, e) => DoLoadAudioFile(), "folder", new Thickness(0, 0, 8, 0)));
            leftBtns.Children.Add(WpfTheme.MakeBtn("导入标准 MIDI (.mid)", "BtnBlue", (s, e) => DoLoadMidiFile(), "music", new Thickness(0, 0, 14, 0)));
            leftBtns.Children.Add(WpfTheme.MakeBtn("试听原音频", "BtnSoft", (s, e) => { if (_loadedRawAudio != null) AudioAndImage.PlayFloatSliceAsync(_loadedRawAudio, _trimmer.StartSec, _trimmer.EndSec); }, "play", new Thickness(0, 0, 8, 0)));
            leftBtns.Children.Add(WpfTheme.MakeBtn("试听电台 3 声部实效", "BtnGreen", (s, e) => { if (_convertedHmr3 != null) AudioAndImage.PlayHmrAsync(_convertedHmr3); }, "play"));
            DockPanel.SetDock(leftBtns, Dock.Left);

            _tgSnapNotes = new CheckBox { Style = (Style)Application.Current.Resources["AppleToggle"], Content = "音阶吸附 (音乐旋律推荐)", HorizontalAlignment = HorizontalAlignment.Right };
            _tgSnapNotes.Checked += (s, e) => ReconvertSelectedAudioSlice();
            _tgSnapNotes.Unchecked += (s, e) => ReconvertSelectedAudioSlice();
            DockPanel.SetDock(_tgSnapNotes, Dock.Right);
            aBtnBar.Children.Add(leftBtns); aBtnBar.Children.Add(_tgSnapNotes);

            _trimmer = new WpfWaveformTrimmer { Height = 104 };
            _trimmer.RangeChanged += (s, e) => ReconvertSelectedAudioSlice();
            audioStack.Children.Add(aBtnBar);
            audioStack.Children.Add(_trimmer);
            _pnlRogAudio = audioStack;

            // Pure notes mode
            var notesDock = new DockPanel { Visibility = Visibility.Collapsed };
            var nTop = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var bPlayN = WpfTheme.MakeBtn("试听纯净尾音", "BtnSoft", (s, e) => AudioAndImage.PlayNotesAsync(AudioAndImage.ParseNotesText(_txtCustomNotes.Text, 32)), "play");
            DockPanel.SetDock(bPlayN, Dock.Right);
            nTop.Children.Add(bPlayN);
            nTop.Children.Add(new TextBlock { Text = "格式：频率Hz:时长ms，逗号分隔（例：880:55, 1109:55, 1319:55, 1760:120）", FontSize = 12, Foreground = WpfTheme.BrSub, VerticalAlignment = VerticalAlignment.Center });
            DockPanel.SetDock(nTop, Dock.Top);
            _txtCustomNotes = new TextBox
            {
                Style = (Style)Application.Current.Resources["AppleTextBox"],
                Text = "880:55, 1109:55, 1319:55, 1760:120",
                FontFamily = WpfTheme.MonoFont,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalContentAlignment = VerticalAlignment.Top,
                Padding = new Thickness(10, 8, 10, 8)
            };
            notesDock.Children.Add(nTop); notesDock.Children.Add(_txtCustomNotes);
            _pnlRogNotes = notesDock;

            var cWrap = new Grid();
            cWrap.Children.Add(_pnlRogAudio); cWrap.Children.Add(_pnlRogNotes);
            custDock.Children.Add(_segCustomRoger);
            custDock.Children.Add(wrBar);
            custDock.Children.Add(cWrap);

            var cCustom = WpfTheme.Card("自定义 3 声部尾音槽 (0x1A7000)", custDock);
            Grid.SetRow(cCustom, 1);
            root.Children.Add(cCustom);
            return root;
        }

        // ==================== Serial, Task & Sync Engine ====================
        private void RefreshPorts()
        {
            var prev = _cbPort.SelectedItem as PortEntry;
            string prevPort = prev != null ? prev.Port : null;
            _cbPort.Items.Clear();
            var list = RadioProtocol.GetFriendlyPorts();
            foreach (var item in list) _cbPort.Items.Add(item);
            if (list.Count == 0) return;
            int pick = prevPort != null ? list.FindIndex(x => x.Port == prevPort) : -1;
            if (pick < 0) pick = list.FindIndex(x => x.IsUsbSerial);
            if (pick < 0) pick = list.Count - 1;
            _cbPort.SelectedIndex = pick;
        }

        private string SelectedPort()
        {
            PortEntry pe = null;
            if (Dispatcher.CheckAccess()) pe = _cbPort.SelectedItem as PortEntry;
            else Dispatcher.Invoke(new Action(() => pe = _cbPort.SelectedItem as PortEntry));
            if (pe == null) throw new InvalidOperationException("请先在右上角选择手台写频线的 COM 串口！");
            return pe.Port;
        }

        private RadioProtocol OpenRadio() { return new RadioProtocol(SelectedPort(), LogMsg); }

        private void LogMsg(string msg)
        {
            string line = string.Format("[{0:HH:mm:ss}] {1}\r\n", DateTime.Now, msg);
            Dispatcher.BeginInvoke(new Action(() =>
            {
                _txtLog.AppendText(line);
                _txtLog.ScrollToEnd();
                _lblLastStatus.Text = msg;
            }));
        }

        private void SetProgress(int cur, int total)
        {
            int pct = total > 0 ? Math.Max(0, Math.Min(100, cur * 100 / total)) : 0;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                _prog.Visibility = (pct > 0 && pct < 100) ? Visibility.Visible : Visibility.Collapsed;
                _prog.Value = pct;
            }));
        }

        private void CloseMonitorLink()
        {
            var lk = _monLink; _monLink = null;
            if (lk != null) { try { lk.QuitLink(); } catch { } try { lk.Dispose(); } catch { } }
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (_tmrPoll != null) _tmrPoll.Stop();
            CloseMonitorLink();
            base.OnClosing(e);
        }

        private void RunTask(string name, Action work)
        {
            if (_busy) { MessageBox.Show(this, "当前正在执行串口任务，请稍候...", "提示"); return; }
            _busy = true;
            bool wasPoll = _tmrPoll.IsEnabled;
            _tmrPoll.Stop();
            CloseMonitorLink();
            _btnConnect.IsEnabled = false;
            SetProgress(1, 100);
            LogMsg("正在执行：" + name + "...");
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    work();
                    SetProgress(100, 100);
                    LogMsg("完成：" + name);
                }
                catch (Exception ex)
                {
                    LogMsg("失败 [" + name + "]：" + ex.Message);
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _sideDot.Fill = WpfTheme.BrRed;
                        _lblSideDev.Text = "连接异常";
                        _lblSideSub.Text = "请检查写频线与手台电源";
                        _prog.Visibility = Visibility.Collapsed;
                        MessageBox.Show(this, ex.Message, name + "失败", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }));
                }
                finally
                {
                    _busy = false;
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _btnConnect.IsEnabled = true;
                        if (wasPoll && _tgMonitor.IsChecked == true) _tmrPoll.Start();
                    }));
                }
            });
        }

        // Unified Connect + Auto-Sync Radio Config/EQ/Keys/Status!
        private void DoConnectAndSync()
        {
            string port = SelectedPort();
            RadioStatus st;
            RadioConfig cfg = null;
            using (var rp = OpenRadio())
            {
                st = rp.QueryStatus();
                if (st.IsHeiMao)
                {
                    try { cfg = rp.ReadConfig(); } catch { }
                }
                rp.QuitLink();
            }
            string fid = string.Format("{0:X2} {1:X2} {2:X2}", st.FlashId[0], st.FlashId[1], st.FlashId[2]);
            string ver = st.IsHeiMao
                ? (st.VerMaj <= 5 ? (st.VerPatch > 0 ? string.Format("HeiMao-UV32 v{0}.{1}.{2}", st.VerMaj, st.VerMin, st.VerPatch) : string.Format("HeiMao-UV32 v{0}.{1}", st.VerMaj, st.VerMin)) : "HeiMao-UV32 v1.5")
                : string.Format("WaveX v{0}.{1}", st.VerMaj, st.VerMin);
            string bootDesc = st.HasBootPic ? st.BootFormat : st.HasBootText ? ("纯全屏呼号: " + st.BootLine1) : "出厂默认画面";
            if (st.HasCustomBootAudio) bootDesc += string.Format(" · 原声({0:0.0}s)", st.BootAudioSec);
            string rogDesc = st.HasCustomRoger
                ? string.Format("{0} ({1}帧 {2:0.0}s)", st.IsCustomRoger3Voice ? "HMR3" : "HMRG", st.CustomRogerFrames, st.CustomRogerFrames * st.CustomRogerMs / 1000.0)
                : "尾音槽空";

            Dispatcher.BeginInvoke(new Action(() =>
            {
                _sideDot.Fill = WpfTheme.BrGreen;
                _lblSideDev.Text = port + " · 已联机";
                _lblSideSub.Text = ver + "\n" + st.ChannelCount + " 信道 · " + (st.FontOk ? "字库正常" : "无字库");
                _mVer.Text = ver;
                _mFlash.Text = fid + (st.FontOk ? " · 字库正常" : " · 缺字库");
                _mBoot.Text = bootDesc;
                _mChRog.Text = st.ChannelCount + " 信道 · " + rogDesc;
                if (cfg != null) { _cfg = cfg; LoadConfigToUi(cfg); }
                if (!string.IsNullOrEmpty(st.BootLine1)) _txtBootL1.Text = st.BootLine1;
                if (!string.IsNullOrEmpty(st.BootLine2)) _txtBootL2.Text = st.BootLine2;
            }));
            LogMsg("已连接 " + port + " (" + ver + ") 并自动同步参数、双向 EQ 与 15 键配置。");
        }

        private void DoFlashFw(byte[] fw)
        {
            if (fw == null || fw.Length == 0) throw new InvalidOperationException("未找到固件数据");
            using (var rp = OpenRadio()) rp.FlashFirmware(fw, (k, n) => SetProgress(k, n));
        }

        private void DoFlashFontOnly()
        {
            byte[] font = RadioProtocol.GetEmbeddedResource("wavex-hz-font.bin");
            using (var rp = OpenRadio()) { rp.OpenLink(); rp.WriteBlob(RadioProtocol.HZ_BASE, font, "GB2312 字库", SetProgress); rp.QuitLink(); }
        }

        private void DoFlashAll()
        {
            byte[] fw = RadioProtocol.GetEmbeddedResource("HeiMao-UV32.bin");
            byte[] font = RadioProtocol.GetEmbeddedResource("wavex-hz-font.bin");
            byte[] pic = RadioProtocol.GetEmbeddedResource("heimao-boot.bin");
            LogMsg("步骤 1/4：刷入 HeiMao-UV32 v1.7.2 主固件...");
            using (var rp = OpenRadio()) rp.FlashFirmware(fw, (k, n) => SetProgress(k * 30 / n, 100));
            LogMsg("等待手台重启就绪 (2.8 秒)..."); Thread.Sleep(2800);
            using (var rp = OpenRadio())
            {
                rp.OpenLink();
                LogMsg("步骤 2/4：工厂清空全部用户数据（MCU 设置页 + 信道/分区/开机音/尾音槽）...");
                rp.FactoryResetSettings();
                rp.EraseSector(RadioProtocol.CHX_BASE);
                rp.EraseSector(RadioProtocol.ZON_BASE);
                rp.EraseSector(RadioProtocol.BOOT_AUD_BASE);
                rp.EraseSector(RadioProtocol.ROGER_BASE);
                SetProgress(36, 100);

                LogMsg("步骤 3/4：写入 GB2312 中文字库...");
                rp.WriteBlob(RadioProtocol.HZ_BASE, font, "GB2312 字库", (c, t) => SetProgress(36 + c * 40 / t, 100));

                LogMsg("步骤 4/4：写入 HMP2 超清黑猫图与纯净默认配置头...");
                rp.WriteBlob(RadioProtocol.PIC_BASE, pic, "HMP2 超清黑猫图", (c, t) => SetProgress(76 + c * 20 / t, 100));
                byte[] wxst = new byte[0xDA];
                wxst[0] = (byte)'W'; wxst[1] = (byte)'X'; wxst[2] = (byte)'S'; wxst[3] = (byte)'T'; wxst[4] = 1;
                wxst[5] = 2; /* HMP2 boot image only, clean factory defaults */
                RadioProtocol.FinalizeWxst(wxst);
                rp.WriteBlob(RadioProtocol.STU_BASE, wxst, "WXST 默认配置头");
                SetProgress(98, 100);
                LogMsg("正在软重启手台应用全新出厂默认值...");
                rp.RebootClean();
            }
            LogMsg("工厂全新全量刷机完成！手台已恢复纯净出厂默认状态。");
        }

        private void DoFullBackup(string path)
        {
            using (var rp = OpenRadio())
            {
                rp.OpenLink();
                byte[] cfg = rp.ReadConfig().ToBytes(); SetProgress(15, 100);
                var chz = rp.ReadChannelsAndZones((c, t) => SetProgress(15 + c * 25 / Math.Max(1, t), 100));
                var packed = RadioProtocol.PackChannelsAndZones(chz.Item1, chz.Item2);
                byte[] wxst = rp.ReadMem(RadioProtocol.STU_BASE, 0xDA); SetProgress(45, 100);
                byte[] pic = null;
                if (wxst[0] == 'W' && wxst[1] == 'X' && (wxst[5] & 2) != 0)
                {
                    byte[] ph = rp.ReadMem(RadioProtocol.PIC_BASE, 12);
                    int picLen = (ph[0] == 'H' && ph[1] == 'M' && ph[2] == 'P' && ph[3] == '2') ? (524 + BitConverter.ToInt32(ph, 8))
                               : (ph[0] == 'H' && ph[1] == 'M' && ph[2] == 'P' && ph[3] == '1') ? 19720 : 153600;
                    picLen = Math.Min(153600, Math.Max(524, picLen));
                    pic = new byte[picLen]; int done = 0;
                    while (done < picLen)
                    {
                        int chunk = Math.Min(256, picLen - done);
                        Buffer.BlockCopy(rp.ReadMem(RadioProtocol.PIC_BASE + (uint)done, chunk), 0, pic, done, chunk);
                        done += chunk; if ((done & 2047) == 0) SetProgress(45 + done * 45 / picLen, 100);
                    }
                }
                byte[] rgHdr = rp.ReadMem(RadioProtocol.ROGER_BASE, 12);
                byte[] hmrg = null;
                bool v3 = rgHdr[0] == 'H' && rgHdr[1] == 'M' && rgHdr[2] == 'R' && rgHdr[3] == '3';
                bool v2 = rgHdr[0] == 'H' && rgHdr[1] == 'M' && rgHdr[2] == 'R' && rgHdr[3] == 'G';
                if (v3 || v2)
                {
                    int nf = rgHdr[4] | (rgHdr[5] << 8);
                    if (nf >= 1 && nf <= 400) hmrg = rp.ReadMem(RadioProtocol.ROGER_BASE, 12 + nf * (v3 ? 8 : 6));
                }
                byte[] baHdr = rp.ReadMem(RadioProtocol.BOOT_AUD_BASE, 16);
                byte[] hmba = null;
                if (baHdr[0] == 'H' && baHdr[1] == 'M' && baHdr[2] == 'B' && baHdr[3] == 'A')
                {
                    byte bfmt = baHdr[6];
                    uint blen = BitConverter.ToUInt32(baHdr, 8);
                    int payloadBytes = bfmt == 4 ? (int)((blen + 1) / 2) : (int)blen;
                    if (blen >= 400 && payloadBytes > 0 && payloadBytes <= 36864)
                        hmba = rp.ReadMem(RadioProtocol.BOOT_AUD_BASE, 16 + payloadBytes);
                }
                rp.QuitLink();
                AudioAndImage.SaveBackup(path, cfg, packed.Item1, packed.Item2, wxst, pic, hmrg, hmba);
            }
            LogMsg("整机备份已保存：" + path);
        }

        private void DoFullRestore(string path)
        {
            byte[][] secs = AudioAndImage.LoadBackup(path);
            using (var rp = OpenRadio())
            {
                rp.OpenLink();
                if (secs[0] != null && secs[0].Length == 72) rp.WriteConfig(RadioConfig.FromBytes(secs[0]));
                SetProgress(15, 100);
                if (secs[1] != null) rp.WriteBlob(RadioProtocol.CHX_BASE, secs[1], "信道表", (c, t) => SetProgress(15 + c * 25 / Math.Max(1, t), 100));
                if (secs[2] != null) rp.WriteBlob(RadioProtocol.ZON_BASE, secs[2], "中文分区表");
                if (secs[4] != null) rp.WriteBlob(RadioProtocol.PIC_BASE, secs[4], "开机图", (c, t) => SetProgress(45 + c * 40 / Math.Max(1, t), 100));
                if (secs[3] != null) rp.WriteBlob(RadioProtocol.STU_BASE, secs[3], "WXST 配置块");
                if (secs[5] != null) rp.WriteBlob(RadioProtocol.ROGER_BASE, secs[5], "自定义尾音");
                if (secs.Length > 6 && secs[6] != null) rp.WriteBlob(RadioProtocol.BOOT_AUD_BASE, secs[6], "自定义开机原声");
                rp.QuitLink();
            }
            LogMsg("整机备份已完整还原！");
        }

        private void DoReadChannels()
        {
            Tuple<List<ChannelEntry>, string[]> res;
            using (var rp = OpenRadio()) { rp.OpenLink(); res = rp.ReadChannelsAndZones(SetProgress); rp.QuitLink(); }
            Dispatcher.BeginInvoke(new Action(() => _chPage.LoadData(res.Item1, res.Item2)));
            LogMsg(string.Format("已读取 {0} 个信道与 15 个中文分区。", res.Item1.Count));
        }

        private void DoWriteChannels()
        {
            Tuple<List<ChannelEntry>, string[]> data = null;
            Dispatcher.Invoke(new Action(() => data = _chPage.ExportData()));
            var packed = RadioProtocol.PackChannelsAndZones(data.Item1, data.Item2);
            using (var rp = OpenRadio())
            {
                rp.OpenLink();
                rp.WriteBlob(RadioProtocol.CHX_BASE, packed.Item1, "信道表", (c, t) => SetProgress(c * 85 / Math.Max(1, t), 100));
                rp.WriteBlob(RadioProtocol.ZON_BASE, packed.Item2, "中文分区", (c, t) => SetProgress(85 + c * 15 / Math.Max(1, t), 100));
                rp.QuitLink();
            }
            LogMsg(string.Format("已写入 {0} 个信道与 15 个中文分区！", data.Item1.Count));
        }

        private void DoImportCsv()
        {
            var ofd = new OpenFileDialog { Filter = "CHIRP CSV (*.csv)|*.csv" };
            if (ofd.ShowDialog() != true) return;
            try
            {
                var res = AudioAndImage.ImportChirpCsv(ofd.FileName);
                _chPage.LoadData(res.Item1, res.Item2);
                LogMsg("已导入 CSV：" + res.Item1.Count + " 个信道");
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "导入失败", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void DoExportCsv()
        {
            var data = _chPage.ExportData();
            var sfd = new SaveFileDialog { Filter = "CHIRP CSV (*.csv)|*.csv", FileName = "HeiMao-UV32-Channels.csv" };
            if (sfd.ShowDialog() == true)
            {
                AudioAndImage.ExportChirpCsv(sfd.FileName, data.Item1, data.Item2);
                LogMsg("已导出 CSV：" + sfd.FileName);
            }
        }

        private void DoReadConfig()
        {
            RadioConfig cfg;
            using (var rp = OpenRadio()) { rp.OpenLink(); cfg = rp.ReadConfig(); rp.QuitLink(); }
            _cfg = cfg;
            Dispatcher.BeginInvoke(new Action(() => LoadConfigToUi(cfg)));
            LogMsg("已读取整机参数、双向 6 段 EQ 与 15 键配置。");
        }

        private void DoWriteConfig()
        {
            using (var rp = OpenRadio()) { rp.OpenLink(); rp.WriteConfig(_cfg); rp.QuitLink(); }
            LogMsg("已将整机参数、双向 6 段 EQ 与 15 键配置写入手台！");
        }

        private void UpdateRogerLinkLabel()
        {
            int id = _cfg.Roger < AudioAndImage.RogerPresets.Length ? _cfg.Roger : 0;
            _lblRogerLinkVal.Text = "当前发射尾音：" + AudioAndImage.RogerPresets[id].Name;
        }

        private void LoadConfigToUi(RadioConfig c)
        {
            Action<ComboBox, int> sel = (cb, v) => { if (v >= 0 && v < cb.Items.Count) cb.SelectedIndex = v; };
            sel(_cbTxPwr, c.TxPower); sel(_cbTxMode, c.TxMode); sel(_cbStep, c.StepIndex); sel(_cbSql, c.Squelch);
            sel(_cbSqAlgo, c.SqAlgo); sel(_cbDemod, c.Demod); sel(_cbTot, c.Tot); sel(_cbScram, c.Scrambler);
            sel(_cbScanMode, c.ScanMode); sel(_cbScanGrp, c.ScanGroup); sel(_cbVox, c.Vox);
            sel(_cbMic, Math.Max(0, c.Mic - 1)); sel(_cbAudGain, c.AudioGain);
            sel(_cbTheme, c.Theme); sel(_cbBl, c.Backlight); sel(_cbTz, c.TimeZone); sel(_cbKnob, c.TopKnob);
            sel(_cbAprsIv, c.AprsInterval); sel(_cbAprsReg, c.AprsRegion); sel(_cbRogerLib, c.Roger);
            _tgWideRx.IsChecked = c.WideRx; _tgAmFix.IsChecked = c.AmFix; _tgBusy.IsChecked = c.BusyLock;
            _tgTail.IsChecked = c.TailCut; _tgBurst.IsChecked = c.Burst1750; _tgDual.IsChecked = c.DualWatch;
            _tgFmW.IsChecked = c.FmWatch; _tgCid.IsChecked = c.CallerId; _tgBt.IsChecked = c.Bluetooth;
            _tgGps.IsChecked = c.GpsKeep; _tgSaver.IsChecked = c.BatterySaver;
            _slBri.Value = Math.Max(5, Math.Min(100, (int)c.Brightness));
            _txtMdc.Text = c.MdcId.ToString("X4");
            _txtAprsCall.Text = c.AprsCall;
            _txtAprsSsid.Text = Math.Min(15, (int)c.AprsSsid).ToString();
            for (int i = 0; i < 15; i++) sel(_cbKeys[i], c.KeyMap[i]);
            _eqRx.SetValues(c.RxEqDb, c.RxEq);
            _eqTx.SetValues(c.TxEqDb, c.TxEq);
            UpdateRogerLinkLabel();
        }

        private void PullUiToConfig()
        {
            _cfg.TxPower = (byte)_cbTxPwr.SelectedIndex; _cfg.TxMode = (byte)_cbTxMode.SelectedIndex; _cfg.WideRx = _tgWideRx.IsChecked == true;
            _cfg.StepIndex = (byte)_cbStep.SelectedIndex; _cfg.Squelch = (byte)_cbSql.SelectedIndex; _cfg.SqAlgo = (byte)_cbSqAlgo.SelectedIndex;
            _cfg.Demod = (byte)_cbDemod.SelectedIndex; _cfg.Tot = (byte)_cbTot.SelectedIndex; _cfg.AmFix = _tgAmFix.IsChecked == true;
            _cfg.BusyLock = _tgBusy.IsChecked == true; _cfg.TailCut = _tgTail.IsChecked == true; _cfg.Burst1750 = _tgBurst.IsChecked == true;
            _cfg.Scrambler = (byte)_cbScram.SelectedIndex; _cfg.ScanMode = (byte)_cbScanMode.SelectedIndex; _cfg.ScanGroup = (byte)_cbScanGrp.SelectedIndex;
            _cfg.DualWatch = _tgDual.IsChecked == true; _cfg.FmWatch = _tgFmW.IsChecked == true;
            if (_cbRogerLib.SelectedIndex >= 0) _cfg.Roger = (byte)_cbRogerLib.SelectedIndex;
            _cfg.CallerId = _tgCid.IsChecked == true;
            ushort mid; if (ushort.TryParse(_txtMdc.Text.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out mid)) _cfg.MdcId = mid;
            _cfg.Vox = (byte)_cbVox.SelectedIndex; _cfg.Mic = (byte)(_cbMic.SelectedIndex + 1); _cfg.AudioGain = (byte)_cbAudGain.SelectedIndex;
            _cfg.Theme = (byte)_cbTheme.SelectedIndex; _cfg.Brightness = (byte)_slBri.Value;
            _cfg.Backlight = (byte)_cbBl.SelectedIndex; _cfg.Bluetooth = _tgBt.IsChecked == true; _cfg.GpsKeep = _tgGps.IsChecked == true;
            _cfg.TimeZone = (byte)_cbTz.SelectedIndex; _cfg.BatterySaver = _tgSaver.IsChecked == true; _cfg.TopKnob = (byte)_cbKnob.SelectedIndex;
            _cfg.RxEq = (byte)_eqRx.SelectedPreset; _cfg.TxEq = (byte)_eqTx.SelectedPreset;
            _cfg.RxEqDb = _eqRx.GetDbValues(); _cfg.TxEqDb = _eqTx.GetDbValues();
            _cfg.AprsCall = _txtAprsCall.Text.Trim().ToUpperInvariant();
            byte ssid; _cfg.AprsSsid = byte.TryParse(_txtAprsSsid.Text.Trim(), out ssid) ? Math.Min((byte)15, ssid) : (byte)7;
            _cfg.AprsInterval = (byte)_cbAprsIv.SelectedIndex; _cfg.AprsRegion = (byte)_cbAprsReg.SelectedIndex;
            for (int i = 0; i < 15; i++) _cfg.KeyMap[i] = (byte)_cbKeys[i].SelectedIndex;
        }

        private void UpdateBootPreview()
        {
            if (_segBootMode.SelectedIndex == 1)
            {
                using (var bmp = AudioAndImage.RenderFullScreenTextPreview(_txtBootL1.Text, _txtBootL2.Text))
                    _imgBoot.Source = WpfTheme.ToBitmapSource(bmp);
            }
            else if (_customRawImg != null)
            {
                using (var bmp240 = AudioAndImage.RenderBootBitmap240(_customRawImg, _tgBootBanner.IsChecked == true))
                    _curBootBlob = AudioAndImage.BitmapToHmp2(bmp240);
                using (var dec = AudioAndImage.BootBlobToBitmap(_curBootBlob))
                    _imgBoot.Source = WpfTheme.ToBitmapSource(dec);
            }
            else if (_curBootBlob != null)
            {
                using (var dec = AudioAndImage.BootBlobToBitmap(_curBootBlob))
                    _imgBoot.Source = WpfTheme.ToBitmapSource(dec);
            }
        }

        private void DoWriteBootScreen()
        {
            bool picMode = false; string l1 = "", l2 = ""; byte[] blob = null;
            Dispatcher.Invoke(new Action(() => { picMode = _segBootMode.SelectedIndex == 0; l1 = _txtBootL1.Text; l2 = _txtBootL2.Text; blob = _curBootBlob; }));
            using (var rp = OpenRadio())
            {
                rp.OpenLink(); byte[] wxst = rp.ReadWxstOrBlank();
                if (picMode)
                {
                    if (blob == null || blob.Length < 524) throw new InvalidOperationException("开机图数据无效");
                    rp.WriteBlob(RadioProtocol.PIC_BASE, blob, "HMP2 240×320 超清开机图", (c, t) => SetProgress(c * 88 / t, 100));
                    wxst[5] = (byte)((wxst[5] & ~6) | 2);
                }
                else
                {
                    wxst[5] = (byte)((wxst[5] & ~6) | 4);
                    Buffer.BlockCopy(RadioProtocol.EncodeGbFixed(l1, 11), 0, wxst, 0x34, 12);
                    Buffer.BlockCopy(RadioProtocol.EncodeGbFixed(l2, 23), 0, wxst, 0x40, 24);
                }
                RadioProtocol.FinalizeWxst(wxst);
                rp.WriteBlob(RadioProtocol.STU_BASE, wxst, "WXST 配置", (c, t) => SetProgress(88 + c * 12 / Math.Max(1, t), 100));
                rp.QuitLink();
            }
            LogMsg(picMode ? "HMP2 240×320 超清开机图写入完成！" : "纯全屏呼号文字写入完成！");
        }

        private void DoLoadBootAudioFile()
        {
            var ofd = new OpenFileDialog { Filter = "音频 (*.wav;*.mp3;*.m4a;*.wma)|*.wav;*.mp3;*.m4a;*.wma|所有文件|*.*" };
            if (ofd.ShowDialog() != true) return;
            try
            {
                _bootAudioName = System.IO.Path.GetFileName(ofd.FileName);
                _bootRawAudio = AudioAndImage.LoadAudioMono16k(ofd.FileName);
                _bootTrimmer.SetAudio(_bootRawAudio);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "加载开机音频失败", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void ReconvertBootAudioSlice()
        {
            if (_bootRawAudio == null) return;
            try
            {
                int smp;
                _bootHmbaBlob = AudioAndImage.BuildHmbaBootAudio16k(_bootRawAudio, _bootTrimmer.StartSec, _bootTrimmer.EndSec, out smp);
                _lblBootAudInfo.Text = string.Format("就绪：{0} [{1:0.00}s ~ {2:0.00}s] · 16 kHz IMA-ADPCM ({3:0.00}s, {4:0.0} KB)",
                    _bootAudioName, _bootTrimmer.StartSec, _bootTrimmer.EndSec, smp / 16000.0, _bootHmbaBlob.Length / 1024.0);
            }
            catch (Exception ex) { _lblBootAudInfo.Text = "提示：" + ex.Message; _bootHmbaBlob = null; }
        }

        private void DoWriteBootAudioPcm()
        {
            using (var rp = OpenRadio())
            {
                rp.OpenLink();
                rp.WriteBlob(RadioProtocol.BOOT_AUD_BASE, _bootHmbaBlob, "真人原声开机音 (HMBA)", SetProgress);
                rp.QuitLink();
            }
            LogMsg("真人原声开机音已写入 0x19C000，手台重启后立即生效！");
        }

        private void DoWriteBootJingle()
        {
            NoteDef[] notes = null;
            Dispatcher.Invoke(new Action(() => notes = AudioAndImage.ParseNotesText(_txtJingleNotes.Text, 16)));
            if (notes == null || notes.Length == 0) throw new InvalidOperationException("请至少输入 1 个音符");
            using (var rp = OpenRadio())
            {
                rp.OpenLink();
                rp.EraseBootAudio(); // Clear HMBA custom PCM header so pure-sine notes immediately take priority!
                byte[] wxst = rp.ReadWxstOrBlank();
                wxst[7] = (byte)notes.Length; Array.Clear(wxst, 0x58, 64);
                for (int i = 0; i < notes.Length; i++)
                {
                    wxst[0x58 + i * 4] = (byte)(notes[i].Hz & 0xFF); wxst[0x58 + i * 4 + 1] = (byte)(notes[i].Hz >> 8);
                    wxst[0x58 + i * 4 + 2] = (byte)(notes[i].Ms & 0xFF); wxst[0x58 + i * 4 + 3] = (byte)(notes[i].Ms >> 8);
                }
                RadioProtocol.FinalizeWxst(wxst);
                rp.WriteBlob(RadioProtocol.STU_BASE, wxst, "正弦开机提示音", SetProgress);
                rp.QuitLink();
            }
            LogMsg("正弦开机提示音已写入（已清除原声覆盖槽），重启手台立即生效！");
        }

        private void DoLoadAudioFile()
        {
            var ofd = new OpenFileDialog { Filter = "音频 (*.wav;*.mp3;*.m4a;*.wma)|*.wav;*.mp3;*.m4a;*.wma|所有文件|*.*" };
            if (ofd.ShowDialog() != true) return;
            try
            {
                _loadedAudioName = System.IO.Path.GetFileName(ofd.FileName);
                _loadedRawAudio = AudioAndImage.LoadAudioMono8k(ofd.FileName);
                _trimmer.SetAudio(_loadedRawAudio);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "加载音频失败", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void DoLoadMidiFile()
        {
            var ofd = new OpenFileDialog { Filter = "标准 MIDI 乐曲 (*.mid;*.midi)|*.mid;*.midi" };
            if (ofd.ShowDialog() != true) return;
            try
            {
                int nf, fms;
                _convertedHmr3 = AudioAndImage.LoadMidiToHmr3(ofd.FileName, out nf, out fms);
                _loadedRawAudio = null; _trimmer.SetAudio(null);
                _lblAudioInfo.Text = string.Format("MIDI 三声部就绪：{0}（{1} 帧 × {2}ms，{3:0.00}s，{4} B）", System.IO.Path.GetFileName(ofd.FileName), nf, fms, nf * fms / 1000.0, _convertedHmr3.Length);
                LogMsg("已导入 MIDI 三声部：" + System.IO.Path.GetFileName(ofd.FileName));
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "导入 MIDI 失败", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void ReconvertSelectedAudioSlice()
        {
            if (_loadedRawAudio == null) return;
            try
            {
                int nf, fms;
                _convertedHmr3 = AudioAndImage.ConvertMono8kSliceToHmr3(_loadedRawAudio, _trimmer.StartSec, _trimmer.EndSec, _tgSnapNotes.IsChecked == true, out nf, out fms);
                _lblAudioInfo.Text = string.Format("{0} [{1:0.00}s ~ {2:0.00}s] · HMR3 3声部 {3} 帧 ({4:0.00}s, {5} B)",
                    _loadedAudioName, _trimmer.StartSec, _trimmer.EndSec, nf, nf * fms / 1000.0, _convertedHmr3.Length);
            }
            catch (Exception ex) { _lblAudioInfo.Text = "提示：" + ex.Message; _convertedHmr3 = null; }
        }

        private void DoWriteCustomRoger()
        {
            using (var rp = OpenRadio())
            {
                rp.OpenLink();
                rp.WriteBlob(RadioProtocol.ROGER_BASE, _convertedHmr3, "3声部自定义尾音 (HMR3)", (c, t) => SetProgress(c * 85 / Math.Max(1, t), 100));
                var cfg = rp.ReadConfig(); cfg.Roger = 15; rp.WriteConfig(cfg); rp.QuitLink();
            }
            Dispatcher.BeginInvoke(new Action(() =>
            {
                _cfg.Roger = 15;
                _cbRogerLib.SelectedIndex = 15;
                UpdateRogerLinkLabel();
            }));
            LogMsg("3 声部自定义尾音已写入 0x1A7000 并切换手台至[自定义]！");
        }

        private void OnPollTimer(object sender, EventArgs e)
        {
            if (_busy) return;
            var pe = _cbPort.SelectedItem as PortEntry;
            if (pe == null) return;
            _busy = true; string port = pe.Port;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    if (_monLink == null) { var lk = new RadioProtocol(port); lk.OpenLink(); _monLink = lk; }
                    TelemetryInfo t = _monLink.PollTelemetry();
                    string st = t.Txing ? "发射 TX" : t.RxOpen ? "接收 RX" : "待机";
                    string sStr = t.SLevel > 9 ? ("S9+" + ((t.SLevel - 9) * 10)) : ("S" + t.SLevel);
                    string line = string.Format("主频 {0:0.0000} MHz · 副频 {1:0.0000} MHz · {2} dBm ({3}) · {4:0.0}V · {5}", t.FreqA, t.FreqB, t.Dbm, sStr, t.Volts, st);
                    Dispatcher.BeginInvoke(new Action(() => { _lblTelemetry.Text = line; _lblTelemetry.Foreground = t.RxOpen ? WpfTheme.BrGreen : WpfTheme.BrText; }));
                }
                catch
                {
                    CloseMonitorLink();
                    Dispatcher.BeginInvoke(new Action(() => { _lblTelemetry.Text = "等待手台响应..."; _lblTelemetry.Foreground = WpfTheme.BrOrange; }));
                }
                finally { _busy = false; }
            });
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            WpfTheme.EnableCrispDpi();
            var app = new Application();
            app.Resources.MergedDictionaries.Add(WpfTheme.CreateResources());
            app.Run(new MainWindow());
        }
    }
}
