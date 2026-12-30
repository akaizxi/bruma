<div align="center">
  <img src="docs/bruma.png" width="80" height="80" alt="" />
  <h1>Bruma</h1>
  <p>A taskbar, media island and desktop pet for Windows 11</p>
  <p>
    <a href="https://github.com/akaizxi/bruma/releases/tag/v3.7.0"><img alt="Bruma 3.7.0" src="https://img.shields.io/badge/Bruma-3.7.0-28738f" /></a>
    <img alt="Windows 11 x64" src="https://img.shields.io/badge/Windows_11-x64-23538e" />
    <a href="LICENSE"><img alt="GPL-3.0-only" src="https://img.shields.io/badge/license-GPL--3.0--only-445269" /></a>
  </p>
  <p>
    <strong><a href="https://github.com/akaizxi/bruma/releases/download/v3.7.0/Bruma-3.7.0-win-x64.zip">Download Bruma for Windows x64 (portable ZIP)</a></strong>
    &nbsp;·&nbsp; <a href="https://github.com/akaizxi/bruma/releases/download/v3.7.0/SHA256SUMS.txt">SHA-256</a>
    &nbsp;·&nbsp; <a href="https://github.com/akaizxi/bruma/releases/tag/v3.7.0">Release notes</a>
  </p>
  <p>
    <strong>English</strong> · <a href="README.es.md">Español</a> · <a href="docs/quick-start.md#ru">Русский</a> · <a href="docs/quick-start.md#pl">Polski</a> · <a href="docs/quick-start.md#pt">Português</a> · <a href="docs/quick-start.md#ko">한국어</a> · <a href="docs/quick-start.md#ja">日本語</a> · <a href="docs/quick-start.md#zh">简体中文</a>
  </p>
</div>

Keep the Windows taskbar and add a pet, or turn on the Bruma taskbar, media clock, island and widgets together. Preview a layout over your windows before you save it.

![Pet settings and desktop modules in Bruma](docs/desktop.png)

## Run Bruma

1. Download the [portable ZIP](https://github.com/akaizxi/bruma/releases/download/v3.7.0/Bruma-3.7.0-win-x64.zip) for Windows 11 x64 with .NET Framework 4.8. GitHub’s **Code → Download ZIP** option gives you the source files.
2. Extract the entire folder and run `Bruma.exe`. The portable build is unsigned.
3. Pick a language from **EN**, enable the components you want, then select **Preview** and **Confirm**.

Open Bruma again from the tray. Use **Ctrl + Alt + F11** or `Restaurar.cmd` to exit and restore the Windows taskbar.

## Set up your desktop

- **Taskbar** groups windows by app on your primary monitor. Hover over an icon to pick a window and click the strip after the clock to show the desktop. [Taskbar shortcuts](Funciones-Windows-11.txt)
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
- The network test runs on demand with Cloudflare. The optional [browser extension](Navegador/LEEME.txt) estimates traffic categories.
- Classic Duo uses the public ntfy.sh service. See the [guide](LEEME.txt) before sharing an invitation.

The editor includes English, Spanish, Russian, Polish, Portuguese, Korean, Japanese and Simplified Chinese. Some legacy panels and diagnostic messages still use Spanish.

## Build and test

Use a Windows 11 x64 machine with the .NET Framework compiler and Windows metadata. Close any running copy first.

```powershell
.\Compilar.cmd prueba
.\tests\Verificar.cmd
```

The build creates `Bruma.exe` at the root. Tests use isolated profiles, simulated inputs and offscreen WPF rendering. They do not close your apps or clean your temporary folder.

To report a problem or help with translations, see [Contributing](CONTRIBUTING.md).

See the [credits](CREDITOS.txt) for Bloom and the references behind the pet. Sensor libraries have [separate notices](Librerias/TERCEROS.txt).
