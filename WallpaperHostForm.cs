using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;

namespace UhcAsciiWallpapers;

internal sealed class WallpaperHostForm : Form
{
    private readonly WebView2 _webView = new() { Dock = DockStyle.Fill };
    private readonly CoreWebView2Environment _env;
    private AppSettings _settings;
    private bool _ready;
    private bool _fullscreenPaused;

    public WallpaperHostForm(CoreWebView2Environment env, AppSettings settings)
    {
        _env = env;
        _settings = settings;

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        BackColor = Color.FromArgb(4, 4, 14);
        StartPosition = FormStartPosition.Manual;
        var bounds = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
        Bounds = bounds;

        Controls.Add(_webView);
        Load += OnLoad;
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
    }

    private async void OnLoad(object? sender, EventArgs e)
    {
        DesktopWorker.AttachToDesktop(this);

        await _webView.EnsureCoreWebView2Async(_env);
        var core = _webView.CoreWebView2;
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.IsZoomControlEnabled = false;

        string wwwroot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        core.SetVirtualHostNameToFolderMapping("uhc.local", wwwroot, CoreWebView2HostResourceAccessKind.Allow);

        core.NavigationCompleted += (_, _) =>
        {
            _ready = true;
            PushState();
        };

        core.Navigate("https://uhc.local/wallpaper.html");
    }

    private void OnDisplayChanged(object? sender, EventArgs e)
    {
        if (IsDisposed) return;
        BeginInvoke(() => DesktopWorker.AttachToDesktop(this));
    }

    public void UpdateSettings(AppSettings settings)
    {
        _settings = settings;
        PushState();
    }

    public void SetFullscreenPaused(bool paused)
    {
        if (_fullscreenPaused == paused) return;
        _fullscreenPaused = paused;
        PushState();
    }

    private void PushState()
    {
        if (!_ready || _webView.CoreWebView2 == null || IsDisposed) return;
        string payload = System.Text.Json.JsonSerializer.Serialize(new
        {
            type = "settings",
            theme = _settings.Theme,
            glyphs = _settings.Glyphs,
            scale = _settings.Scale,
            intensity = _settings.Intensity,
            speed = _settings.Speed,
            fps = _settings.Fps,
            paused = _settings.Paused || _fullscreenPaused
        });
        _webView.CoreWebView2.PostWebMessageAsJson(payload);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            _webView.Dispose();
        }
        base.Dispose(disposing);
    }
}
