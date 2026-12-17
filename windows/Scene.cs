using Microsoft.Web.WebView2.Core;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace OrAI;

internal sealed partial class Scene(CoreWebView2Controller controller, Screen screen, bool secondary) : IDisposable
{
    internal Screen Monitor { get; set; } = screen;
    internal nint Surface { get; private set; }
    internal bool Ready { get; private set; }
    internal bool Paused { get; private set; }
    private (bool, bool)? sent;
    private CoreWebView2 Web => controller.CoreWebView2;
    private const string Host = "orai.example";
    private bool closed;

    internal void Load(string view, string language, Action<JsonElement> message, Action failure)
    {
        var url = $"https://{Host}/index.html?desktop=1&desktopView={view}&lang={language}" + (secondary ? "&secondary=1" : "");
        Web.SetVirtualHostNameToFolderMapping(Host, Path.Combine(AppContext.BaseDirectory, "web"),
            CoreWebView2HostResourceAccessKind.Deny);
        Web.Settings.AreDefaultContextMenusEnabled = false;
        Web.Settings.AreBrowserAcceleratorKeysEnabled = false;
        Web.Settings.IsZoomControlEnabled = false;
        Web.Settings.IsStatusBarEnabled = false;
        Web.NavigationStarting += (_, e) => e.Cancel = e.Uri != url;
        Web.NewWindowRequested += (_, e) => {
            e.Handled = true;
            if (e.IsUserInitiated && e.Uri == "https://open-meteo.com/")
                Process.Start(new ProcessStartInfo(e.Uri) { UseShellExecute = true });
        };
        Web.WebMessageReceived += (_, e) => {
            if (closed || e.Source != url) return;
            using var data = JsonDocument.Parse(e.WebMessageAsJson);
            var root = data.RootElement;
            if (!root.TryGetProperty("type", out var kind)) return;
            if (kind.GetString() == "ready") { Ready = true; sent = null; }
            message(root);
        };
        Web.NavigationCompleted += (_, e) => { if (!closed && !e.IsSuccess) failure(); };
        Web.ProcessFailed += (_, e) => {
            if (!closed && e.ProcessFailedKind is CoreWebView2ProcessFailedKind.BrowserProcessExited
                or CoreWebView2ProcessFailedKind.RenderProcessExited) failure();
        };
        Web.Navigate(url);
    }

    internal void Send(string command)
    {
        if (Ready && !closed) _ = Web.ExecuteScriptAsync("window.__oraiDesktop?." + command);
    }

    internal void UpdateVisibility(bool paused, bool otherVisible)
    {
        Paused = paused;
        if (!Ready || sent == (paused, otherVisible)) return;
        sent = (paused, otherVisible);
        Send($"setRenderPaused({(paused ? "true" : "false")},{(otherVisible ? "true" : "false")})");
    }

    internal void Resize(Size size)
    {
        if (closed || size.IsEmpty) return;
        controller.Bounds = new Rectangle(Point.Empty, size);
        controller.NotifyParentWindowPositionChanged();
    }

    internal void ShowControls(Form form)
    {
        if (controller.ParentWindow != form.Handle) controller.ParentWindow = form.Handle;
        Resize(form.ClientSize);
        controller.IsVisible = true;
        RemoveSurface();
        Send("setDesktopMode('control')");
        controller.MoveFocus(CoreWebView2MoveFocusReason.Programmatic);
    }

    internal bool Attach(Desktop.Layer layer)
    {
        nint next = Desktop.CreateSurface(layer, Monitor.Bounds);
        if (next == 0) return false;
        try { controller.ParentWindow = next; }
        catch (Exception ex) when (ex is COMException or ArgumentException)
        {
            Desktop.DestroyWindow(next);
            return false;
        }
        RemoveSurface();
        Surface = next;
        Resize(Monitor.Bounds.Size);
        controller.IsVisible = true;
        return true;
    }

    private void RemoveSurface()
    {
        if (Surface != 0 && Desktop.IsWindow(Surface)) Desktop.DestroyWindow(Surface);
        Surface = 0;
    }

    public void Dispose()
    {
        closed = true;
        controller.Close();
        RemoveSurface();
    }
}
