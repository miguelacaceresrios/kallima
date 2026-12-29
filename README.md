<p align="center">
  <img src="docs/banner.png" width="900" alt="Kallima">
</p>

Discord y WhatsApp en una ventana que tú ves y tu transmisión no.

Kallima es una mariposa que con las alas cerradas parece una hoja seca. La app hace lo mismo: mientras compartes pantalla, en su lugar se ve lo que haya detrás.

## Requisitos

- Windows 10 2004 (build 19041) o superior
- SDK de .NET 10 para compilar
- WebView2 Runtime (ya viene con Windows 11)

## Uso

```bash
dotnet run
```

| Acción | Cómo |
|---|---|
| Esconder o mostrar | `Ctrl+Alt+K` |
| Recuperarla si el atajo está ocupado | Abrir Kallima otra vez |
| Ver qué se captura | Botón **Probar captura** |

## Cómo funciona

La ventana usa `SetWindowDisplayAffinity` con `WDA_EXCLUDEFROMCAPTURE`. La protección se aplica antes de mostrarla y se revisa cada segundo. Si Windows no la confirma, la ventana no se abre.

Edge dibuja algunas cosas en ventanas propias que Kallima no puede proteger. Por eso están apagados el menú del clic derecho, los tooltips, las notificaciones y el autocompletado, y los enlaces se copian en vez de abrirse.

## Límites

- Las notificaciones de Windows y de otras apps sí se ven. Activa No molestar.
- El selector de archivos y el panel de emojis de Windows (`Win+.`) sí se ven.
- El micrófono y la cámara están bloqueados dentro de Kallima.
- Una capturadora externa o una foto a la pantalla sí la muestran.
- No es una medida de seguridad. Prueba con tu programa antes de confiar en ella.
