// Run only in a disposable Windows CI session with a clean profile.
import assert from 'node:assert/strict';
import { spawn, execFileSync } from 'node:child_process';
import { setTimeout as wait } from 'node:timers/promises';
import { chromium } from 'playwright-core';

assert.equal(process.env.GITHUB_ACTIONS, 'true');
assert.equal(process.platform, 'win32');
const exe = 'windows/bin/Release/net10.0-windows/win-x64/publish/orAI.exe';
async function launch(expected, next, port) {
  const app = spawn(exe, [], {
    env: { ...process.env, WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS: '--enable-logging=stderr --remote-debugging-port=' + port },
  });
  app.stdout.on('data', data => console.log(String(data)));
  app.stderr.on('data', data => console.error(String(data)));
  let browser;
  try {
    const address = 'http://127.0.0.1:' + port;
    for (let i = 0; i < 40; i++) {
      assert.equal(app.exitCode, null, 'orAI exited during startup');
      const pages = await fetch(address + '/json/list').then(r => r.json()).catch(() => []);
      if (pages.some(p => p.url.startsWith('https://orai.example/'))) break;
      await wait(500);
    }
    browser = await chromium.connectOverCDP(address, { timeout: 10000 });
    const page = browser.contexts().flatMap(c => c.pages()).find(p => p.url.startsWith('https://orai.example/'));
    assert.ok(page, 'WebView2 did not open the bundled page');
    page.setDefaultTimeout(15000);
    const picker = page.locator('.language-picker select');
    assert.equal(await picker.inputValue(), expected);
    await page.getByText(expected === 'en' ? 'Weather lab' : 'Orų laboratorija', { exact: true }).click();
    await page.locator('.preset-card').first().click();
    await picker.selectOption(next);
    await page.getByText(next === 'lt' ? 'Mikseris' : 'Mixer', { exact: true }).click();
    await page.getByText(next === 'lt' ? 'Pianinas' : 'Piano', { exact: true }).waitFor();
    await page.waitForFunction(code => document.documentElement.lang === code, next);
    await wait(500);
    const key = execFileSync('reg.exe', ['query', 'HKCU\\Software\\orAI', '/v', 'Language'], { encoding: 'utf8' });
    assert.ok(key.trim().endsWith(next), 'Native preference was not saved');
    console.log('PASS WebView2, forecast controls, preset, mixer and persisted language', expected, '->', next);
    if (next === 'en') {
      await page.locator('.desktop-exit-btn').click();
      await wait(1800);
      assert.equal(app.exitCode, null);
      console.log('Desktop mode:', await page.locator('.desktop-exit-btn').count() ? 'window fallback' : 'wallpaper');
    }
  } catch (error) {
    // Show any native startup message in the job log before stopping our test instance.
    execFileSync('powershell.exe', ['-NoProfile', '-Command', `
      Add-Type -AssemblyName UIAutomationClient
      Add-Type -AssemblyName UIAutomationTypes
      $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ProcessIdProperty, [int]${app.pid})
      $root = [System.Windows.Automation.AutomationElement]::RootElement
      $windows = $root.FindAll([System.Windows.Automation.TreeScope]::Children, $condition)
      foreach ($window in $windows) {
        $window.Current.Name
        $controls = $window.FindAll([System.Windows.Automation.TreeScope]::Descendants,
          [System.Windows.Automation.Condition]::TrueCondition)
        $controls | Select-Object -First 24 | ForEach-Object { $_.Current.Name }
      }
      Get-Process -Name orAI,msedgewebview2 -ErrorAction SilentlyContinue | Select-Object ProcessName,Id,MainWindowTitle
      exit 0
    `], { stdio: 'inherit' });
    throw error;
  } finally {
    await browser?.close().catch(() => {});
    if (app.exitCode == null) app.kill();
    await wait(1500);
  }
}
await launch('en', 'lt', 19343);
await launch('lt', 'en', 19344);
