using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace UhcAsciiWallpapers;

internal sealed class SettingsForm : Form
{
    private readonly WebView2 _webView = new() { Dock = DockStyle.Fill };
    private readonly CoreWebView2Environment _env;
    private AppSettings _settings;
    private readonly Action<AppSettings> _onSettingsChanged;
    private readonly Action _onExitRequested;
    private bool _ready;
    private bool _allowRealClose;

    internal void ForceClose()
    {
        _allowRealClose = true;
        Close();
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public SettingsForm(
        CoreWebView2Environment env,
        AppSettings settings,
        Icon appIcon,
        Action<AppSettings> onSettingsChanged,
        Action onExitRequested)
    {
        _env = env;
        _settings = settings;
        _onSettingsChanged = onSettingsChanged;
        _onExitRequested = onExitRequested;

        Text = "UHC ASCII Wallpapers — Settings";
        Icon = appIcon;
        Width = 1080;
        Height = 720;
        MinimumSize = new Size(780, 520);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(10, 12, 22);

        Controls.Add(_webView);
        Load += OnLoad;
        FormClosing += OnFormClosing;
    }

    private async void OnLoad(object? sender, EventArgs e)
    {
        try
        {
            int dark = 1;
            // Enable dark title bar on Windows 10 1903+ (attr 20) and older Win10 builds (attr 19)
            DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int));
            DwmSetWindowAttribute(Handle, 19, ref dark, sizeof(int));
        }
        catch { }

        await _webView.EnsureCoreWebView2Async(_env);
        var core = _webView.CoreWebView2;
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.IsStatusBarEnabled = false;

        string wwwroot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        core.SetVirtualHostNameToFolderMapping("uhc.local", wwwroot, CoreWebView2HostResourceAccessKind.Allow);

        core.WebMessageReceived += OnWebMessage;
        core.NavigationCompleted += (_, _) =>
        {
            _ready = true;
            PushSettings();
        };

        core.Navigate("https://uhc.local/settings.html");
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!_allowRealClose && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
        }
    }

    public void PushSettings()
    {
        if (!_ready || _webView.CoreWebView2 == null || IsDisposed) return;
        string msg = JsonSerializer.Serialize(new
        {
            type = "sync",
            settings = _settings
        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        _webView.CoreWebView2.PostWebMessageAsJson(msg);
    }

    private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var root = doc.RootElement;
            string? type = root.TryGetProperty("type", out var t) ? t.GetString() : null;

            if (type == "update" && root.TryGetProperty("settings", out var s))
            {
                var next = JsonSerializer.Deserialize<AppSettings>(s.GetRawText(),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (next != null)
                {
                    next.Normalize();
                    bool autostartChanged = next.StartWithWindows != _settings.StartWithWindows;
                    _settings = next;
                    _settings.Save();
                    if (autostartChanged) DesktopWorker.SetStartWithWindows(_settings.StartWithWindows);
                    _onSettingsChanged(_settings);
                }
            }
            else if (type == "minimizeToTray")
            {
                Hide();
            }
            else if (type == "exit")
            {
                _onExitRequested();
            }
        }
        catch { }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _webView.Dispose();
        base.Dispose(disposing);
    }
}
