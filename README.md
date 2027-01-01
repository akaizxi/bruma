<div align="center">
  <img src="docs/bruma.png" width="80" height="80" alt="" />
  <h1>Bruma</h1>
  <p>A taskbar, media island and desktop pet for Windows 11</p>
  <p><a href="CHANGELOG.md">3.8.3</a> · x64 · .NET Framework 4.8 · <a href="LICENSE">GPL-3.0-only</a></p>
  <p>
    <strong>English</strong> · <a href="README.es.md">Español</a> · <a href="docs/quick-start.md#ru">Русский</a> · <a href="docs/quick-start.md#pl">Polski</a> · <a href="docs/quick-start.md#pt">Português</a> · <a href="docs/quick-start.md#ko">한국어</a> · <a href="docs/quick-start.md#ja">日本語</a> · <a href="docs/quick-start.md#zh">简体中文</a>
  </p>
</div>

> [!WARNING]
> **Microsoft Defender alert reported for Bruma 3.7.1.** The cause is unknown. No false positive has been confirmed.
>
> **Do not run the flagged file or restore it from quarantine.** Bruma is open source. You can [inspect the 3.7.1 source](https://github.com/akaizxi/bruma/tree/v3.7.1) without running the app. [Check the alert and file hashes](SECURITY.md).

**3.8.3 in development.** This branch contains source and tests. There is no published binary for this version.

Keep the Windows taskbar and add a pet, or turn on the Bruma taskbar, media clock, island and widgets together. Preview a layout over your windows before you save it.

<p align="center">
  <a href="assets/pets/music.gif"><img src="assets/pets/music.gif" width="16%" alt="Sway to music" /></a>
  <a href="assets/pets/steps.gif"><img src="assets/pets/steps.gif" width="18%" alt="Hops" /></a>
  <a href="assets/pets/food.gif"><img src="assets/pets/food.gif" width="28%" alt="Ask for food" /></a>
  <a href="assets/pets/heart.gif"><img src="assets/pets/heart.gif" width="21%" alt="Send a heart" /></a>
</p>

![Pet settings and desktop modules in Bruma](docs/desktop.png)

## Requirements and resource use

Bruma targets Windows 11 x64 desktops and laptops with .NET Framework 4.8 or a later 4.x runtime. The runtime folder takes about 5.1 MiB before notes, settings and saves. Bluetooth readings, hardware sensors and brightness controls depend on your hardware and drivers.

| Test view | Mean RAM | Observed peak | CPU time |
| --- | ---: | ---: | ---: |
| Idle pet | 42.5 MiB | 44.1 MiB | 0.25 s |
| Dancing pet | 42.4 MiB | 43.9 MiB | 0.17 s |
| Pet settings | 54.5 MiB | 55.0 MiB | 2.66 s |
| Editor on the Pet tab | 70.4 MiB | 71.6 MiB | 3.39 s |

These measurements are from 3.8.1 without local GIFs. Each row used a fresh test process to draw 180 offscreen frames over six seconds. Mean RAM is the process working set over the last five seconds. Peak and CPU time cover all six. The test uses sample data. Full desktop operation, sensors, input counting, network traffic and live media sessions were outside the measurement. Minimum system RAM has yet to be measured.

## First setup

Select a language from **EN**, choose components and press **Preview**. **Start with Windows** is checked by default at first confirmation. Leave it checked to load your last confirmed layout at sign-in. Clear it before confirming or change it later in Settings.

Open Bruma again from the tray. If you linked a browser extension in a previous version, unlink it in the old folder before moving Bruma. Follow the [browser setup](browser/README.txt) to reconnect. Use **Ctrl + Alt + F11** or `Restore.cmd` to exit and restore the Windows taskbar.

## Set up your desktop

- **Taskbar** groups windows by app on your primary monitor. Hover over an icon to pick a window and click the strip after the clock to show the desktop. [Taskbar shortcuts](docs/Shortcuts.txt)
- **Island and media clock** share the active media session. Artwork quality depends on the player. Click the temperature on the taskbar for the hourly forecast when enabled.
- **Widgets** let you keep notes, performance readings and Bluetooth battery levels in view. Devices need to report their charge to Windows.

## Play with your pet

All six pets follow the timing of the same [music GIF](assets/pets/music.gif). From left to right, meet Mochi, Nube, Miel, Nori, Chispa and Canela.

![All six Bruma pets performing the Sway dance](docs/pets/companions.gif)

Choose a pet in **Clothes → Pets**. Canela starts at a 2% drop chance per solo pack.

- **Keys and clicks**. Open the pet’s gear and enable **Desktop counter** and **Dance on keys and clicks**. Each tap adds a step to the original typing dance. When you stop, your pet returns to the music if it’s still playing.
- **Music**. Enable **Dance to music** and pick [Sway](assets/pets/music.gif), [Hops](assets/pets/steps.gif) or Maracas. Bruma follows the playback status your player sends to Windows. Video can trigger a dance if the player omits the media type.
- **Food and hearts**. In the same menu, try [Ask for food](assets/pets/food.gif) and [Send a heart](assets/pets/heart.gif).

### Play and care

| Fetch | Bath | Sleep | Packs |
| :---: | :---: | :---: | :---: |
| ![Mochi runs after his ball](docs/pets/fetch.png) | ![Nube gets a soapy bath and a rinse](docs/pets/bath.png) | ![Nori curls up under the blanket](docs/pets/sleep.png) | ![A pack opens to reveal blue overalls](docs/pets/pack.png) |

Click the landscape to play with your pet’s toy. In **Bath**, drag the soap over your pet, then rinse with the shower. In **Sleep**, set a bedtime or wake your pet with coffee or the alarm. Drag across the top seam of a pack to open it.

Desktop counting is checked by default when you confirm the preview. It saves only totals while your pet is visible. Turn it off in the gear or the tray. Every 100 actions earn a serving of food and every 500 earn a pack. Each level adds two packs and six servings of a dish you choose.

Click the pet on your desktop and open **Play**. Time your catch, tap moving ducklings or cook with two ingredients. A round earns up to 60 XP. Hit at least half the targets for a serving of food. Rewards in the editor stay in the preview.

![Fishing, Ducklings and Cooking on the desktop](docs/games.png)

### Focus and Duo

![Pet settings, Focus and Duo](docs/pet-controls.png)

- Open the **pet clock** and select Focus, categories and a timer, or choose Manual. **Remind me** gives you a warning. **Remind and close** sends your pet running to the selected foreground window to request a normal close. Save your work first. Switching windows during the run cancels the request. Discord may stay in the tray depending on its settings.
- To close a matching active tab in Chrome or Edge, link [Bruma Focus](browser/README.txt). Pinned and private tabs are skipped. Without the extension, Bruma can only remind you about sites it recognizes from the browser window title. Titles are discarded.
- **Duo**. Create an invitation or paste a code. Both people open Duo to sync. Your solo save stays separate.

## Gaming

Search by name or PID. The panel sorts processes by working set and checks again every four seconds. The list holds still while you point at a row. Windows processes, wallpaper engines and unsupported applications are read only.

![Gaming with sample processes](docs/gaming.png)

Save your work before requesting a normal close. You can lower and restore CPU priority for supported apps. Bruma attempts to restore priority when you leave Gaming or quit Bruma. Media controls pause and resume the current player. Open Windows Resource Monitor to suspend or resume a process. A suspended app may retain its RAM.

Deleting old temporary files is optional and permanent. Only eligible `.tmp` files directly under `%LOCALAPPDATA%\Temp` with access and modification times older than seven days are considered. Free RAM can fluctuate during a session.

## Data and integrations

- Settings, notes and pet progress live under `%LOCALAPPDATA%\BarraBruma`. Notes are plain text.
- The weather panel uses [Open-Meteo](https://open-meteo.com/) with rounded coordinates. The fallback city for this build is London.
- The network test transfers data to and from Cloudflare only when you start it. The optional [browser extension](browser/README.txt) estimates traffic categories.
- Duo uses the public ntfy.sh service. See the [guide](docs/Guide.txt) before sharing an invitation.

The editor includes English, Spanish, Russian, Polish, Portuguese, Korean, Japanese and Simplified Chinese. Some legacy panels and diagnostic messages still use Spanish.

## Build and test

From the repository root on Windows 11 x64, close any running copy and use the .NET Framework 4.8 compiler included with Windows.

```powershell
.\Build.cmd
.\Build.cmd test
```

The first command builds `Bruma.exe`. The second rebuilds the app and runs the tests under `tests\out` with simulated input and offscreen WPF rendering. Tests use temporary profiles and leave your apps and personal files alone.

The build copies the [four GIFs](assets/pets) to `PetMotion` next to `Bruma.exe`. Keep this folder with the app. If a clip is missing, Bruma uses its built-in drawing for that gesture. Rebuild to restore missing files without replacing local copies.

To repeat the measurements after building the tests, use PowerShell.

```powershell
foreach ($view in 'idle', 'dance', 'settings', 'editor') {
    .\tests\out\Bruma.Tests.exe --measure $view
}
```

## Contributing

To contribute to Bruma, contact `@akaizxi` on Discord. See the [contribution guide](CONTRIBUTING.md) for build, testing and translation instructions.

[User guide](docs/Guide.txt) · [Report a bug](https://github.com/akaizxi/bruma/issues/new?template=bug_report.md)
