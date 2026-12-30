# Bruma 3.7.0 · Windows 11 x64

**[Download the portable app](https://github.com/akaizxi/bruma/raw/refs/heads/downloads/Bruma-3.7.0-win-x64.zip)** · [Source ZIP](https://github.com/akaizxi/bruma/raw/refs/heads/downloads/Bruma-3.7.0-source.zip) · [SHA-256](SHA256SUMS.txt)

Extract the whole folder and run `Bruma.exe`. The portable app requires .NET Framework 4.8 and is unsigned. Use **Ctrl + Alt + F11** to close Bruma and restore the Windows taskbar.

[English guide](https://github.com/akaizxi/bruma/blob/main/README.md) · [Guía en español](https://github.com/akaizxi/bruma/blob/main/README.es.md) · [Release notes](https://github.com/akaizxi/bruma/blob/main/CHANGELOG.md) · [Source at 3.7.0](https://github.com/akaizxi/bruma/tree/a260181b28b8964e22387fc42b8906b3be47aa05) · [License](LICENSE)

## Español

[Descargá el ZIP portátil](https://github.com/akaizxi/bruma/raw/refs/heads/downloads/Bruma-3.7.0-win-x64.zip), extraé toda la carpeta y abrí `Bruma.exe`. Necesitás .NET Framework 4.8. Esta versión se distribuye sin firma digital. Con **Ctrl + Alt + F11** podés salir y recuperar la barra de Windows.

## Verify the portable ZIP with PowerShell

```powershell
Get-FileHash .\Bruma-3.7.0-win-x64.zip -Algorithm SHA256
```

Compare the result with the first line of [SHA256SUMS.txt](SHA256SUMS.txt).
