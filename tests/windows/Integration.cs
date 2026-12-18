// Included only with -p:TestDesktop=true on a disposable Windows runner.

namespace OrAI;

internal sealed partial class Scene
{
    internal Task<string> Evaluate(string script) => Web.ExecuteScriptAsync(script);
}

internal sealed partial class Program
{
    partial void OnControlsReady() => _ = CheckLanguages();

    private async Task CheckLanguages()
    {
        string log = Path.Combine(Path.GetTempPath(), "orAI-test.txt");
        void Check(string item, bool ok)
        {
            if (!ok) throw new InvalidOperationException(item);
            File.AppendAllText(log, "PASS " + item + Environment.NewLine);
        }
        async Task<bool> Until(string expression)
        {
            for (int i = 0; i < 60; i++)
            {
                if (await main!.Evaluate("Boolean(" + expression + ")") == "true") return true;
                await Task.Delay(150);
            }
            return false;
        }
        try
        {
            Check("Update menu", updates.Enabled ? updates.Text == "Check for updates" : updates.Text == "Checking...");
            string running = Environment.ProcessPath!;
            string staged = running + ".test";
            File.Copy(running, staged);
            try { ReleaseInfo.Replace(running, staged, () => throw new IOException("test")); }
            catch (IOException) {}
            Check("Running EXE rollback", File.Exists(running) && File.Exists(staged));
            ReleaseInfo.Replace(running,staged,()=>{});
            Check("Running EXE replacement", File.Exists(running) && !File.Exists(staged));
            const string selector = "document.querySelector('.language-picker select')";
            Check("English on first launch", await Until(selector + "?.value === 'en'") && quit.Text == "Quit orAI");
            await main!.Evaluate("document.querySelectorAll('.dock-tab')[2].click()");
            Check("Weather lab", await Until("document.querySelector('.preset-card')"));
            await main.Evaluate("document.querySelector('.preset-card').click()");
            Check("Preset", await Until("document.querySelector('.preset-card.is-active')"));
            await main.Evaluate("document.querySelectorAll('.dock-tab')[1].click()");
            Check("Mixer", await Until("document.body.innerText.includes('Piano')"));
            await main.Evaluate("(() => {const s = " + selector + "; s.value='lt'; s.dispatchEvent(new Event('change',{bubbles:true}));})()");
            Check("Lithuanian mixer", await Until("document.body.innerText.includes('Pianinas')"));
            await Task.Delay(400);
            Check("Lithuanian tray", languages.Text == "Kalba" && quit.Text == "Išeiti iš orAI");
            ((ToolStripMenuItem)languages.DropDownItems[0]).PerformClick();
            Check("Tray to English", await Until("document.documentElement.lang === 'en'"));
            ((ToolStripMenuItem)languages.DropDownItems[1]).PerformClick();
            Check("Tray to Lithuanian", await Until("document.documentElement.lang === 'lt'"));
            await Task.Delay(400);
            Check("Saved preference", language == "lt" && quit.Text == "Išeiti iš orAI");
            Switch(true);
            File.AppendAllText(log, "Desktop mode: " + (controls ? "window fallback" : "wallpaper") + Environment.NewLine);
            // Exercise the real WebView2 reparenting path when Explorer is available.
            if (controls) await main.Evaluate("window.__oraiDesktop.setDesktopMode('wallpaper-center')");
            Check("Adaptive weather text", await Until("document.querySelector('.desktop-center-temp[data-ink]')"));
            Check("No gray backdrop", await Until("getComputedStyle(document.querySelector('.desktop-center-overlay'),'::before').content === 'none'"));
            Switch(false);
            bool restored = await Until(selector + "?.value === 'lt'");
            if (!restored)
                File.AppendAllText(log, "After switch: " + await main.Evaluate("[document.visibilityState,document.documentElement.lang," + selector + "?.value,document.body.innerText.slice(0,160)]") + Environment.NewLine);
            Check("Return to controls", restored);
            File.AppendAllText(log, "COMPLETE" + Environment.NewLine);
        }
        catch (Exception e) { File.AppendAllText(log, "FAIL " + e); }
        finally { quitting = true; Close(); }
    }
}
