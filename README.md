<div align="center">
  <img src="docs/bruma.png" width="80" height="80" alt="" />
  <h1>Bruma</h1>
  <p>A taskbar, media island and desktop pet for Windows 11</p>
  <p><a href="CHANGELOG.md">3.7.1</a> · x64 · .NET Framework 4.8 · <a href="LICENSE">GPL-3.0-only</a></p>
  <p>
    <strong>English</strong> · <a href="README.es.md">Español</a> · <a href="docs/quick-start.md#ru">Русский</a> · <a href="docs/quick-start.md#pl">Polski</a> · <a href="docs/quick-start.md#pt">Português</a> · <a href="docs/quick-start.md#ko">한국어</a> · <a href="docs/quick-start.md#ja">日本語</a> · <a href="docs/quick-start.md#zh">简体中文</a>
  </p>
</div>

> [!WARNING]
> **Microsoft Defender Antivirus** quarantined `Bruma.exe` from Bruma 3.3 as a Trojan on one PC. That report concerns an earlier version. A false positive has not been confirmed.
>
> If Defender flags your download, **leave it in quarantine and do not run it**. Bruma is open source. You can [inspect the 3.7.1 source](https://github.com/akaizxi/bruma/tree/v3.7.1) and [check the file hashes](SECURITY.md).

<p align="center">
    <strong><a href="https://github.com/akaizxi/bruma/releases/download/v3.7.1/Bruma-3.7.1-win-x64.zip">Download Bruma for Windows x64 (portable ZIP)</a></strong>
    &nbsp;·&nbsp; <a href="https://github.com/akaizxi/bruma/releases/download/v3.7.1/SHA256SUMS.txt">SHA-256</a>
    &nbsp;·&nbsp; <a href="https://github.com/akaizxi/bruma/releases/tag/v3.7.1">Release notes</a>
  </p>

Keep the Windows taskbar and add a pet, or turn on the Bruma taskbar, media clock, island and widgets together. Preview a layout over your windows before you save it.

![Pet settings and desktop modules in Bruma](docs/desktop.png)

## Run Bruma

1. Download the [portable ZIP](https://github.com/akaizxi/bruma/releases/download/v3.7.1/Bruma-3.7.1-win-x64.zip) for Windows 11 x64 with .NET Framework 4.8. GitHub’s **Code → Download ZIP** option gives you the source files.
2. Extract the entire folder and run `Bruma.exe`. The portable build is unsigned.
3. Pick a language from **EN**, enable the components you want, then select **Preview** and **Confirm**.

Open Bruma again from the tray. If you linked a browser extension in a previous version, unlink it in the old folder before moving Bruma. Follow the [browser setup](browser/README.txt) to reconnect. Use **Ctrl + Alt + F11** or `Restore.cmd` to exit and restore the Windows taskbar.

## Set up your desktop

- **Taskbar** groups windows by app on your primary monitor. Hover over an icon to pick a window and click the strip after the clock to show the desktop. [Taskbar shortcuts](docs/Shortcuts.txt)
- **Island and media clock** share the active media session. Artwork quality depends on the player. Click the temperature on the taskbar for the hourly forecast when enabled.
- **Widgets** let you keep notes, performance readings and Bluetooth battery levels in view. Devices need to report their charge to Windows.

## Play with your pet

Click the pet on your desktop and open **Play**. Time your catch, tap moving ducklings or cook with two ingredients. A round earns up to 60 XP. Hit at least half the targets for a serving of food. Rewards in the editor stay in the preview.

![Fishing, Ducklings and Cooking on the desktop](docs/games.png)

The pet dances in short steps as you type. Turn on **Dance as I type** and choose **Enable desktop input** after confirming the layout. Desktop input is optional for each session. Bruma stores totals only. You earn a serving every 100 actions and a pack every 500. Counting pauses while the pet is hidden. Stop it in the tray or under **Pet**.

## Gaming

Save open documents first. **Gaming** lists supported apps with a main window in your session. Select the ones to close. Bruma requests a normal close once, clears its drawing caches and polls less often. It leaves wallpaper engines and Windows services alone. Apps can stay in the tray or restart on their own.

Deleting old temporary files is optional and permanent. Only eligible `.tmp` files directly under `%LOCALAPPDATA%\Temp` with access and modification times older than seven days are considered. Free RAM can fluctuate during a session.

## Data and integrations

- Settings, notes and pet progress live under `%LOCALAPPDATA%\BarraBruma`. Notes are plain text.
- The weather panel uses [Open-Meteo](https://open-meteo.com/) with rounded coordinates. The fallback city for this build is London.
- The network test transfers data to and from Cloudflare only when you start it. The optional [browser extension](browser/README.txt) estimates traffic categories.
- Classic Duo uses the public ntfy.sh service. See the [guide](docs/Guide.txt) before sharing an invitation.

The editor includes English, Spanish, Russian, Polish, Portuguese, Korean, Japanese and Simplified Chinese. Some legacy panels and diagnostic messages still use Spanish.

## Build and test

From the repository root on Windows 11 x64, close any running copy and use the .NET Framework 4.8 compiler included with Windows.

```powershell
.\Build.cmd
.\Build.cmd test
```

The first command builds `Bruma.exe`. The second rebuilds the app and runs the tests under `tests\out` with simulated input and offscreen WPF rendering. Tests use temporary profiles and leave your apps and personal files alone.

## Contributing

To contribute to Bruma, contact `@akaizxi` on Discord. See the [contribution guide](CONTRIBUTING.md) for build, testing and translation instructions.

[User guide](docs/Guide.txt) · [Report a bug](https://github.com/akaizxi/bruma/issues/new?template=bug_report.md)
