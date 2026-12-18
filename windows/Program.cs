using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using System.Diagnostics;
using System.Text.Json;

namespace OrAI;

internal sealed partial class Program : Form
{
    private const string Root = @"HKEY_CURRENT_USER\Software\orAI";
    private const string Startup = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private static readonly string[] Views = ["wallpaper-clean", "wallpaper-center", "wallpaper-hud"];
    private static readonly Dictionary<string, string> English = ReadLabels();
    private static Dictionary<string, string> ReadLabels()
    {
        using var stream = typeof(Program).Assembly.GetManifestResourceStream("orAI.en.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!;
    }

    private string language = Registry.GetValue(Root, "Language", null) as string == "lt" ? "lt" : "en";
    private string Tr(string text) => language == "en" ? English.GetValueOrDefault(text, text) : text;
    private readonly ToolStripMenuItem languages = new();
    private readonly ToolStripMenuItem startup = new();
    private readonly ToolStripMenuItem live = new();
    private readonly ToolStripMenuItem quit = new();
    private bool playing;
    private readonly NotifyIcon tray = new();
    private readonly ToolStripMenuItem toggle = new();
    private readonly ToolStripMenuItem audio = new();
    private readonly ToolStripMenuItem monitors = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 900 };
    private readonly List<Scene> mirrors = [];
    private Scene? main;
    private CoreWebView2Environment? environment;
    private Desktop.Layer? layer;
    private string view = Registry.GetValue(Root, "View", null) as string ?? Views[1];
    private string? snapshot;
    private bool controls = true, quitting, changing, locked, refresh, attachFailed;
    private readonly EventWaitHandle activate;
    private readonly bool startHidden;

    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--updated" && int.TryParse(args[1],out int pid) && pid>0)
        {
            try { using var previous = Process.GetProcessById(pid); previous.WaitForExit(15000); }
            catch (ArgumentException) {}
            catch (System.ComponentModel.Win32Exception) {}
        }
        using var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\orAI.Control", out bool first);
        if (!first) { signal.Set(); return; }
        ApplicationConfiguration.Initialize();
        try
        {
            using var form = new Program(signal, args.Contains("--background"));
            Application.ThreadException += (_, e) => form.Fail(e.Exception.Message);
            Application.Run(form);
        }
        catch (Exception e) { MessageBox.Show(e.Message, "orAI"); }
    }

    private Program(EventWaitHandle signal, bool background)
    {
        activate = signal;
        startHidden = background;
        if (!Views.Contains(view)) view = Views[1];
        Text = "orAI";
        Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        BackColor = Color.FromArgb(9, 14, 24);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new(680, 460);
        tray.Icon = Icon;
        tray.Text = "orAI";
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) Switch(controls && WindowState != FormWindowState.Minimized); };
        tray.ContextMenuStrip = MenuForTray();
        Localize();
        tray.Visible = true;
        timer.Tick += (_, _) => TickDesktop();
        Resize += (_, _) => { if (controls && WindowState != FormWindowState.Minimized) main?.Resize(ClientSize); };
        Move += (_, _) => { if (controls) main?.Resize(ClientSize); };
    }

    private ContextMenuStrip MenuForTray()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add(toggle);
        toggle.Click += (_, _) => Switch(controls);
        menu.Items.Add(audio);
        audio.Click += (_, _) => main?.Send("togglePlay()");
        live.Click += (_, _) => main?.Send("selectLiveWeather()");
        menu.Items.Add(live);
        foreach (var (code, name) in new[] { ("en", "English"), ("lt", "Lietuvių") })
        {
            var choice = new ToolStripMenuItem(name) { Tag = code };
            choice.Click += (_, _) => ChooseLanguage(code);
            languages.DropDownItems.Add(choice);
        }
        menu.Items.Add(languages);
        menu.Items.Add(new ToolStripSeparator());
        monitors.Checked = Registry.GetValue(Root, "All", 0) is 1;
        monitors.Click += (_, _) => {
            monitors.Checked = !monitors.Checked;
            Registry.SetValue(Root, "All", monitors.Checked ? 1 : 0);
            refresh = true;
        };
        menu.Items.Add(monitors);
        string command = $"\"{Environment.ProcessPath!}\" --background";
        startup.Checked = Registry.GetValue(@"HKEY_CURRENT_USER\" + Startup, "orAI", null) as string == command;
        startup.Click += (_, _) => {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(Startup);
                if (startup.Checked) key.DeleteValue("orAI", false);
                else key.SetValue("orAI", command);
                startup.Checked = !startup.Checked;
            }
            catch (Exception e) { MessageBox.Show(e.Message, "orAI"); }
        };
        menu.Items.Add(startup);
        updates.Click += async (_, _) => await CheckUpdate(true);
        menu.Items.Add(updates);
        menu.Items.Add(new ToolStripSeparator());
        quit.Click += (_, _) => { quitting = true; Close(); };
        menu.Items.Add(quit);
        return menu;
    }

    private void ChooseLanguage(string? code)
    {
        if (code is not ("en" or "lt") || language == code) return;
        language = code;
        Registry.SetValue(Root, "Language", language);
        Localize();
        main?.Send($"setLanguage('{language}')");
        foreach (var mirror in mirrors) mirror.Send($"setLanguage('{language}')");
    }

    private void Localize()
    {
        if (main?.Ready == true) Text = language == "lt" ? "orAI - Valdymas" : "orAI - Controls";
        toggle.Text = Tr(controls ? "Rodyti darbalaukį" : "Atverti valdymą");
        audio.Text = Tr(playing ? "Sustabdyti garsą" : "Groti atmosferą");
        live.Text = Tr("Dabartiniai orai");
        languages.Text = Tr("Kalba");
        foreach (ToolStripMenuItem choice in languages.DropDownItems)
            choice.Checked = choice.Tag as string == language;
        monitors.Text = Tr("Rodyti visuose ekranuose");
        startup.Text = Tr("Paleisti prisijungus prie „Windows“");
        UpdateLabel();
        quit.Text = Tr("Išeiti iš orAI");
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (Desktop.RegisterHotKey(Handle, 1, 0x4006, (int)Keys.O))
            toggle.ShortcutKeyDisplayString = "Ctrl + Shift + O";
        SystemEvents.SessionSwitch += SessionChanged;
        SystemEvents.DisplaySettingsChanged += ScreensChanged;
        try
        {
            string profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "orAI", "WebView2");
            var options = new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required --disable-features=CalculateNativeWinOcclusion");
            environment = await CoreWebView2Environment.CreateAsync(null, profile, options);
            if (quitting) return;
            main = await CreateScene(Screen.PrimaryScreen!, false);
            if (quitting) { main.Dispose(); return; }
            main.Resize(ClientSize);
            main.Load(view, language, Receive, WebFailure);
            updateClock.Tick += async (_, _) => await CheckUpdate(false);
            updateClock.Start();
            _ = CheckUpdate(false);
            await Task.Delay(TimeSpan.FromSeconds(30));
            if (!quitting && !main.Ready) Fail(Tr("Per 30 s nepavyko paleisti sąsajos. Patikrinkite „WebView2“ ir paleiskite programą iš naujo."));
        }
        catch (WebView2RuntimeNotFoundException)
        {
            if (MessageBox.Show(Tr("Programai reikia „Microsoft Edge WebView2 Runtime“. Atidaryti „Microsoft“ atsisiuntimo puslapį?"),
                "orAI", MessageBoxButtons.YesNo) == DialogResult.Yes)
                Process.Start(new ProcessStartInfo("https://developer.microsoft.com/microsoft-edge/webview2/") { UseShellExecute = true });
            quitting = true;
            Close();
        }
        catch (Exception ex) { Fail(ex.Message); }
    }

    private async Task<Scene> CreateScene(Screen screen, bool secondary)
    {
        var controller = await environment!.CreateCoreWebView2ControllerAsync(Handle);
        controller.IsVisible = !secondary;
        return new Scene(controller, screen, secondary);
    }

    // The test project supplies this hook. It is compiled out of release builds.
    partial void OnControlsReady();

    private void Receive(JsonElement data)
    {
        switch (data.GetProperty("type").GetString())
        {
            case "ready":
                BeginInvoke(() => {
                    if (quitting) return;
                    timer.Start();
                    Switch(startHidden);
                    Localize();
                    refresh = true;
                    OnControlsReady();
                });
                break;
            case "language":
                ChooseLanguage(data.GetProperty("language").GetString());
                break;
            case "state":
                playing = data.GetProperty("isPlaying").GetBoolean();
                audio.Text = Tr(playing ? "Sustabdyti garsą" : "Groti atmosferą");
                var city = data.GetProperty("locationName").GetString();
                tray.Text = city?.Length is > 0 and < 50 ? $"orAI · {city}" : "orAI";
                break;
            case "setDesktopView":
                string? next = data.GetProperty("view").GetString();
                if (next != null && Views.Contains(next)) Registry.SetValue(Root, "View", view = next);
                break;
            case "exitControl":
                BeginInvoke(() => Switch(true));
                break;
            case "syncSecondary":
                snapshot = data.GetProperty("snapshot").GetRawText();
                foreach (var mirror in mirrors) mirror.Send($"applySyncedState({snapshot})");
                break;
        }
    }

    private void Switch(bool wallpaper)
    {
        if (quitting || main?.Ready != true) return;
        if (wallpaper)
        {
            main.Monitor = Screen.PrimaryScreen!;
            layer = Desktop.Locate();
            if (layer is { } target && main.Attach(target))
            {
                attachFailed = false;
                controls = false;
                toggle.Text = Tr("Atverti valdymą");
                main.Send($"setDesktopMode('{view}')");
                Hide();
                Visibility();
                return;
            }
            attachFailed = true;
            tray.ShowBalloonTip(6000, "orAI", Tr("Nepavyko įjungti darbalaukio fono. Valdymas liko lange."), ToolTipIcon.Warning);
        }
        controls = true;
        toggle.Text = Tr("Rodyti darbalaukį");
        Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Maximized;
        Activate();
        main.ShowControls(this);
        Visibility();
    }

    private async void TickDesktop()
    {
        if (quitting || changing || main == null) return;
        try
        {
            changing = true;
            if (activate.WaitOne(0)) Switch(false);
            if (refresh || (!controls && !Desktop.IsWindow(main.Surface)) || mirrors.Any(m => !Desktop.IsWindow(m.Surface)))
            {
                refresh = false;
                foreach (var mirror in mirrors) mirror.Dispose();
                mirrors.Clear();
                if (!controls) Switch(true);
                if (monitors.Checked && Screen.AllScreens.Length > 1 && (layer = Desktop.Locate()) is { } target)
                {
                    foreach (var screen in Screen.AllScreens.Where(s => !s.Primary))
                    {
                        var copy = await CreateScene(screen, true);
                        if (quitting || !copy.Attach(target)) { copy.Dispose(); break; }
                        mirrors.Add(copy);
                        copy.Load("clean", language, _ => {
                            if (snapshot != null) copy.Send($"applySyncedState({snapshot})");
                            Visibility();
                        }, WebFailure);
                    }
                }
            }
            Visibility();
        }
        finally { changing = false; }
    }

    private void Visibility()
    {
        if (main == null || quitting) return;
        var windows = layer is { } target && (!controls || mirrors.Count > 0)
            ? Desktop.CoveringWindows(target) : [];
        foreach (var mirror in mirrors)
            mirror.UpdateVisibility(locked || Coverage.Covered(mirror.Monitor.WorkingArea, windows), false);
        bool covered = controls ? WindowState == FormWindowState.Minimized : Coverage.Covered(main.Monitor.WorkingArea, windows);
        main.UpdateVisibility(locked || covered, mirrors.Any(m => !m.Paused));
    }

    private void SessionChanged(object sender, SessionSwitchEventArgs e)
    {
        if (!quitting) BeginInvoke(() => {
            if (e.Reason == SessionSwitchReason.SessionLock) locked = true;
            if (e.Reason == SessionSwitchReason.SessionUnlock) locked = false;
            Visibility();
        });
    }
    private void ScreensChanged(object? sender, EventArgs e) => refresh = true;
    protected override void WndProc(ref Message msg)
    {
        if (msg.Msg == 0x0312 && msg.WParam == 1) Switch(controls);
        base.WndProc(ref msg);
    }

    private void WebFailure() => BeginInvoke(() => Fail(Tr("Nepavyko įkelti vaizdo. Paleiskite programą iš naujo.")));
    private void Fail(string message)
    {
        if (quitting) return;
        quitting = true;
        MessageBox.Show(message, "orAI", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Close();
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!quitting && !attachFailed && e.CloseReason == CloseReason.UserClosing && controls && main?.Ready == true)
        {
            e.Cancel = true;
            BeginInvoke(() => Switch(true));
            return;
        }
        quitting = true;
        updateClock.Dispose();
        timer.Dispose();
        SystemEvents.SessionSwitch -= SessionChanged;
        SystemEvents.DisplaySettingsChanged -= ScreensChanged;
        Desktop.UnregisterHotKey(Handle, 1);
        tray.Visible = false;
        tray.ContextMenuStrip?.Dispose();
        tray.Dispose();
        foreach (var mirror in mirrors) mirror.Dispose();
        main?.Dispose();
        base.OnFormClosing(e);
    }
}
