using System.Drawing.Drawing2D;
using Microsoft.Web.WebView2.Core;

namespace UhcAsciiWallpapers;

internal static class Program
{
    private const string MutexName = "Global\\UHC_ASCII_Wallpapers_Windows_SingleInstance";

    [STAThread]
    private static void Main(string[] args)
    {
        using var mutex = new Mutex(true, MutexName, out bool isNew);
        if (!isNew)
        {
            MessageBox.Show(
                "UHC ASCII Wallpapers is already running in the system tray.",
                "UHC ASCII Wallpapers",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        bool startMinimized = args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));
        Application.Run(new WallpaperAppContext(startMinimized));
    }
}

internal sealed class WallpaperAppContext : ApplicationContext
{
    private readonly AppSettings _settings;
    private readonly Icon _appIcon;
    private readonly NotifyIcon _tray;
    private readonly System.Windows.Forms.Timer _fullscreenTimer;
    private WallpaperHostForm? _wallpaperForm;
    private SettingsForm? _settingsForm;
    private CoreWebView2Environment? _env;
    private readonly ToolStripMenuItem _pauseMenuItem;

    public WallpaperAppContext(bool startMinimized)
    {
        _settings = AppSettings.Load();
        _appIcon = CreateAppIcon();

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open UHC Settings", null, (_, _) => ShowSettings());
        menu.Items.Add("Random Wallpaper", null, (_, _) => PickRandomTheme());
        _pauseMenuItem = new ToolStripMenuItem(_settings.Paused ? "Resume Wallpaper" : "Pause Wallpaper", null, (_, _) => TogglePause());
        menu.Items.Add(_pauseMenuItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit UHC Wallpapers", null, (_, _) => ExitApp());

        _tray = new NotifyIcon
        {
            Icon = _appIcon,
            Text = "UHC ASCII Wallpapers",
            ContextMenuStrip = menu,
            Visible = true
        };
        _tray.DoubleClick += (_, _) => ShowSettings();

        _fullscreenTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _fullscreenTimer.Tick += (_, _) =>
        {
            if (_wallpaperForm == null || _wallpaperForm.IsDisposed) return;
            bool pause = _settings.AutoPauseFullscreen &&
                         DesktopWorker.IsFullscreenAppActive(_settingsForm?.Handle ?? IntPtr.Zero);
            _wallpaperForm.SetFullscreenPaused(pause);
        };

        _ = InitializeAsync(startMinimized);
    }

    private async Task InitializeAsync(bool startMinimized)
    {
        try
        {
            string userData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "UHC-ASCII-Wallpapers", "WebView2");
            Directory.CreateDirectory(userData);
            _env = await CoreWebView2Environment.CreateAsync(null, userData);

            _wallpaperForm = new WallpaperHostForm(_env, _settings);
            _wallpaperForm.Show();

            _settingsForm = new SettingsForm(_env, _settings, _appIcon, OnSettingsUpdated, ExitApp);
            if (!startMinimized)
            {
                _settingsForm.Show();
            }

            _fullscreenTimer.Start();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Failed to start WebView2 runtime.\nMake sure Microsoft Edge WebView2 Runtime is installed.\n\n" + ex.Message,
                "UHC ASCII Wallpapers",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            ExitApp();
        }
    }

    private void OnSettingsUpdated(AppSettings updated)
    {
        _settings.Theme = updated.Theme;
        _settings.Glyphs = updated.Glyphs;
        _settings.Scale = updated.Scale;
        _settings.Intensity = updated.Intensity;
        _settings.Speed = updated.Speed;
        _settings.Fps = updated.Fps;
        _settings.Paused = updated.Paused;
        _settings.AutoPauseFullscreen = updated.AutoPauseFullscreen;
        _settings.StartWithWindows = updated.StartWithWindows;
        _settings.Favorites = updated.Favorites;

        _pauseMenuItem.Text = _settings.Paused ? "Resume Wallpaper" : "Pause Wallpaper";
        _wallpaperForm?.UpdateSettings(_settings);
    }

    private void ShowSettings()
    {
        if (_settingsForm == null || _settingsForm.IsDisposed) return;
        _settingsForm.Show();
        if (_settingsForm.WindowState == FormWindowState.Minimized)
            _settingsForm.WindowState = FormWindowState.Normal;
        _settingsForm.Activate();
        _settingsForm.PushSettings();
    }

    private void TogglePause()
    {
        _settings.Paused = !_settings.Paused;
        _settings.Save();
        _pauseMenuItem.Text = _settings.Paused ? "Resume Wallpaper" : "Pause Wallpaper";
        _wallpaperForm?.UpdateSettings(_settings);
        _settingsForm?.PushSettings();
    }

    private static readonly string[] FeaturedRandomPool =
    {
        "milkyway", "quasar", "pulsar", "pillars", "binarybh", "supernova", "dyson",
        "wormhole", "colliding", "comet", "exoplanet", "asteroids", "cyberrain",
        "northernpeaks", "warpdrive", "voidportal", "biolumabyss", "solarstorm",
        "aurora", "blackhole", "galaxy", "nebula", "cybergrid", "tokyonight"
    };

    private void PickRandomTheme()
    {
        var choices = FeaturedRandomPool.Where(id => id != _settings.Theme).ToArray();
        _settings.Theme = choices[Random.Shared.Next(choices.Length)];
        _settings.Save();
        _wallpaperForm?.UpdateSettings(_settings);
        _settingsForm?.PushSettings();
    }

    private void ExitApp()
    {
        _fullscreenTimer.Stop();
        _tray.Visible = false;
        _tray.Dispose();

        if (_settingsForm != null && !_settingsForm.IsDisposed)
        {
            _settingsForm.ForceClose();
            _settingsForm.Dispose();
        }
        if (_wallpaperForm != null && !_wallpaperForm.IsDisposed)
        {
            _wallpaperForm.Close();
            _wallpaperForm.Dispose();
        }

        DesktopWorker.RefreshDesktop();
        _appIcon.Dispose();
        ExitThread();
    }

    private static Icon CreateAppIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var bg = new LinearGradientBrush(new Rectangle(0, 0, 32, 32), Color.FromArgb(12, 16, 36), Color.FromArgb(30, 22, 64), 45f);
            g.FillEllipse(bg, 1, 1, 30, 30);
            using var pen = new Pen(Color.FromArgb(110, 232, 255), 2f);
            g.DrawEllipse(pen, 2, 2, 28, 28);
            using var font = new Font("Consolas", 9.5f, FontStyle.Bold);
            using var brush = new SolidBrush(Color.FromArgb(240, 250, 255));
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("UHC", font, brush, new RectangleF(0, 1, 32, 31), sf);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }
}
