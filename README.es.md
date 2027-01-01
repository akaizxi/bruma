<div align="center">
  <img src="docs/bruma.png" width="80" height="80" alt="" />
  <h1>Bruma</h1>
  <p>Barra de tareas, isla multimedia y mascota para el escritorio de Windows 11</p>
  <p><a href="CHANGELOG.md">3.8.3</a> · x64 · .NET Framework 4.8 · <a href="LICENSE">GPL-3.0-only</a></p>
  <p>
    <a href="README.md">English</a> · <strong>Español</strong> · <a href="docs/quick-start.md#ru">Русский</a> · <a href="docs/quick-start.md#pl">Polski</a> · <a href="docs/quick-start.md#pt">Português</a> · <a href="docs/quick-start.md#ko">한국어</a> · <a href="docs/quick-start.md#ja">日本語</a> · <a href="docs/quick-start.md#zh">简体中文</a>
  </p>
</div>

> [!WARNING]
> **Se reportó una alerta de Microsoft Defender en Bruma 3.7.1.** Todavía se desconoce la causa y no se confirmó que sea un falso positivo.
>
> **No ejecutes el archivo detectado ni lo restaures de la cuarentena.** Bruma es de código abierto. Podés [inspeccionar el código de 3.7.1](https://github.com/akaizxi/bruma/tree/v3.7.1) sin ejecutar la aplicación. [Cómo revisar la alerta y los archivos](SECURITY.md#es).

**3.8.3 en desarrollo.** Esta rama contiene el código fuente y las pruebas. Todavía no se publicó un ejecutable para esta versión.

Podés dejar la barra de Windows y sumar una mascota, o armar el escritorio con la barra, la isla, el reloj multimedia y los widgets de Bruma. La vista previa te permite probar la combinación sobre tus ventanas.

<p align="center">
  <a href="assets/pets/music.gif"><img src="assets/pets/music.gif" width="16%" alt="Balanceo con música" /></a>
  <a href="assets/pets/steps.gif"><img src="assets/pets/steps.gif" width="18%" alt="Saltitos" /></a>
  <a href="assets/pets/food.gif"><img src="assets/pets/food.gif" width="28%" alt="Pedir comida" /></a>
  <a href="assets/pets/heart.gif"><img src="assets/pets/heart.gif" width="21%" alt="Mandar cariño" /></a>
</p>

![Bruma con la mascota y los controles de escritorio](docs/desktop.es.png)

## Requisitos y consumo

Bruma está diseñada para PC y notebooks con Windows 11 x64 y .NET Framework 4.8 o posterior de la misma familia. La carpeta de ejecución ocupa unos 5,1 MiB antes de guardar notas, preferencias y partidas. El editor se adapta al espacio disponible. Bluetooth, sensores y control de brillo dependen del hardware y los controladores.

| Vista de prueba | RAM media | Pico observado | Tiempo de CPU |
| --- | ---: | ---: | ---: |
| Mascota en reposo | 42,5 MiB | 44,1 MiB | 0,25 s |
| Mascota bailando | 42,4 MiB | 43,9 MiB | 0,17 s |
| Ajustes de mascota | 54,5 MiB | 55,0 MiB | 2,66 s |
| Editor en la ficha Mascota | 70,4 MiB | 71,6 MiB | 3,39 s |

Las mediciones se hicieron en la versión 3.8.1 sin GIF locales. Cada fila corresponde a un proceso de prueba nuevo que dibujó 180 fotogramas fuera de pantalla en seis segundos. La media usa el conjunto de trabajo del proceso durante los últimos cinco segundos. El pico y el tiempo de CPU cubren los seis. La prueba usa datos simulados. El escritorio completo, los sensores, el conteo de actividad, la red y los reproductores reales quedan fuera de la medición. Falta medir el mínimo de RAM total del equipo.

## Primer inicio

1. Elegí **Iniciar con Windows** en la vista previa. Viene marcado en la primera confirmación. Bruma carga el último diseño confirmado al iniciar sesión. Podés desmarcarlo antes de confirmar o cambiarlo después en Ajustes.
2. En **EN**, elegí **Español**. Activá los componentes que quieras y elegí **Vista previa** y **Confirmar**.
3. Abrí Bruma desde la bandeja para hacer cambios. Para salir y recuperar la barra de Windows usá **Ctrl + Alt + F11** o `Restore.cmd`.

Si ya vinculaste la extensión del navegador, desvinculala desde la carpeta anterior antes de mover Bruma. Después seguí la [guía de conexión](browser/README.txt).

## Escritorio

- **Barra de inicio** agrupa las ventanas de cada aplicación en el monitor principal. Pasá el mouse sobre un ícono para ver las miniaturas. Hacé clic a la derecha del reloj para mostrar el escritorio. [Atajos de la barra](docs/Shortcuts.txt)
- **Isla y reloj multimedia** comparten la reproducción activa. La calidad de la portada depende del reproductor. Si activaste el clima por hora, tocá la temperatura para ver el pronóstico.
- Los **widgets** te permiten dejar a la vista tus notas, el rendimiento del equipo y la carga de los accesorios Bluetooth que informan su batería a Windows.

## Mascota

Las seis mascotas siguen el ritmo del mismo [GIF de música](assets/pets/music.gif). De izquierda a derecha aparecen Mochi, Nube, Miel, Nori, Chispa y Canela.

![Las seis mascotas de Bruma bailan al ritmo de Balanceo](docs/pets/companions.gif)

Elegí tu mascota en **Ropa → Mascotas**. Canela tiene un 2 % de probabilidad inicial de salir en cada sobre individual.

- **Teclas y clics**. Activá **Contador de escritorio** y **Baile con teclas y clics** en la rueda de la mascota. Cada pulsación suma un paso del baile original. Cuando parás, la mascota retoma el baile de la música si sigue sonando.
- **Música**. Activá **Bailar con música** y elegí [Balanceo](assets/pets/music.gif), [Saltitos](assets/pets/steps.gif) o Maracas. Bruma usa la reproducción que el reproductor informa a Windows. Si la aplicación omite el tipo de contenido, un video también puede activar el baile.
- **Comida y cariño**. En la misma rueda, probá [Pedir comida](assets/pets/food.gif) y [Mandar cariño](assets/pets/heart.gif).

### Juego y cuidados

| Pelota | Baño | Descanso | Sobres |
| :---: | :---: | :---: | :---: |
| ![Mochi corre a buscar su pelota](docs/pets/fetch.png) | ![Nube se enjabona y se enjuaga](docs/pets/bath.png) | ![Nori se acurruca bajo la manta](docs/pets/sleep.png) | ![Un sobre revela un jardinero azul](docs/pets/pack.png) |

Tocá el paisaje para jugar con el juguete de tu mascota. En **Baño**, pasale el jabón y después la ducha. En **Dormir**, elegí su horario o despertala con el café o la alarma. Para abrir un sobre, arrastrá el cursor por el borde superior.

El contador viene marcado al confirmar la vista previa. Solo guarda totales mientras la mascota está visible y podés desactivarlo desde la rueda o la bandeja. Cada 100 acciones ganás una porción de comida y cada 500, un sobre. Al subir de nivel recibís dos sobres y podés elegir seis porciones de un plato.

Tocá la mascota del escritorio y elegí **Jugar**. Pesca, Patitos y Cocina dan hasta 60 XP por ronda. Con al menos la mitad de los aciertos ganás una porción. Los premios del editor quedan en la prueba.

![Pesca, Patitos y Cocina en el escritorio](docs/games.png)

### Concentración y Dúo

![Ajustes, Concentración y Dúo](docs/pet-controls.es.png)

- Desde el **reloj de la mascota**, elegí Concentración, las categorías y el tiempo. Podés dejarlo en Manual. Con **Solo avisar** la mascota te regaña. Con **Avisar y cerrar** corre hacia la ventana seleccionada y solicita el cierre. Guardá antes de empezar. Si cambiás de ventana durante la carrera, se cancela el pedido. Discord puede quedar en la bandeja según tus preferencias.
- Para cerrar la pestaña activa de Chrome o Edge, vinculá [Bruma Focus](browser/README.txt). Las pestañas fijadas y privadas quedan fuera. Sin extensión, Bruma solo puede mostrar recordatorios según el título de la ventana del navegador. Los títulos se descartan.
- **Dúo**. Creá una invitación o pegá el código de la otra persona. Para sincronizar, ambos deben abrir Dúo. Se conserva la partida individual.

## Gaming

Buscá por nombre o PID. El panel ordena los procesos por RAM y vuelve a consultar cada cuatro segundos. La lista se detiene mientras señalás una fila. Windows, los fondos animados y las aplicaciones sin control disponible aparecen como solo lectura.

![Gaming con procesos de ejemplo](docs/gaming.es.png)

Guardá tus documentos antes de pedir el cierre. Podés bajar la prioridad de CPU de una aplicación compatible y restaurarla. Bruma intenta revertir los cambios de prioridad al salir de Gaming o cerrar Bruma. Pausar multimedia controla el reproductor activo. Para suspender y reanudar procesos se abre el Monitor de recursos de Windows. Una aplicación suspendida puede conservar su RAM.

La limpieza adicional es opcional y permanente. Solo abarca archivos `.tmp` del primer nivel de `%LOCALAPPDATA%\Temp` sin acceso ni modificación durante más de siete días.

## Datos y servicios

- Bruma guarda los ajustes, las partidas y las notas en `%LOCALAPPDATA%\BarraBruma`. Las notas se guardan como texto plano.
- El clima consulta [Open-Meteo](https://open-meteo.com/) cada 20 minutos con coordenadas redondeadas. Si Windows no comparte la ubicación, se usa Londres.
- La prueba de red usa Cloudflare cuando la iniciás. La [extensión opcional](browser/README.txt) estima el consumo por tipo de contenido.
- Dúo usa el servicio público ntfy.sh. Leé la [guía](docs/Guide.es.txt) antes de compartir una invitación.

El editor permite elegir entre ocho idiomas. Algunas ventanas y mensajes de diagnóstico siguen en español.

## Compilar y probar

En Windows 11 x64 con .NET Framework 4.8, cerrá Bruma y ejecutá `.\Build.cmd` desde la raíz del repositorio. Con `.\Build.cmd test` también se ejecutan las pruebas en perfiles temporales.

La compilación copia los [cuatro GIF](assets/pets) a `PetMotion` junto a `Bruma.exe`. Conservá esa carpeta al mover la aplicación. Si falta un GIF, Bruma usa el dibujo integrado para ese gesto. Volvé a compilar para recuperar los archivos que falten sin sobrescribir tus copias locales.

Para repetir las mediciones después de compilar las pruebas, usá PowerShell.

```powershell
foreach ($view in 'idle', 'dance', 'settings', 'editor') {
    .\tests\out\Bruma.Tests.exe --measure $view
}
```

## Contribuciones

Para contribuir a Bruma, contactá a `@akaizxi` por Discord. Consultá la [guía de contribuciones](CONTRIBUTING.md) para preparar y probar cambios.

[Guía de uso](docs/Guide.es.txt) · [Informar un error](https://github.com/akaizxi/bruma/issues/new?template=bug_report.md)
