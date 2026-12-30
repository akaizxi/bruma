# Bruma 3.7.1 · Windows 11 x64

> [!WARNING]
> **Microsoft Defender Antivirus** quarantined `Bruma.exe` from version **3.3** as a Trojan on one PC. That report is for an earlier version. If Defender flags this download, **leave the file in quarantine and do not run it**. Bruma is open source. [Inspect the 3.7.1 source](https://github.com/akaizxi/bruma/tree/v3.7.1) · [Verify the files](https://github.com/akaizxi/bruma/blob/main/SECURITY.md)
>
> **Microsoft Defender** detectó como troyano el ejecutable de **Bruma 3.3** y lo puso en cuarentena en una PC. Si recibís una alerta, **dejá el archivo en cuarentena y no lo ejecutes**. Bruma es de código abierto. [Revisá el código de 3.7.1](https://github.com/akaizxi/bruma/tree/v3.7.1) · [Comprobá los archivos](https://github.com/akaizxi/bruma/blob/main/SECURITY.md#es)

**[Download the portable ZIP](https://github.com/akaizxi/bruma/raw/refs/heads/downloads/Bruma-3.7.1-win-x64.zip)** · [Source ZIP](https://github.com/akaizxi/bruma/raw/refs/heads/downloads/Bruma-3.7.1-source.zip) · [Checksums](SHA256SUMS.txt) · [Release history](https://github.com/akaizxi/bruma/releases)

Extract the entire folder and run `Bruma.exe`. Keep `lib` and `Bruma.exe.config` next to the executable. The app requires .NET Framework 4.8 and is unsigned. Press **Ctrl + Alt + F11** to exit and restore the Windows taskbar.

If you enabled the optional browser extension in an earlier version, disconnect it in the old folder before switching. Follow the [browser setup guide](https://github.com/akaizxi/bruma/blob/main/browser/README.txt) to reconnect.

[English guide](https://github.com/akaizxi/bruma/blob/main/README.md) · [Guía en español](https://github.com/akaizxi/bruma/blob/main/README.es.md) · [Source for this build](https://github.com/akaizxi/bruma/tree/42bb4862140eb9d087d7d049b47cef229dbc0990) · [License](LICENSE)

## Verify the portable ZIP

```powershell
Get-FileHash .\Bruma-3.7.1-win-x64.zip -Algorithm SHA256
```

Compare the result with the corresponding entry in [SHA256SUMS.txt](SHA256SUMS.txt).

[Contributions / Contribuciones](https://github.com/akaizxi/bruma/blob/main/CONTRIBUTING.md) · Discord `@akaizxi`
