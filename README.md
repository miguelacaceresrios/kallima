<p align="center">
  <img src="docs/banner.png" width="900" alt="Kallima">
</p>

Discord y WhatsApp en una ventana que tú ves y tu transmisión no.

Kallima es una mariposa que con las alas cerradas parece una hoja seca. La app hace lo mismo: mientras compartes pantalla, en su lugar se ve lo que haya detrás.

## Descargar

Baja `Kallima.exe` desde [Releases](https://github.com/miguelacaceresrios/kallima/releases) y ábrelo. No hay que instalar nada.

Necesita Windows 10 2004 (build 19041) o superior y WebView2 Runtime, que ya viene con Windows 11.

Desde la 0.2.0 se actualiza sola: cuando hay una versión nueva aparece **Actualizar a …** en el pie de la ventana. El `.exe` no está firmado, así que Windows SmartScreen avisa la primera vez: *Más información → Ejecutar de todas formas*.

## Uso

| Acción | Cómo |
|---|---|
| Esconder o mostrar | `Ctrl+Alt+K` o clic en el ícono de la bandeja |
| Recuperarla si el atajo está ocupado | El ícono de la bandeja, o abrir Kallima otra vez |
| Ver qué se captura | Botón **Probar captura** |
| Recargar el chat | Botón de la flecha circular (F5 y Ctrl+R están apagados) |
| Actualizar | Botón **Actualizar a …** en el pie, cuando aparece |

## Cómo funciona

La ventana usa `SetWindowDisplayAffinity` con `WDA_EXCLUDEFROMCAPTURE`. La protección se aplica antes de mostrarla y se revisa cada segundo. Si Windows no la confirma, la ventana no se abre.

**Probar captura** fotografía la pantalla con dos métodos: el clásico (`BitBlt`) y el que usan Discord y OBS (`Windows.Graphics.Capture`). Solo dice que no apareces si en ninguno se ve la ventana.

Edge dibuja algunas cosas en ventanas propias que Kallima no puede proteger. Por eso están apagados el menú del clic derecho, los tooltips, las notificaciones y el autocompletado, y los enlaces se copian en vez de abrirse. Las listas `<select>` se dibujan dentro de la página, los selectores de fecha y color están bloqueados y la imagen al arrastrar es transparente.

Tampoco hay diálogos: si la protección falla, Kallima se cierra sin mostrar nada y el motivo queda en `%LOCALAPPDATA%\Kallima\error.log`, que se muestra en el pie la próxima vez que abre.

### Actualizaciones

Kallima revisa el último release de GitHub al abrir y cada 6 horas. Si hay uno nuevo, lo descarga en segundo plano y solo lo acepta si coincide con su suma SHA-256. Al actualizar, la versión anterior se guarda como `Kallima.exe.old` hasta que la nueva lleva 30 segundos funcionando protegida; si la nueva falla antes, vuelve sola a la anterior.

La suma comprueba que el archivo llegó entero, no quién lo publicó.

## Límites

- Las notificaciones de Windows y de otras apps sí se ven. Activa No molestar.
- El selector de archivos y el panel de emojis de Windows (`Win+.`) sí se ven.
- El ícono de la bandeja sí se ve si compartes la pantalla completa: no muestra los chats, pero deja ver que Kallima está abierta.
- El micrófono y la cámara están bloqueados dentro de Kallima.
- Una capturadora externa o una foto a la pantalla sí la muestran.
- No es una medida de seguridad. Prueba con tu programa antes de confiar en ella.

## Compilar

Con el SDK de .NET 10:

```bash
dotnet run                     # abrir
dotnet test Kallima.slnx       # pruebas del filtro de enlaces y de las actualizaciones
dotnet publish -p:PublishProfile=win-x64   # Kallima.exe en publish/
```

La CI compila sin warnings y corre las pruebas en cada push.

### Publicar una versión

```bash
git tag v0.3.0
git push origin v0.3.0
```

GitHub Actions compila, prueba, publica `Kallima.exe` con esa versión y crea el release con su suma SHA-256. Las copias instaladas lo encuentran solas.

La fuente es [Inter](https://github.com/rsms/inter) (SIL OFL 1.1), incluida en `Assets/Fonts` con su licencia.

Licencia [MIT](LICENSE).
