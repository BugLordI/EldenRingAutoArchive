using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Win32;

namespace AutoArchiveNext;

public sealed class MainWindow : Window
{
    private const string Entry = "https://app.autoarchive.local/index.html";
    private readonly WebView2 browser = new() { AllowExternalDrop = false };
    private readonly string dataRoot;
    private readonly ArchiveSession session;
    private WindowKeys? keys;
    private bool ready;
    private readonly IntPtr handle;

    public MainWindow(string dataRoot)
    {
        this.dataRoot = dataRoot;
        Title = "AutoArchive Next";
        MinWidth = 688;
        MinHeight = 388;
        Width = Math.Min(1108, SystemParameters.WorkArea.Width);
        Height = Math.Min(768, SystemParameters.WorkArea.Height);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowStyle = WindowStyle.None;
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 0,
            ResizeBorderThickness = new Thickness(4),
            GlassFrameThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false
        });
        Content = browser;
        browser.Margin = new Thickness(4);
        session = new ArchiveSession(dataRoot, Post, ApplySettings, () => WindowState == WindowState.Maximized);
        SetTheme(session.Settings.Theme);
        handle = new WindowInteropHelper(this).EnsureHandle();
        Loaded += Start;
        StateChanged += (_, _) =>
        {
            var maximized = WindowState == WindowState.Maximized;
            browser.Margin = new Thickness(maximized ? 0 : 4);
            Post(new { type = "window", maximized });
        };
    }

    private async void Start(object sender, RoutedEventArgs args)
    {
        Loaded -= Start;
        try
        {
            var webRoot = Path.Combine(AppContext.BaseDirectory, "web");
            if (!File.Exists(Path.Combine(webRoot, "index.html")))
                throw new FileNotFoundException("缺少 web 目录或入口文件，请使用完整的发布目录。");

            var options = new CoreWebView2EnvironmentOptions(
                "--disable-features=AutofillAiWalletPrivatePasses,AutofillAmbientAutofill");
            var environment = await CoreWebView2Environment.CreateAsync(
                userDataFolder: Path.Combine(dataRoot, "WebView2"), options: options);
            await browser.EnsureCoreWebView2Async(environment);
            var view = browser.CoreWebView2;
            view.Settings.AreHostObjectsAllowed = false;
            view.Settings.IsPasswordAutosaveEnabled = false;
            view.Settings.IsGeneralAutofillEnabled = false;
            view.Settings.AreBrowserAcceleratorKeysEnabled = false;
            view.Settings.AreDefaultContextMenusEnabled = false;
            view.Settings.AreDevToolsEnabled = false;
            view.Settings.IsZoomControlEnabled = false;
            view.Settings.IsStatusBarEnabled = false;
            view.SetVirtualHostNameToFolderMapping("app.autoarchive.local", webRoot, CoreWebView2HostResourceAccessKind.Deny);
            view.SetVirtualHostNameToFolderMapping("images.autoarchive.local", Path.Combine(dataRoot, "images"),
                CoreWebView2HostResourceAccessKind.DenyCors);
            view.NavigationStarting += (_, e) => e.Cancel = e.Uri != Entry;
            view.NewWindowRequested += (_, e) => e.Handled = true;
            view.WebMessageReceived += Receive;
            keys = new WindowKeys(handle, session.QuickBackup);
            ready = true;
            view.Navigate(Entry);
        }
        catch (Exception ex)
        {
            Content = new TextBlock
            {
                Text = $"无法打开 AutoArchive Next，请检查 Microsoft WebView2 运行时及应用文件。\n{ex.Message}",
                Foreground = session.Settings.Theme == "dark" ? Brushes.White : Brushes.Black,
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(36)
            };
            WindowChrome.SetWindowChrome(this, null);
            WindowStyle = WindowStyle.SingleBorderWindow;
        }
    }

    private void SetTheme(string theme)
    {
        var dark = theme == "dark";
        var color = dark ? Color.FromRgb(16, 16, 19) : Color.FromRgb(248, 247, 242);
        Background = new SolidColorBrush(color);
        browser.DefaultBackgroundColor = System.Drawing.Color.FromArgb(color.R, color.G, color.B);
        Icon = new DrawingImage(new GeometryDrawing(new SolidColorBrush(dark
                ? Color.FromRgb(227, 252, 99) : Color.FromRgb(181, 62, 22)), null,
            Geometry.Parse("M1 27 L13 4 H19 L7 27 Z M11 27 L21 8 L24 14 L17 27 Z M21 27 L26 18 L31 27 Z")));
    }

    private string ApplySettings(Preferences settings)
    {
        SetTheme(settings.Theme);
        return keys!.Register(settings.Key);
    }

    private void Post(object message)
    {
        if (ready)
            browser.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(message, ArchiveSession.Json));
    }

    private sealed record Request(int Id, string Method, JsonElement Data);

    private async void Receive(object? sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        if (args.Source != Entry) return;
        Request? request = null;
        try
        {
            request = JsonSerializer.Deserialize<Request>(args.WebMessageAsJson, ArchiveSession.Json);
            if (request == null) return;
            object? result = request.Method switch
            {
                "window" => WindowAction(request.Data.GetProperty("action").GetString()),
                "browse" => Browse(request.Data.GetProperty("kind").GetString()),
                _ => await session.Execute(request.Method, request.Data)
            };
            Post(new { type = "response", id = request.Id, result });
        }
        catch (Exception ex)
        {
            Post(new { type = "response", id = request?.Id, error = ex.Message });
        }
    }

    private string Browse(string? kind)
    {
        if (kind is "save" or "path")
        {
            var dialog = new OpenFolderDialog { Title = kind == "save" ? "选择游戏存档目录" : "选择备份目录" };
            return dialog.ShowDialog(this) == true ? dialog.FolderName : "";
        }
        if (kind is not ("cover" or "exe")) throw new ArgumentException("未知的文件类型。");
        var file = new OpenFileDialog
        {
            Title = kind == "cover" ? "选择游戏封面" : "选择游戏程序",
            Filter = kind == "cover" ? "图片文件|*.jpg;*.jpeg;*.png;*.bmp" : "游戏程序|*.exe"
        };
        if (file.ShowDialog(this) != true) return "";
        return kind == "cover" ? session.Games.ImportCover(file.FileName) : file.FileName;
    }

    private object? WindowAction(string? action)
    {
        switch (action)
        {
            case "max":
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                break;
            case "min": WindowState = WindowState.Minimized; break;
            case "close": Close(); break;
            case "drag":
                // WebView2 是独立的子窗口，拖动交给 Windows 处理吸附、跨屏和最大化还原。
                ReleaseCapture();
                SendMessage(handle, 0x00A1, 2, (nint)GetMessagePos());
                break;
        }
        return null;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (session.Busy)
        {
            e.Cancel = true;
            Post(new { type = "alert", error = "正在写入存档，请等待操作完成后再退出。" });
        }
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        ready = false;
        session.Stop();
        keys?.Dispose();
        browser.Dispose();
        base.OnClosed(e);
    }

    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern uint GetMessagePos();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);
}
