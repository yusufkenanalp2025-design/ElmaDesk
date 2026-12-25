using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using WpfBrush = System.Windows.Media.Brush;
using WpfColor = System.Windows.Media.Color;
using WpfPoint = System.Windows.Point;
using WpfBrushes = System.Windows.Media.Brushes;

namespace ElmaDesk
{
    public class PinnedApp
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Target { get; set; }
        public string ProcessName { get; set; }
        public string ColorHex { get; set; }
        public string Symbol { get; set; }
    }

    public class AppConfig
    {
        public string Theme { get; set; }
        public int DockSize { get; set; }
        public bool DockMagnification { get; set; }
        public bool ShowMenuBar { get; set; }
        public bool ShowSystemMonitor { get; set; }
        public bool ShowSeconds { get; set; }
        public bool AutoStart { get; set; }
        public List<PinnedApp> PinnedApps { get; set; }

        public AppConfig()
        {
            Theme = "glass";
            DockSize = 50;
            DockMagnification = true;
            ShowMenuBar = true;
            ShowSystemMonitor = true;
            ShowSeconds = false;
            AutoStart = false;
            PinnedApps = new List<PinnedApp>();
        }

        public static AppConfig CreateDefault()
        {
            var cfg = new AppConfig();
            var apps = new List<PinnedApp>
            {
                new PinnedApp { Id = "finder", Name = "Dosya Gezgini", Target = "explorer.exe", ProcessName = "explorer", ColorHex = "#2563EB", Symbol = "📁" },
                new PinnedApp { Id = "spotlight", Name = "Spotlight Arama", Target = "elmadesk:spotlight", ProcessName = "", ColorHex = "#6366F1", Symbol = "🔍" },
            };

            string chrome = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
            if (File.Exists(chrome))
                apps.Add(new PinnedApp { Id = "chrome", Name = "Google Chrome", Target = chrome, ProcessName = "chrome", ColorHex = "#0EA5E9", Symbol = "🌐" });

            string opera = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Opera GX\opera.exe");
            if (File.Exists(opera))
                apps.Add(new PinnedApp { Id = "operagx", Name = "Opera GX", Target = opera, ProcessName = "opera", ColorHex = "#EC4899", Symbol = "🧭" });

            apps.Add(new PinnedApp { Id = "edge", Name = "Microsoft Edge", Target = "msedge.exe", ProcessName = "msedge", ColorHex = "#0284C7", Symbol = "🌍" });
            apps.Add(new PinnedApp { Id = "notepad", Name = "Notlar", Target = "notepad.exe", ProcessName = "notepad", ColorHex = "#F59E0B", Symbol = "📝" });
            apps.Add(new PinnedApp { Id = "calc", Name = "Hesap Makinesi", Target = "calc.exe", ProcessName = "CalculatorApp", ColorHex = "#4B5563", Symbol = "🧮" });
            apps.Add(new PinnedApp { Id = "terminal", Name = "Terminal", Target = "powershell.exe", ProcessName = "powershell", ColorHex = "#111827", Symbol = ">_" });
            apps.Add(new PinnedApp { Id = "settings", Name = "ElmaDesk Ayarları", Target = "elmadesk:settings", ProcessName = "", ColorHex = "#64748B", Symbol = "⚙" });
            apps.Add(new PinnedApp { Id = "trash", Name = "Çöp Sepeti", Target = "shell:RecycleBinFolder", ProcessName = "", ColorHex = "#475569", Symbol = "🗑" });

            cfg.PinnedApps = apps;
            return cfg;
        }
    }

    public class InstalledApp
    {
        public string Name { get; set; }
        public string Target { get; set; }
        public string Category { get; set; }
    }

    public static class Native
    {
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int max);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] public static extern bool LockWorkStation();
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern uint SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);
        [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
        [DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        [DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS sps);

        [StructLayout(LayoutKind.Sequential)]
        public struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus;
            public byte BatteryFlag;
            public byte BatteryLifePercent;
            public byte SystemStatusFlag;
            public int BatteryLifeTime;
            public int BatteryFullLifeTime;
        }

        private static long _prevIdle, _prevKernel, _prevUser;
        private static bool _hasPrevCpu;

        public static int GetCpuPercent()
        {
            long idle, kernel, user;
            if (!GetSystemTimes(out idle, out kernel, out user)) return 0;
            int pct = 0;
            if (_hasPrevCpu)
            {
                long di = idle - _prevIdle;
                long dt = (kernel - _prevKernel) + (user - _prevUser);
                if (dt > 0) pct = (int)Math.Max(0, Math.Min(100, ((dt - di) * 100) / dt));
            }
            _prevIdle = idle; _prevKernel = kernel; _prevUser = user; _hasPrevCpu = true;
            return pct;
        }

        public static int GetRamPercent()
        {
            var m = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)) };
            return GlobalMemoryStatusEx(ref m) ? (int)m.dwMemoryLoad : 0;
        }

        public static Tuple<int?, bool> GetBattery()
        {
            SYSTEM_POWER_STATUS s;
            if (GetSystemPowerStatus(out s) && s.BatteryFlag != 128 && s.BatteryLifePercent <= 100)
                return Tuple.Create<int?, bool>(s.BatteryLifePercent, s.ACLineStatus == 1);
            return Tuple.Create<int?, bool>(null, false);
        }

        public static string GetForegroundAppTitle()
        {
            IntPtr h = GetForegroundWindow();
            if (h == IntPtr.Zero) return "Masaüstü";
            var sb = new StringBuilder(256);
            int len = GetWindowText(h, sb, 256);
            if (len <= 0) return "Masaüstü";
            string t = sb.ToString().Trim();
            if (string.IsNullOrEmpty(t) || t.StartsWith("ElmaDesk")) return "Masaüstü";
            return t.Length > 28 ? t.Substring(0, 27) + "…" : t;
        }

        public static void Launch(string target)
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = target, UseShellExecute = true });
            }
            catch { }
        }

        public static void SetAutoStart(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null) return;
                    if (enable) key.SetValue("ElmaDesk", "\"" + Process.GetCurrentProcess().MainModule.FileName + "\"");
                    else key.DeleteValue("ElmaDesk", false);
                }
            }
            catch { }
        }

        public static ImageSource ExtractIconImage(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || path.StartsWith("elmadesk:") || path.StartsWith("shell:")) return null;
                string resolved = path;
                if (!File.Exists(resolved))
                {
                    string sys32 = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), resolved);
                    string win = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), resolved);
                    if (File.Exists(sys32)) resolved = sys32;
                    else if (File.Exists(win)) resolved = win;
                    else return null;
                }
                using (Icon ico = Icon.ExtractAssociatedIcon(resolved))
                {
                    if (ico == null) return null;
                    var src = Imaging.CreateBitmapSourceFromHIcon(ico.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    src.Freeze();
                    return src;
                }
            }
            catch { return null; }
        }

        public static List<InstalledApp> ScanStartMenuApps()
        {
            var list = new List<InstalledApp>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var dirs = new[]
            {
                System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "Programs"),
                System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs")
            };
            foreach (var d in dirs) CollectLnk(d, list, seen, 0);
            list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
            return list;
        }

        private static void CollectLnk(string dir, List<InstalledApp> list, HashSet<string> seen, int depth)
        {
            if (depth > 3 || !Directory.Exists(dir)) return;
            try
            {
                foreach (var f in Directory.GetFiles(dir, "*.lnk"))
                {
                    string name = System.IO.Path.GetFileNameWithoutExtension(f);
                    string lower = name.ToLowerInvariant();
                    if (lower.Contains("uninstall") || lower.Contains("kaldır")) continue;
                    if (seen.Add(name)) list.Add(new InstalledApp { Name = name, Target = f, Category = "Uygulama" });
                }
                foreach (var sub in Directory.GetDirectories(dir)) CollectLnk(sub, list, seen, depth + 1);
            }
            catch { }
        }
    }

    public static class Theme
    {
        public static WpfBrush GlassBg(string t)
        {
            if (t == "light") return new SolidColorBrush(WpfColor.FromArgb(228, 245, 247, 252));
            if (t == "dark") return new SolidColorBrush(WpfColor.FromArgb(242, 18, 20, 26));
            return new SolidColorBrush(WpfColor.FromArgb(196, 22, 24, 32));
        }
        public static WpfBrush SurfaceBg(string t)
        {
            if (t == "light") return new SolidColorBrush(WpfColor.FromArgb(246, 255, 255, 255));
            if (t == "dark") return new SolidColorBrush(WpfColor.FromArgb(250, 26, 28, 36));
            return new SolidColorBrush(WpfColor.FromArgb(232, 30, 33, 44));
        }
        public static WpfBrush BorderBrush(string t)
        {
            if (t == "light") return new SolidColorBrush(WpfColor.FromArgb(40, 0, 0, 0));
            return new SolidColorBrush(WpfColor.FromArgb(52, 255, 255, 255));
        }
        public static WpfBrush TextMain(string t)
        {
            return t == "light" ? new SolidColorBrush(WpfColor.FromRgb(17, 24, 39)) : new SolidColorBrush(WpfColor.FromRgb(245, 247, 250));
        }
        public static WpfBrush TextMuted(string t)
        {
            return t == "light" ? new SolidColorBrush(WpfColor.FromArgb(165, 17, 24, 39)) : new SolidColorBrush(WpfColor.FromArgb(170, 235, 240, 248));
        }
        public static WpfBrush AccentBrush() { return new SolidColorBrush(WpfColor.FromRgb(10, 132, 255)); }
        public static WpfColor FromHex(string hex)
        {
            try { return (WpfColor)System.Windows.Media.ColorConverter.ConvertFromString(hex); }
            catch { return WpfColor.FromRgb(37, 99, 235); }
        }
    }

    public class ElmaApp : Application
    {
        public static ElmaApp Instance { get; private set; }
        public AppConfig Config { get; private set; }
        public List<InstalledApp> InstalledApps { get; private set; }
        public MenuBarWindow MenuBar { get; private set; }
        public DockWindow Dock { get; private set; }
        public SpotlightWindow Spotlight { get; private set; }
        public SettingsWindow Settings { get; private set; }

        private static string ConfigFilePath()
        {
            return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ElmaDesk", "config.json");
        }

        public void LoadConfig()
        {
            try
            {
                string p = ConfigFilePath();
                if (File.Exists(p))
                {
                    var js = new JavaScriptSerializer();
                    var loaded = js.Deserialize<AppConfig>(File.ReadAllText(p, Encoding.UTF8));
                    if (loaded != null && loaded.PinnedApps != null && loaded.PinnedApps.Count > 0)
                    {
                        Config = loaded;
                        return;
                    }
                }
            }
            catch { }
            Config = AppConfig.CreateDefault();
            SaveConfig();
        }

        public void SaveConfig()
        {
            try
            {
                string p = ConfigFilePath();
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(p));
                var js = new JavaScriptSerializer();
                File.WriteAllText(p, js.Serialize(Config), Encoding.UTF8);
                Native.SetAutoStart(Config.AutoStart);
            }
            catch { }
        }

        public void ApplyConfigEverywhere()
        {
            SaveConfig();
            if (MenuBar != null)
            {
                MenuBar.ApplyThemeAndConfig();
                if (Config.ShowMenuBar) MenuBar.Show(); else MenuBar.Hide();
            }
            if (Dock != null) Dock.Rebuild();
            if (Spotlight != null) Spotlight.ApplyTheme();
            if (Settings != null && Settings.IsVisible) Settings.ApplyTheme();
        }

        public void OpenTarget(string target)
        {
            if (target == "elmadesk:spotlight") { ToggleSpotlight(); return; }
            if (target == "elmadesk:settings") { ShowSettings(); return; }
            Native.Launch(target);
        }

        public void ToggleSpotlight()
        {
            if (Spotlight == null) return;
            if (Spotlight.IsVisible) Spotlight.Hide();
            else Spotlight.OpenAndFocus();
        }

        public void ShowSettings()
        {
            if (Settings == null) Settings = new SettingsWindow();
            Settings.ApplyTheme();
            Settings.Show();
            Settings.WindowState = WindowState.Normal;
            Settings.Activate();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            Instance = this;
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            LoadConfig();
            InstalledApps = Native.ScanStartMenuApps();

            MenuBar = new MenuBarWindow();
            Dock = new DockWindow();
            Spotlight = new SpotlightWindow();
            Settings = new SettingsWindow();

            if (Config.ShowMenuBar) MenuBar.Show();
            Dock.Show();
            Settings.Show();
            Settings.Activate();
        }

        [STAThread]
        public static void Main()
        {
            bool createdNew;
            using (var mutex = new Mutex(true, "ElmaDesk_SingleInstance_Mutex_V1", out createdNew))
            {
                if (!createdNew)
                {
                    // Kill older instance and start fresh so double-clicking shortcut ALWAYS opens visibly!
                    try
                    {
                        int me = Process.GetCurrentProcess().Id;
                        foreach (var p in Process.GetProcessesByName("elmadesk"))
                        {
                            if (p.Id != me) p.Kill();
                        }
                        Thread.Sleep(300);
                    }
                    catch { }
                }
                var app = new ElmaApp();
                app.Run();
            }
        }
    }

    public class MenuBarWindow : Window
    {
        private Border _bar;
        private TextBlock _activeAppText, _cpuText, _ramText, _batteryText, _clockText;
        private StackPanel _sysMonPanel;
        private DispatcherTimer _timer;
        private const int HOTKEY_ID = 9001;

        public MenuBarWindow()
        {
            Title = "ElmaDesk Menü Çubuğu";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = WpfBrushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Left = 0;
            Top = 0;
            Width = SystemParameters.PrimaryScreenWidth;
            Height = 32;

            BuildUi();
            ApplyThemeAndConfig();

            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (s, e) => UpdateLive();
            _timer.Start();
            UpdateLive();

            SourceInitialized += (s, e) =>
            {
                var h = new WindowInteropHelper(this).Handle;
                var src = HwndSource.FromHwnd(h);
                if (src != null) src.AddHook(WndProc);
                Native.RegisterHotKey(h, HOTKEY_ID, 0x0001, 0x20); // Alt + Space
            };
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == 0x0312 && wParam.ToInt32() == HOTKEY_ID)
            {
                ElmaApp.Instance.ToggleSpotlight();
                handled = true;
            }
            return IntPtr.Zero;
        }

        private Button MakeTopBtn(string text, Action onClick, bool bold = false)
        {
            var btn = new Button
            {
                Content = text,
                Background = WpfBrushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(9, 2, 9, 2),
                FontSize = 12.5,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center
            };
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void BuildUi()
        {
            _bar = new Border { BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(10, 0, 10, 0) };
            var dock = new DockPanel { LastChildFill = true };

            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var appleBtn = MakeTopBtn("", OpenAppleMenu, true);
            appleBtn.FontSize = 15;
            left.Children.Add(appleBtn);

            _activeAppText = new TextBlock { Text = "Masaüstü", FontWeight = FontWeights.SemiBold, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 10, 0) };
            left.Children.Add(_activeAppText);

            left.Children.Add(MakeTopBtn("Dosya", () => Native.Launch("explorer.exe")));
            left.Children.Add(MakeTopBtn("Ayarlar", () => ElmaApp.Instance.ShowSettings()));
            left.Children.Add(MakeTopBtn("Görevler", () => Native.Launch("taskmgr.exe")));

            DockPanel.SetDock(left, System.Windows.Controls.Dock.Left);
            dock.Children.Add(left);

            var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };

            _sysMonPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), Cursor = Cursors.Hand };
            _sysMonPanel.MouseLeftButtonUp += (s, e) => Native.Launch("taskmgr.exe");
            _cpuText = new TextBlock { Text = "CPU %0", FontSize = 11.5, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            _ramText = new TextBlock { Text = "RAM %0", FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center };
            _sysMonPanel.Children.Add(_cpuText);
            _sysMonPanel.Children.Add(_ramText);
            right.Children.Add(_sysMonPanel);

            right.Children.Add(MakeTopBtn("🔍", () => ElmaApp.Instance.ToggleSpotlight()));

            _batteryText = new TextBlock { FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 6, 0) };
            right.Children.Add(_batteryText);

            right.Children.Add(MakeTopBtn("🎛", OpenControlMenu));

            _clockText = new TextBlock { FontSize = 12.5, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 2, 0), Cursor = Cursors.Hand };
            _clockText.MouseLeftButtonUp += (s, e) => OpenControlMenu();
            right.Children.Add(_clockText);

            DockPanel.SetDock(right, System.Windows.Controls.Dock.Right);
            dock.Children.Add(right);

            _bar.Child = dock;
            Content = _bar;
        }

        private void OpenAppleMenu()
        {
            var cm = new ContextMenu();
            AddMenu(cm, "Bu Bilgisayar Hakkında", () => Native.Launch("ms-settings:about"));
            cm.Items.Add(new Separator());
            AddMenu(cm, "ElmaDesk Ayarları…", () => ElmaApp.Instance.ShowSettings());
            AddMenu(cm, "Windows Sistem Ayarları…", () => Native.Launch("ms-settings:"));
            AddMenu(cm, "Görev Yöneticisi", () => Native.Launch("taskmgr.exe"));
            cm.Items.Add(new Separator());
            AddMenu(cm, "Ekranı Kilitle", () => Native.LockWorkStation());
            AddMenu(cm, "Uyku", () => Process.Start(new ProcessStartInfo("rundll32.exe", "powrprof.dll,SetSuspendState 0,1,0") { CreateNoWindow = true, UseShellExecute = false }));
            AddMenu(cm, "Yeniden Başlat", () => Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 0") { CreateNoWindow = true, UseShellExecute = false }));
            AddMenu(cm, "Bilgisayarı Kapat", () => Process.Start(new ProcessStartInfo("shutdown.exe", "/s /t 0") { CreateNoWindow = true, UseShellExecute = false }));
            cm.Items.Add(new Separator());
            AddMenu(cm, "ElmaDesk'ten Çık", () => Application.Current.Shutdown());
            cm.PlacementTarget = this;
            cm.Placement = PlacementMode.Bottom;
            cm.HorizontalOffset = 8;
            cm.IsOpen = true;
        }

        private void OpenControlMenu()
        {
            var cm = new ContextMenu();
            AddMenu(cm, "📶 Wi-Fi Ayarları", () => Native.Launch("ms-settings:network-wifi"));
            AddMenu(cm, "🔷 Bluetooth Ayarları", () => Native.Launch("ms-settings:bluetooth"));
            AddMenu(cm, "🔊 Ses Ayarları", () => Native.Launch("ms-settings:sound"));
            AddMenu(cm, "☀ Ekran Ayarları", () => Native.Launch("ms-settings:display"));
            cm.Items.Add(new Separator());
            AddMenu(cm, "Tema: Sıvı Cam", () => { ElmaApp.Instance.Config.Theme = "glass"; ElmaApp.Instance.ApplyConfigEverywhere(); });
            AddMenu(cm, "Tema: Koyu", () => { ElmaApp.Instance.Config.Theme = "dark"; ElmaApp.Instance.ApplyConfigEverywhere(); });
            AddMenu(cm, "Tema: Açık", () => { ElmaApp.Instance.Config.Theme = "light"; ElmaApp.Instance.ApplyConfigEverywhere(); });
            cm.PlacementTarget = this;
            cm.Placement = PlacementMode.Bottom;
            cm.HorizontalOffset = Width - 220;
            cm.IsOpen = true;
        }

        private static void AddMenu(ContextMenu cm, string header, Action act)
        {
            var mi = new MenuItem { Header = header };
            mi.Click += (s, e) => act();
            cm.Items.Add(mi);
        }

        public void ApplyThemeAndConfig()
        {
            string t = ElmaApp.Instance.Config.Theme;
            _bar.Background = Theme.GlassBg(t);
            _bar.BorderBrush = Theme.BorderBrush(t);
            var fg = Theme.TextMain(t);
            Foreground = fg;
            _activeAppText.Foreground = fg;
            _clockText.Foreground = fg;
            _batteryText.Foreground = fg;
            _cpuText.Foreground = Theme.TextMuted(t);
            _ramText.Foreground = Theme.TextMuted(t);
            _sysMonPanel.Visibility = ElmaApp.Instance.Config.ShowSystemMonitor ? Visibility.Visible : Visibility.Collapsed;
            UpdateForegroundTree(_bar, fg);
        }

        private static void UpdateForegroundTree(DependencyObject parent, WpfBrush fg)
        {
            int c = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < c; i++)
            {
                var ch = VisualTreeHelper.GetChild(parent, i);
                if (ch is Button) ((Button)ch).Foreground = fg;
                UpdateForegroundTree(ch, fg);
            }
        }

        private void UpdateLive()
        {
            var now = DateTime.Now;
            string[] days = { "Paz", "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt" };
            string[] months = { "Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara" };
            string fmt = ElmaApp.Instance.Config.ShowSeconds ? "HH:mm:ss" : "HH:mm";
            _clockText.Text = string.Format("{0} {1} {2} {3}", now.Day, months[now.Month - 1], days[(int)now.DayOfWeek], now.ToString(fmt));

            if (now.Second % 2 == 0)
            {
                _activeAppText.Text = Native.GetForegroundAppTitle();
                _cpuText.Text = "CPU %" + Native.GetCpuPercent();
                _ramText.Text = "RAM %" + Native.GetRamPercent();
                var bat = Native.GetBattery();
                _batteryText.Text = bat.Item1.HasValue ? ((bat.Item2 ? "⚡" : "🔋") + " %" + bat.Item1.Value) : "";
            }
        }
    }

    public class DockWindow : Window
    {
        private Border _pill;
        private StackPanel _itemsPanel;
        private Border _tooltip;
        private TextBlock _tooltipText;
        private DispatcherTimer _runningTimer;
        private readonly List<Tuple<PinnedApp, Ellipse, ScaleTransform>> _entries = new List<Tuple<PinnedApp, Ellipse, ScaleTransform>>();

        public DockWindow()
        {
            Title = "ElmaDesk Dock";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = WpfBrushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;

            var grid = new Grid { Margin = new Thickness(16, 36, 16, 10) };

            _tooltip = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 4, 10, 4),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, -32, 0, 0),
                Visibility = Visibility.Hidden,
                IsHitTestVisible = false,
                BorderThickness = new Thickness(1)
            };
            _tooltipText = new TextBlock { FontSize = 12, FontWeight = FontWeights.Medium };
            _tooltip.Child = _tooltipText;

            _pill = new Border
            {
                CornerRadius = new CornerRadius(20),
                Padding = new Thickness(12, 8, 12, 8),
                BorderThickness = new Thickness(1),
                Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 6, Opacity = 0.45, Color = Colors.Black }
            };
            _itemsPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom };
            _pill.Child = _itemsPanel;

            grid.Children.Add(_pill);
            grid.Children.Add(_tooltip);
            Content = grid;

            Rebuild();

            _runningTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            _runningTimer.Tick += (s, e) => UpdateRunningDots();
            _runningTimer.Start();
            UpdateRunningDots();

            SizeChanged += (s, e) => Reposition();
        }

        private void Reposition()
        {
            Left = (SystemParameters.PrimaryScreenWidth - ActualWidth) / 2.0;
            Top = SystemParameters.WorkArea.Bottom - ActualHeight + 4;
        }

        public void Rebuild()
        {
            string t = ElmaApp.Instance.Config.Theme;
            int size = ElmaApp.Instance.Config.DockSize;
            _pill.Background = Theme.GlassBg(t);
            _pill.BorderBrush = Theme.BorderBrush(t);
            _tooltip.Background = Theme.SurfaceBg(t);
            _tooltip.BorderBrush = Theme.BorderBrush(t);
            _tooltipText.Foreground = Theme.TextMain(t);

            _itemsPanel.Children.Clear();
            _entries.Clear();

            var apps = ElmaApp.Instance.Config.PinnedApps;
            for (int i = 0; i < apps.Count; i++)
            {
                var app = apps[i];
                if (app.Id == "trash" && i > 0)
                {
                    _itemsPanel.Children.Add(new Border
                    {
                        Width = 1,
                        Height = size * 0.7,
                        Background = Theme.BorderBrush(t),
                        Margin = new Thickness(6, 0, 6, 8),
                        VerticalAlignment = VerticalAlignment.Bottom
                    });
                }

                var sp = new StackPanel
                {
                    Orientation = Orientation.Vertical,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(4, 0, 4, 0),
                    Cursor = Cursors.Hand,
                    RenderTransformOrigin = new WpfPoint(0.5, 1.0)
                };
                var scale = new ScaleTransform(1, 1);
                sp.RenderTransform = scale;

                var iconTile = BuildIconTile(app, size);
                var dot = new Ellipse { Width = 5, Height = 5, Margin = new Thickness(0, 4, 0, 0), Fill = WpfBrushes.Transparent };

                sp.Children.Add(iconTile);
                sp.Children.Add(dot);

                int idx = i;
                sp.MouseEnter += (s, e) =>
                {
                    _tooltipText.Text = app.Name;
                    _tooltip.Visibility = Visibility.Visible;
                    if (ElmaApp.Instance.Config.DockMagnification) AnimateHover(idx);
                };
                sp.MouseLeave += (s, e) =>
                {
                    _tooltip.Visibility = Visibility.Hidden;
                    AnimateReset();
                };
                sp.MouseLeftButtonUp += (s, e) => ElmaApp.Instance.OpenTarget(app.Target);
                sp.MouseRightButtonUp += (s, e) => ShowContextMenu(app);

                _itemsPanel.Children.Add(sp);
                _entries.Add(Tuple.Create(app, dot, scale));
            }
            UpdateRunningDots();
            Dispatcher.BeginInvoke(new Action(Reposition), DispatcherPriority.Loaded);
        }

        private UIElement BuildIconTile(PinnedApp app, int size)
        {
            var realIcon = Native.ExtractIconImage(app.Target);
            if (realIcon != null)
            {
                return new System.Windows.Controls.Image
                {
                    Source = realIcon,
                    Width = size,
                    Height = size,
                    Stretch = Stretch.Uniform
                };
            }
            var c = Theme.FromHex(app.ColorHex ?? "#2563EB");
            var b = new Border
            {
                Width = size,
                Height = size,
                CornerRadius = new CornerRadius(size * 0.24),
                Background = new LinearGradientBrush(c, WpfColor.FromRgb((byte)(c.R * 0.65), (byte)(c.G * 0.65), (byte)(c.B * 0.65)), 45),
                Child = new TextBlock
                {
                    Text = string.IsNullOrEmpty(app.Symbol) ? app.Name.Substring(0, 1) : app.Symbol,
                    FontSize = size * 0.44,
                    Foreground = WpfBrushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            return b;
        }

        private void AnimateHover(int hoveredIdx)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                int dist = Math.Abs(i - hoveredIdx);
                double target = dist == 0 ? 1.32 : (dist == 1 ? 1.14 : 1.0);
                var anim = new DoubleAnimation(target, TimeSpan.FromMilliseconds(120));
                _entries[i].Item3.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
                _entries[i].Item3.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
            }
        }

        private void AnimateReset()
        {
            var anim = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(140));
            foreach (var item in _entries)
            {
                item.Item3.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
                item.Item3.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
            }
        }

        private void UpdateRunningDots()
        {
            try
            {
                var running = new HashSet<string>(Process.GetProcesses().Select(p => p.ProcessName), StringComparer.OrdinalIgnoreCase);
                var dotBrush = Theme.TextMain(ElmaApp.Instance.Config.Theme);
                foreach (var item in _entries)
                {
                    bool active = !string.IsNullOrEmpty(item.Item1.ProcessName) && running.Contains(item.Item1.ProcessName);
                    item.Item2.Fill = active ? dotBrush : WpfBrushes.Transparent;
                }
            }
            catch { }
        }

        private void ShowContextMenu(PinnedApp app)
        {
            var cm = new ContextMenu();
            var mOpen = new MenuItem { Header = "Aç" };
            mOpen.Click += (s, e) => ElmaApp.Instance.OpenTarget(app.Target);
            cm.Items.Add(mOpen);

            if (app.Id == "trash")
            {
                var mEmpty = new MenuItem { Header = "Çöp Sepetini Boşalt" };
                mEmpty.Click += (s, e) => Native.SHEmptyRecycleBin(IntPtr.Zero, null, 1);
                cm.Items.Add(mEmpty);
            }

            if (app.Id != "settings")
            {
                var mRem = new MenuItem { Header = "Dock'tan Kaldır" };
                mRem.Click += (s, e) =>
                {
                    ElmaApp.Instance.Config.PinnedApps.RemoveAll(a => a.Id == app.Id);
                    ElmaApp.Instance.ApplyConfigEverywhere();
                };
                cm.Items.Add(mRem);
            }

            cm.Items.Add(new Separator());
            var mSet = new MenuItem { Header = "ElmaDesk Ayarları…" };
            mSet.Click += (s, e) => ElmaApp.Instance.ShowSettings();
            cm.Items.Add(mSet);
            cm.IsOpen = true;
        }
    }

    public class SpotlightWindow : Window
    {
        private Border _card;
        private TextBox _input;
        private ListBox _list;
        private List<InstalledApp> _current = new List<InstalledApp>();

        private static readonly List<InstalledApp> WinPages = new List<InstalledApp>
        {
            new InstalledApp { Name = "ElmaDesk Ayarları", Target = "elmadesk:settings", Category = "ElmaDesk" },
            new InstalledApp { Name = "Ekran Ayarları", Target = "ms-settings:display", Category = "Windows Ayarı" },
            new InstalledApp { Name = "Ses Ayarları", Target = "ms-settings:sound", Category = "Windows Ayarı" },
            new InstalledApp { Name = "Wi-Fi ve Ağ", Target = "ms-settings:network-wifi", Category = "Windows Ayarı" },
            new InstalledApp { Name = "Bluetooth ve Aygıtlar", Target = "ms-settings:bluetooth", Category = "Windows Ayarı" },
            new InstalledApp { Name = "Güç ve Pil", Target = "ms-settings:powersleep", Category = "Windows Ayarı" },
            new InstalledApp { Name = "Yüklü Uygulamalar", Target = "ms-settings:appsfeatures", Category = "Windows Ayarı" },
            new InstalledApp { Name = "Windows Update", Target = "ms-settings:windowsupdate", Category = "Windows Ayarı" },
        };

        public SpotlightWindow()
        {
            Title = "ElmaDesk Spotlight";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = WpfBrushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            Width = 620;
            Height = 420;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            _card = new Border
            {
                CornerRadius = new CornerRadius(18),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(12),
                Effect = new DropShadowEffect { BlurRadius = 32, ShadowDepth = 10, Opacity = 0.5, Color = Colors.Black }
            };

            var dock = new DockPanel();
            var top = new Border { BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(16, 12, 16, 12) };
            var row = new DockPanel();
            row.Children.Add(new TextBlock { Text = "🔍", FontSize = 18, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
            _input = new TextBox
            {
                FontSize = 18,
                Background = WpfBrushes.Transparent,
                BorderThickness = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _input.TextChanged += (s, e) => RefreshResults();
            row.Children.Add(_input);
            top.Child = row;
            DockPanel.SetDock(top, System.Windows.Controls.Dock.Top);
            dock.Children.Add(top);

            var footer = new TextBlock
            {
                Text = "↑↓ Gezin  ·  Enter Aç  ·  Esc Kapat  ·  Alt+Boşluk",
                FontSize = 11.5,
                Margin = new Thickness(16, 8, 16, 10)
            };
            DockPanel.SetDock(footer, System.Windows.Controls.Dock.Bottom);
            dock.Children.Add(footer);

            _list = new ListBox
            {
                Background = WpfBrushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(8),
                FontSize = 14
            };
            _list.MouseDoubleClick += (s, e) => RunSelected();
            dock.Children.Add(_list);

            _card.Child = dock;
            Content = _card;

            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) { Hide(); e.Handled = true; }
                else if (e.Key == Key.Down && _list.Items.Count > 0) { _list.SelectedIndex = Math.Min(_list.SelectedIndex + 1, _list.Items.Count - 1); e.Handled = true; }
                else if (e.Key == Key.Up && _list.Items.Count > 0) { _list.SelectedIndex = Math.Max(_list.SelectedIndex - 1, 0); e.Handled = true; }
                else if (e.Key == Key.Enter) { RunSelected(); e.Handled = true; }
            };
            Deactivated += (s, e) => Hide();

            ApplyTheme();
        }

        public void OpenAndFocus()
        {
            ApplyTheme();
            _input.Text = "";
            RefreshResults();
            Show();
            Activate();
            _input.Focus();
        }

        public void ApplyTheme()
        {
            string t = ElmaApp.Instance.Config.Theme;
            _card.Background = Theme.SurfaceBg(t);
            _card.BorderBrush = Theme.BorderBrush(t);
            var fg = Theme.TextMain(t);
            Foreground = fg;
            _input.Foreground = fg;
            _input.CaretBrush = fg;
            _list.Foreground = fg;
        }

        private void RefreshResults()
        {
            string q = (_input.Text ?? "").Trim();
            _current.Clear();

            string calc = TryCalc(q);
            if (calc != null)
                _current.Add(new InstalledApp { Name = "= " + calc, Target = "copy:" + calc, Category = "Hesap Makinesi (Kopyala)" });

            var all = WinPages.Concat(ElmaApp.Instance.InstalledApps);
            var matched = string.IsNullOrEmpty(q)
                ? all.Take(8)
                : all.Where(a => a.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0).Take(8);
            _current.AddRange(matched);

            if (!string.IsNullOrEmpty(q))
                _current.Add(new InstalledApp { Name = "Google'da \"" + q + "\" ara", Target = "https://www.google.com/search?q=" + Uri.EscapeDataString(q), Category = "Web Araması" });

            _list.Items.Clear();
            foreach (var item in _current)
                _list.Items.Add(string.Format("{0}   —   {1}", item.Name, item.Category));
            if (_list.Items.Count > 0) _list.SelectedIndex = 0;
        }

        private void RunSelected()
        {
            if (_list.SelectedIndex < 0 || _list.SelectedIndex >= _current.Count) return;
            var item = _current[_list.SelectedIndex];
            Hide();
            if (item.Target.StartsWith("copy:"))
            {
                try { Clipboard.SetText(item.Target.Substring(5)); } catch { }
                return;
            }
            ElmaApp.Instance.OpenTarget(item.Target);
        }

        private static string TryCalc(string expr)
        {
            if (string.IsNullOrWhiteSpace(expr)) return null;
            string s = expr.Replace(",", ".");
            if (!s.Any(c => c == '+' || c == '-' || c == '*' || c == '/')) return null;
            if (!s.All(c => char.IsDigit(c) || "+-*/(). ".Contains(c))) return null;
            try
            {
                var dt = new System.Data.DataTable();
                var v = dt.Compute(s, "");
                return v != null ? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) : null;
            }
            catch { return null; }
        }
    }

    public class SettingsWindow : Window
    {
        private Border _shell;
        private StackPanel _content;
        private string _tab = "appearance";

        public SettingsWindow()
        {
            Title = "ElmaDesk Ayarları";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = WpfBrushes.Transparent;
            Width = 780;
            Height = 540;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            BuildShell();
            ApplyTheme();
            RenderTab();
        }

        private void BuildShell()
        {
            _shell = new Border
            {
                CornerRadius = new CornerRadius(16),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(12),
                Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 8, Opacity = 0.45, Color = Colors.Black }
            };

            var root = new DockPanel();

            // Titlebar
            var titleBar = new Border { Height = 44, Padding = new Thickness(14, 0, 14, 0), BorderThickness = new Thickness(0, 0, 0, 1) };
            titleBar.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
            var tbGrid = new Grid();
            var lights = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            lights.Children.Add(MakeLight("#FF5F57", "Kapat", () => Hide()));
            lights.Children.Add(MakeLight("#FEBC2E", "Küçült", () => WindowState = WindowState.Minimized));
            lights.Children.Add(MakeLight("#28C840", "ElmaDesk", () => { }));
            tbGrid.Children.Add(lights);
            tbGrid.Children.Add(new TextBlock
            {
                Text = "ElmaDesk — Türkçe Masaüstü Ayarları",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            titleBar.Child = tbGrid;
            DockPanel.SetDock(titleBar, System.Windows.Controls.Dock.Top);
            root.Children.Add(titleBar);

            // Sidebar
            var side = new StackPanel { Width = 195, Margin = new Thickness(10, 12, 10, 12) };
            side.Children.Add(MakeNav("🎨  Görünüm", "appearance"));
            side.Children.Add(MakeNav("🧩  Dock ve Uygulamalar", "dock"));
            side.Children.Add(MakeNav("🧭  Menü Çubuğu", "menubar"));
            side.Children.Add(MakeNav("⚙  Sistem", "system"));
            DockPanel.SetDock(side, System.Windows.Controls.Dock.Left);
            root.Children.Add(side);

            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(18, 16, 22, 18) };
            _content = new StackPanel();
            scroll.Content = _content;
            root.Children.Add(scroll);

            _shell.Child = root;
            Content = _shell;
        }

        private Button MakeLight(string hex, string tip, Action act)
        {
            var b = new Button
            {
                Width = 13,
                Height = 13,
                Margin = new Thickness(0, 0, 8, 0),
                Background = new SolidColorBrush(Theme.FromHex(hex)),
                BorderThickness = new Thickness(0),
                ToolTip = tip,
                Cursor = Cursors.Hand
            };
            b.Template = CreateCircleTemplate();
            b.Click += (s, e) => act();
            return b;
        }

        private static ControlTemplate CreateCircleTemplate()
        {
            var tpl = new ControlTemplate(typeof(Button));
            var ell = new FrameworkElementFactory(typeof(Ellipse));
            ell.SetBinding(Shape.FillProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            tpl.VisualTree = ell;
            return tpl;
        }

        private Button MakeNav(string label, string key)
        {
            var b = new Button
            {
                Content = label,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(0, 0, 0, 4),
                Background = WpfBrushes.Transparent,
                BorderThickness = new Thickness(0),
                FontSize = 13.5,
                Cursor = Cursors.Hand
            };
            b.Click += (s, e) => { _tab = key; RenderTab(); };
            return b;
        }

        public void ApplyTheme()
        {
            string t = ElmaApp.Instance.Config.Theme;
            _shell.Background = Theme.SurfaceBg(t);
            _shell.BorderBrush = Theme.BorderBrush(t);
            Foreground = Theme.TextMain(t);
            RenderTab();
        }

        private void RenderTab()
        {
            if (_content == null) return;
            _content.Children.Clear();
            var cfg = ElmaApp.Instance.Config;
            string t = cfg.Theme;
            var fg = Theme.TextMain(t);
            var muted = Theme.TextMuted(t);

            Action<string> addTitle = (txt) => _content.Children.Add(new TextBlock { Text = txt, FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = fg, Margin = new Thickness(0, 0, 0, 14) });

            if (_tab == "appearance")
            {
                addTitle("Görünüm");
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 12) };
                foreach (var pair in new[] { Tuple.Create("glass", "Sıvı Cam"), Tuple.Create("dark", "Koyu"), Tuple.Create("light", "Açık") })
                {
                    var btn = MakeActionBtn(pair.Item2, cfg.Theme == pair.Item1);
                    btn.Margin = new Thickness(0, 0, 8, 0);
                    string key = pair.Item1;
                    btn.Click += (s, e) => { cfg.Theme = key; ElmaApp.Instance.ApplyConfigEverywhere(); };
                    row.Children.Add(btn);
                }
                _content.Children.Add(new TextBlock { Text = "Menü çubuğu, Dock ve Spotlight penceresi için tema seçin:", Foreground = muted, Margin = new Thickness(0, 0, 0, 6) });
                _content.Children.Add(row);
            }
            else if (_tab == "dock")
            {
                addTitle("Dock ve Uygulamalar");

                var sizeLabel = new TextBlock { Text = "Simge Boyutu: " + cfg.DockSize + " px", Foreground = fg, Margin = new Thickness(0, 0, 0, 6) };
                var slider = new Slider { Minimum = 36, Maximum = 68, Value = cfg.DockSize, IsSnapToTickEnabled = true, TickFrequency = 2, Margin = new Thickness(0, 0, 0, 14) };
                slider.ValueChanged += (s, e) => { cfg.DockSize = (int)e.NewValue; sizeLabel.Text = "Simge Boyutu: " + cfg.DockSize + " px"; ElmaApp.Instance.ApplyConfigEverywhere(); };
                _content.Children.Add(sizeLabel);
                _content.Children.Add(slider);

                var cbMag = new CheckBox { Content = "Fare ile üzerine gelince simgeleri büyüt (Magnification)", IsChecked = cfg.DockMagnification, Foreground = fg, Margin = new Thickness(0, 0, 0, 16) };
                cbMag.Click += (s, e) => { cfg.DockMagnification = cbMag.IsChecked == true; ElmaApp.Instance.ApplyConfigEverywhere(); };
                _content.Children.Add(cbMag);

                _content.Children.Add(new TextBlock { Text = "Bilgisayardan Dock'a Uygulama Ekle", FontWeight = FontWeights.SemiBold, Foreground = fg, Margin = new Thickness(0, 6, 0, 6) });
                var filter = new TextBox { Height = 30, Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 0, 0, 8) };
                var appList = new StackPanel();
                Action refresh = () =>
                {
                    appList.Children.Clear();
                    string q = (filter.Text ?? "").Trim();
                    foreach (var app in ElmaApp.Instance.InstalledApps.Where(a => string.IsNullOrEmpty(q) || a.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0).Take(10))
                    {
                        var r = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
                        var add = MakeActionBtn("Dock'a Ekle", true);
                        add.Padding = new Thickness(10, 4, 10, 4);
                        var captured = app;
                        add.Click += (s, e) =>
                        {
                            var trash = cfg.PinnedApps.FirstOrDefault(a => a.Id == "trash");
                            cfg.PinnedApps.RemoveAll(a => a.Id == "trash");
                            cfg.PinnedApps.Add(new PinnedApp { Id = "app-" + DateTime.Now.Ticks, Name = captured.Name, Target = captured.Target, ProcessName = captured.Name, ColorHex = "#2563EB", Symbol = "★" });
                            if (trash != null) cfg.PinnedApps.Add(trash);
                            ElmaApp.Instance.ApplyConfigEverywhere();
                        };
                        DockPanel.SetDock(add, System.Windows.Controls.Dock.Right);
                        r.Children.Add(add);
                        r.Children.Add(new TextBlock { Text = app.Name, Foreground = fg, VerticalAlignment = VerticalAlignment.Center });
                        appList.Children.Add(r);
                    }
                };
                filter.TextChanged += (s, e) => refresh();
                refresh();
                _content.Children.Add(filter);
                _content.Children.Add(appList);
            }
            else if (_tab == "menubar")
            {
                addTitle("Menü Çubuğu");
                var cbShow = new CheckBox { Content = "Üst menü çubuğunu göster", IsChecked = cfg.ShowMenuBar, Foreground = fg, Margin = new Thickness(0, 0, 0, 10) };
                cbShow.Click += (s, e) => { cfg.ShowMenuBar = cbShow.IsChecked == true; ElmaApp.Instance.ApplyConfigEverywhere(); };
                _content.Children.Add(cbShow);

                var cbMon = new CheckBox { Content = "Canlı CPU ve RAM göstergesi", IsChecked = cfg.ShowSystemMonitor, Foreground = fg, Margin = new Thickness(0, 0, 0, 10) };
                cbMon.Click += (s, e) => { cfg.ShowSystemMonitor = cbMon.IsChecked == true; ElmaApp.Instance.ApplyConfigEverywhere(); };
                _content.Children.Add(cbMon);

                var cbSec = new CheckBox { Content = "Saatte saniyeyi göster", IsChecked = cfg.ShowSeconds, Foreground = fg, Margin = new Thickness(0, 0, 0, 10) };
                cbSec.Click += (s, e) => { cfg.ShowSeconds = cbSec.IsChecked == true; ElmaApp.Instance.ApplyConfigEverywhere(); };
                _content.Children.Add(cbSec);
            }
            else if (_tab == "system")
            {
                addTitle("Sistem");
                var cbAuto = new CheckBox { Content = "Windows açılışında ElmaDesk'i otomatik başlat", IsChecked = cfg.AutoStart, Foreground = fg, Margin = new Thickness(0, 0, 0, 16) };
                cbAuto.Click += (s, e) => { cfg.AutoStart = cbAuto.IsChecked == true; ElmaApp.Instance.ApplyConfigEverywhere(); };
                _content.Children.Add(cbAuto);

                var sp = new StackPanel { Orientation = Orientation.Horizontal };
                var bSpot = MakeActionBtn("Spotlight'ı Aç (Alt+Boşluk)", true);
                bSpot.Margin = new Thickness(0, 0, 8, 0);
                bSpot.Click += (s, e) => ElmaApp.Instance.ToggleSpotlight();
                sp.Children.Add(bSpot);

                var bReset = MakeActionBtn("Ayarları Sıfırla", false);
                bReset.Margin = new Thickness(0, 0, 8, 0);
                bReset.Click += (s, e) =>
                {
                    var def = AppConfig.CreateDefault();
                    cfg.Theme = def.Theme; cfg.DockSize = def.DockSize; cfg.DockMagnification = def.DockMagnification;
                    cfg.ShowMenuBar = def.ShowMenuBar; cfg.ShowSystemMonitor = def.ShowSystemMonitor; cfg.ShowSeconds = def.ShowSeconds;
                    cfg.PinnedApps = def.PinnedApps;
                    ElmaApp.Instance.ApplyConfigEverywhere();
                };
                sp.Children.Add(bReset);

                var bQuit = MakeActionBtn("ElmaDesk'ten Çık", false);
                bQuit.Click += (s, e) => Application.Current.Shutdown();
                sp.Children.Add(bQuit);
                _content.Children.Add(sp);
            }
        }

        private Button MakeActionBtn(string text, bool primary)
        {
            return new Button
            {
                Content = text,
                Padding = new Thickness(14, 7, 14, 7),
                Background = primary ? Theme.AccentBrush() : new SolidColorBrush(WpfColor.FromArgb(40, 128, 128, 128)),
                Foreground = primary ? WpfBrushes.White : Theme.TextMain(ElmaApp.Instance.Config.Theme),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
        }
    }
}
