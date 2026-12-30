# Microsoft Defender and Bruma

[Español](#es) · [Source for Bruma 3.7.1](https://github.com/akaizxi/bruma/tree/v3.7.1) · [Build script](https://github.com/akaizxi/bruma/blob/v3.7.1/Build.cmd)

> [!WARNING]
> **A Microsoft Defender alert has been reported for Bruma 3.7.1.** The exact detection name and affected file are still unknown. Do not run the flagged file or restore it from quarantine.

A previous screenshot shows Defender quarantining `Bruma.exe` from **3.3** as a Trojan. It does not establish that the 3.7.1 alert has the same classification. The 3.7.1 executable is unsigned. The cause of the alert remains unconfirmed.

## If Defender shows an alert

1. Leave the file in quarantine. Keep Defender enabled and do not add an exclusion.
2. Open **Windows Security → Virus & threat protection → Protection history**. Record the exact detection name, the Bruma version, the affected filename and the date. Remove personal paths and usernames before sharing screenshots.
3. If you suspect a misclassification, follow [Microsoft’s sample review process](https://www.microsoft.com/en-us/wdsi/filesubmission). Never restore a file just to submit it or calculate its hash.

## Request a review

For a possible antivirus misclassification, use the [Microsoft Security Intelligence portal](https://www.microsoft.com/en-us/wdsi/filesubmission). Select **Software developer** for a developer submission and the product shown in the alert. If the form asks for the detection name, copy it from Protection History. Do not guess it from the older screenshot.

Include the exact affected file and version. The file hashes below identify the published artifacts. If the affected file is a DLL, record its own name and hash when available. If the only message is “Windows protected your PC”, record the SmartScreen text instead of reporting an antivirus threat name.

## Inspect version 3.7.1

You can read the code without running Bruma. The tagged source includes the [activity counter](https://github.com/akaizxi/bruma/blob/v3.7.1/src/Pet/ActivityCounter.cs), [Gaming mode](https://github.com/akaizxi/bruma/blob/v3.7.1/src/Desktop/GamingMode.cs), [browser extension](https://github.com/akaizxi/bruma/tree/v3.7.1/browser/extension) and [library notices](https://github.com/akaizxi/bruma/blob/v3.7.1/lib/NOTICE.txt).

If the ZIP is available, open PowerShell in the download folder and run

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath .\Bruma-3.7.1-win-x64.zip
```

Compare the result with the first row below. The second row applies only to an already accessible executable from that ZIP. A match confirms file identity. It cannot establish that a file is safe.

| File | SHA-256 |
| --- | --- |
| `Bruma-3.7.1-win-x64.zip` | `f9fe08574d116d56c55fb3383895f5a1d5cc6436d1abc690de5242934a1be035` |
| `Bruma.exe` | `144eebf77f27bd0ce9a4d5995c5cc9f74cbe3b52736166ca202ffc8b25c44835` |
| `Bruma-3.7.1-source.zip` | `f93bf528a3a73936e4303b0c65647c21dcd98448b82bb626096394b745bd3a30` |

<a name="es"></a>
## Aviso de Microsoft Defender

> [!WARNING]
> **Se reportó una alerta de Microsoft Defender en Bruma 3.7.1.** Aún faltan el nombre exacto de la detección y el archivo afectado. No ejecutes el archivo marcado ni lo restaures de la cuarentena.

La captura anterior muestra que Defender puso en cuarentena `Bruma.exe` de **3.3** como troyano. Todavía no sabemos si la alerta de 3.7.1 tiene la misma clasificación. El ejecutable de 3.7.1 se distribuye sin firma digital. La causa de la alerta sigue sin confirmarse.

Si recibís una alerta, dejá el archivo en cuarentena. Mantené Defender activo y evitá agregar exclusiones. En **Seguridad de Windows → Protección contra virus y amenazas → Historial de protección**, anotá el nombre exacto de la detección, la versión de Bruma, el archivo afectado y la fecha. Ocultá los datos personales antes de compartir capturas.

Podés [inspeccionar el código de 3.7.1](https://github.com/akaizxi/bruma/tree/v3.7.1) sin ejecutar el programa. Si el ZIP sigue disponible, compará su SHA-256 con la tabla de arriba. La coincidencia confirma que es el mismo archivo, pero no garantiza su seguridad. Si sospechás un error de clasificación, [Microsoft recibe muestras para su análisis](https://www.microsoft.com/en-us/wdsi/filesubmission). No restaures un archivo para enviarlo o calcular su hash.

Para pedir una revisión como desarrollador elegí **Software developer**. Indicá el producto que mostró la alerta y el archivo exacto. Si solo viste «Windows protegió su PC», registrá el mensaje de SmartScreen. No uses el nombre de amenaza de otra versión.
