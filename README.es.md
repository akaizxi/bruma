<div align="center">
  <img src="docs/bruma.png" width="80" height="80" alt="" />
  <h1>Bruma</h1>
  <p>Barra de tareas, isla multimedia y mascota para el escritorio de Windows 11</p>
  <p><a href="CHANGELOG.md">3.7.1</a> · x64 · .NET Framework 4.8 · <a href="LICENSE">GPL-3.0-only</a></p>
  <p>
    <a href="README.md">English</a> · <strong>Español</strong> · <a href="docs/quick-start.md#ru">Русский</a> · <a href="docs/quick-start.md#pl">Polski</a> · <a href="docs/quick-start.md#pt">Português</a> · <a href="docs/quick-start.md#ko">한국어</a> · <a href="docs/quick-start.md#ja">日本語</a> · <a href="docs/quick-start.md#zh">简体中文</a>
  </p>
</div>

> [!WARNING]
> **Microsoft Defender puso en cuarentena `Bruma.exe` de Bruma 3.3** al detectarlo como troyano en una PC. El aviso corresponde a una versión anterior. No se confirmó que fuera un falso positivo.
>
> Si Defender detecta una amenaza en tu descarga, **dejá el archivo en cuarentena y no lo ejecutes**. Bruma es de código abierto. Podés [revisar el código de la versión 3.7.1](https://github.com/akaizxi/bruma/tree/v3.7.1) y [comprobar los archivos](SECURITY.md#es).

<p align="center">
    <strong><a href="https://github.com/akaizxi/bruma/releases/download/v3.7.1/Bruma-3.7.1-win-x64.zip">Descargar Bruma para Windows x64 (ZIP portátil)</a></strong>
    &nbsp;·&nbsp; <a href="https://github.com/akaizxi/bruma/releases/download/v3.7.1/SHA256SUMS.txt">SHA-256</a>
    &nbsp;·&nbsp; <a href="https://github.com/akaizxi/bruma/releases/tag/v3.7.1">Novedades</a>
  </p>

Podés dejar la barra de Windows y sumar una mascota, o armar el escritorio con la barra, la isla, el reloj multimedia y los widgets de Bruma. La vista previa te permite probar la combinación sobre tus ventanas.

![Bruma con la mascota y los controles de escritorio](docs/desktop.es.png)

## Primer inicio

1. Descargá el [ZIP portátil](https://github.com/akaizxi/bruma/releases/download/v3.7.1/Bruma-3.7.1-win-x64.zip) para Windows 11 x64 con .NET Framework 4.8. Extraé la carpeta completa y abrí `Bruma.exe`. El programa se distribuye sin firma digital.
2. En **EN**, elegí **Español**. Activá los componentes que quieras y elegí **Vista previa** y **Confirmar**.
3. Abrí Bruma desde la bandeja para hacer cambios. Para salir y recuperar la barra de Windows usá **Ctrl + Alt + F11** o `Restore.cmd`.

Si ya vinculaste la extensión del navegador, desvinculala desde la carpeta anterior antes de mover Bruma. Después seguí la [guía de conexión](browser/README.txt).

## Escritorio

- **Barra de inicio** agrupa las ventanas de cada aplicación en el monitor principal. Pasá el mouse sobre un ícono para ver las miniaturas. Hacé clic a la derecha del reloj para mostrar el escritorio. [Atajos de la barra](docs/Shortcuts.txt)
- **Isla y reloj multimedia** comparten la reproducción activa. La calidad de la portada depende del reproductor. Si activaste el clima por hora, tocá la temperatura para ver el pronóstico.
- Los **widgets** te permiten dejar a la vista tus notas, el rendimiento del equipo y la carga de los accesorios Bluetooth que informan su batería a Windows.

## Mascota

Tocá la mascota del escritorio y elegí **Jugar**. Pesca, Patitos y Cocina dan hasta 60 XP por ronda. Con al menos la mitad de los aciertos ganás una porción. Los premios del editor quedan en la prueba.

![Pesca, Patitos y Cocina en el escritorio](docs/games.png)

Cada 100 acciones ganás una porción de comida y cada 500, un sobre. Al subir de nivel recibís dos sobres y podés elegir seis porciones de un plato.

Para que baile mientras usás otras aplicaciones, activá **Bailar al escribir** y confirmá el diseño. Después elegí **Contar también en el escritorio**. El permiso dura una sesión y se pausa cuando la mascota queda oculta. Solo se guardan cantidades. Podés detener el contador desde la bandeja.

## Gaming

Guardá los documentos antes de empezar. Marcá las aplicaciones que querés cerrar. Bruma les pide que se cierren una vez, limpia su caché de dibujo y reduce la frecuencia de actualización. Los servicios de Windows y los fondos animados quedan fuera de la lista. Algunas aplicaciones pueden permanecer abiertas en la bandeja o volver a iniciarse.

La limpieza adicional es opcional y permanente. Solo abarca archivos `.tmp` del primer nivel de `%LOCALAPPDATA%\Temp` sin acceso ni modificación durante más de siete días.

## Datos y servicios

- Bruma guarda los ajustes, las partidas y las notas en `%LOCALAPPDATA%\BarraBruma`. Las notas se guardan como texto plano.
- El clima consulta [Open-Meteo](https://open-meteo.com/) cada 20 minutos con coordenadas redondeadas. Si Windows no comparte la ubicación, se usa Londres.
- La prueba de red usa Cloudflare cuando la iniciás. La [extensión opcional](browser/README.txt) estima el consumo por tipo de contenido.
- Dúo clásico usa el servicio público ntfy.sh. Leé la [guía](docs/Guide.es.txt) antes de compartir una invitación.

El editor permite elegir entre ocho idiomas. Algunas ventanas y mensajes de diagnóstico siguen en español.

## Compilar y probar

En Windows 11 x64 con .NET Framework 4.8, cerrá Bruma y ejecutá `.\Build.cmd` desde la raíz del repositorio. Con `.\Build.cmd test` también se ejecutan las pruebas en perfiles temporales.

## Contribuciones

Para contribuir a Bruma, contactá a `@akaizxi` por Discord. Consultá la [guía de contribuciones](CONTRIBUTING.md) para preparar y probar cambios.

[Guía de uso](docs/Guide.es.txt) · [Informar un error](https://github.com/akaizxi/bruma/issues/new?template=bug_report.md)
