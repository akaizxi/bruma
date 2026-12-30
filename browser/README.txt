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

Bruma Focus · optional

1. Open chrome://extensions or edge://extensions and enable developer mode.
2. Load the unpacked browser\focus folder. Copy the ID of Bruma Focus.
3. In the pet clock, select Link Bruma Focus, or run browser\LinkFocus.cmd.
   Select the same browser, paste the ID, link and reload the extension.
4. Start Focus with the categories you want. Save your work before using
   Remind and close. The extension can close a matching active tab after
   the warning. Switching tabs or navigating cancels a pending close.
   It skips private and pinned tabs. It sends a category number to the
   local connector, which returns a decision. URLs stay in the browser.
5. To remove it, use LinkFocus.cmd to unlink in the original folder first.
   Remove Bruma Focus from the browser. Web Usage has its own connector.

Bruma Focus · opcional

1. En chrome://extensions o edge://extensions activá el modo de desarrollador.
2. Elegí Cargar descomprimida, abrí browser\focus y copiá el ID de Bruma Focus.
3. Desde el reloj de la mascota elegí Vincular Bruma Focus o abrí
   browser\LinkFocus.cmd. Elegí el navegador, pegá el ID, pulsá Vincular
   y recargá la extensión.
4. Elegí categorías e iniciá Concentración. Guardá tu trabajo antes de usar
   Avisar y cerrar. Solo se cierra la pestaña activa de un sitio elegido.
   Cambiar de pestaña o de página cancela el pedido. Se excluyen las pestañas
   privadas y fijadas. El conector local recibe un número de categoría.
   Las direcciones quedan en el navegador.
5. Para quitarla, usá Desvincular en LinkFocus.cmd desde la carpeta original
   y borrá la extensión. El desglose de red usa otro conector.
