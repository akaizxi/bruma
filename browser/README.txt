Bruma Web Usage · Optional extension for Chrome and Edge

Use this extension to estimate daily traffic by category. The speed test
and overall traffic counter work without it.

Setup

1. Keep Bruma in a writable folder. If another folder is linked, open the
   connector there and unlink it before moving the app.
2. Open chrome://extensions or edge://extensions. Turn on Developer mode.
   Choose Load unpacked and select browser\extension, where manifest.json
   is located. Copy the extension ID shown by the browser.
3. Run browser\LinkBrowser.cmd. Choose the browser, paste the 32-letter ID
   and click Vincular. Reload the extension in the browser.
4. Enable Network & Wi-Fi. Hover over today's usage to see the breakdown.
   A batch can take about one minute to arrive.

Privacy and limits

The extension requests access to HTTP and HTTPS requests to check the
response status, cache flag, resource type and relevant response headers.
It excludes private browsing and cached responses. It stores pending totals
locally. It sends the date and four byte counts to Bruma on this computer.
It does not store site addresses, file names, page contents or headers.
Uploads and responses without a declared size cannot be classified.

The connector registers a native messaging host in your Windows user
profile for the extension ID you enter. Daily totals are stored in
%LOCALAPPDATA%\BarraBruma\web-hoy.txt.

Removal

Run browser\LinkBrowser.cmd, select the browser and click Desvincular.
Remove Bruma Web Usage from that browser's extensions page.

Español

En chrome://extensions o edge://extensions activá el modo de desarrollador.
Elegí Cargar descomprimida y seleccioná browser\extension. Copiá el ID,
abrí browser\LinkBrowser.cmd, elegí el navegador, pegá el ID y pulsá
Vincular. Recargá la extensión. Para quitarla, pulsá Desvincular desde
la carpeta original antes de eliminarla del navegador.
