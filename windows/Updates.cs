using Microsoft.Win32;
using System.Diagnostics;
using System.Net.Http;

namespace OrAI;

internal sealed partial class Program
{
    private readonly ToolStripMenuItem updates = new();
    private readonly System.Windows.Forms.Timer updateClock = new() { Interval = 3600000 };
    private static readonly HttpClient client = new() { MaxResponseContentBufferSize = 1024, Timeout = TimeSpan.FromSeconds(20) };
    private bool downloading;
    private void UpdateLabel() => updates.Text = updates.Enabled ? Tr("Tikrinti atnaujinimus") :
        downloading ? Tr("Atsisiunčiama...") : Tr("Tikrinama...");

    private async Task CheckUpdate(bool manual)
    {
        if (quitting || !updates.Enabled) return;
        try
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (!manual && Registry.GetValue(Root,"CheckedAt",null) is long last && now-last is >= 0 and < 86400) return;
            updates.Enabled = false;
            UpdateLabel();
            string text = await client.GetStringAsync(ReleaseInfo.Feed);
            var info = ReleaseInfo.Parse(text);
            if (quitting) return;
            Registry.SetValue(Root,"CheckedAt",now,RegistryValueKind.QWord);
            if (info.Build <= typeof(Program).Assembly.GetName().Version!.Revision)
            {
                if (manual) MessageBox.Show(Tr("Įdiegta naujausia versija."), "orAI");
                return;
            }
            var install = new TaskDialogButton(Tr("Atnaujinti"));
            var later = new TaskDialogButton(Tr("Vėliau"));
            var answer = TaskDialog.ShowDialog(new TaskDialogPage {
                Caption = "orAI", Heading = Tr("Yra nauja „orAI“ versija") + " " + info.Version,
                Text = Tr("Programa atsisiųs naują versiją ir pasileis iš naujo. Nustatymai išliks."),
                AllowCancel = true, Buttons = { install, later }, DefaultButton = later
            });
            if (answer != install || quitting) return;
            downloading = true;
            UpdateLabel();
            tray.ShowBalloonTip(3000, "orAI", Tr("Atsisiunčiama..."), ToolTipIcon.Info);
            string current = Environment.ProcessPath!;
            string staged = current + "." + Guid.NewGuid().ToString("N") + ".download";
            try {
                using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
                using var response = await client.GetAsync(info.Download, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                response.EnsureSuccessStatusCode();
                using var input = await response.Content.ReadAsStreamAsync(timeout.Token);
                await info.SaveChecked(input, staged, timeout.Token);
                if (quitting) return;
                ReleaseInfo.Replace(current, staged, () => {
                    var start = new ProcessStartInfo(current) { UseShellExecute = false };
                    start.ArgumentList.Add("--updated");
                    start.ArgumentList.Add(Environment.ProcessId.ToString());
                    if (Process.Start(start) is null) throw new IOException();
                });
                quitting = true;
                Close();
            } finally { try { File.Delete(staged); } catch (IOException) {} catch (UnauthorizedAccessException) {} }
        }
        catch (Exception)
        {
            if (quitting) return;
            if (downloading) {
                var releases = new TaskDialogButton(Tr("Atverti leidimus"));
                if (TaskDialog.ShowDialog(new TaskDialogPage {
                    Caption = "orAI", Heading = Tr("Nepavyko įdiegti atnaujinimo. Atsisiųskite jį iš „GitHub“."),
                    AllowCancel = true, Buttons = { releases, new TaskDialogButton(Tr("Uždaryti")) }
                }) == releases) {
                    try { Process.Start(new ProcessStartInfo("https://github.com/gedasmeskunas-AI/orAI/releases") { UseShellExecute=true }); }
                    catch (System.ComponentModel.Win32Exception) {}
                }
            } else if (manual) MessageBox.Show(Tr("Nepavyko patikrinti atnaujinimų. Bandykite dar kartą vėliau."),"orAI");
        }
        finally
        {
            if (!quitting) { downloading = false; updates.Enabled = true; UpdateLabel(); }
        }
    }
}
