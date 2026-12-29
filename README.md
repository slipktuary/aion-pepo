# Aion Pepo 🐈

Un gatito de escritorio para Windows. Pepo persigue el puntero, se agarra al borde de las ventanas y se acomoda a un costado cuando falta espacio para escribir. Funciona sin conexión.

**[Descargar Aion Pepo 0.5.0 para Windows](https://github.com/slipktuary/aion-pepo/releases/download/v0.5.0/AionPepo-0.5.0-Windows.zip)** · [SHA-256](https://github.com/slipktuary/aion-pepo/releases/download/v0.5.0/AionPepo-0.5.0-Windows.zip.sha256) · [Todas las versiones](https://github.com/slipktuary/aion-pepo/releases)

![Los nueve pelajes de Pepo Chibi](assets/chibi.png)

## Instalación y actualización

1. Extraé el ZIP en una carpeta nueva. Si tenés una copia portable abierta, cerrala con **Salir de Pepo** desde la bandeja.
2. Ejecutá **AionPepo-Setup.exe**. Si encuentra una versión anterior instalada para tu usuario, muestra las dos versiones y ofrece **Actualizar**. Conserva la carpeta, la preferencia de inicio con Windows y la pausa en juegos. También puede **Instalar** o **Reparar**.
3. Abrí **Aion Pepo** desde Inicio. Para usar la versión portable, ejecutá **AionPepo.exe** directamente desde la carpeta extraída.

Para Windows 10/11 con .NET Framework 4.x. La instalación por usuario no requiere permisos de administrador. Los binarios no tienen firma digital. Si Windows los bloquea, mantené activas las protecciones. Podés inspeccionar el código y compilarlo localmente.

## Jugar y trabajar con Pepo

- Elegí un pelaje o dejá que cambie con cada clic. El tamaño se ajusta entre 48 y 145 px.
- Mové o redimensioná una ventana para verlo colgarse o empujar con las patas. También puede descansar en la barra de tareas.
- Probá **Modo juego · Perseguir el ovillo** o elegí **Levantar** en la bandeja para trasladarlo. El siguiente clic lo suelta. Los clics siguen llegando a la aplicación de abajo.
- Al detectar el puntero de texto, Pepo gira, acecha y salta debajo de la línea. Cerca del borde inferior busca espacio lateral. Se guía por el puntero y el monitor, así que la ubicación puede variar según el editor.
- La **pausa automática en juegos y pantalla completa** viene activada. Oculta a Pepo, interrumpe la entrada de mouse de la mascota y restaura el cursor temporal. Al volver al escritorio se reanuda.
- El punto rojo opcional reemplaza temporalmente los cursores normal y de enlace. Se ajusta entre 4 y 18 px.

![Giros, acecho y saltos de Pepo en fondos claros y oscuros](assets/gestos.png)

## Bandeja e inicio con Windows

La X oculta el panel. Hacé doble clic en el icono de la bandeja para recuperarlo o clic derecho para acceder a las opciones. **Salir de Pepo** cierra la aplicación.

Podés marcar o desmarcar **Iniciar con Windows** desde el panel y la bandeja. El inicio está desactivado en una instalación nueva. Al activarlo, Pepo se abre en la bandeja al iniciar sesión. Si elegiste una copia portable, mantenela en su carpeta. Para cambiar de copia, desmarcá el inicio, elegí el destino y volvé a marcarlo. El instalador conserva los accesos de inicio existentes.

Para desinstalar, usá **Configuración → Aplicaciones → Aion Pepo**. El desinstalador quita el acceso de inicio que corresponde a la copia instalada.

## Windows download and setup

[Download the Windows ZIP](https://github.com/slipktuary/aion-pepo/releases/latest), extract it into a new folder and run **AionPepo-Setup.exe**. Choose **Actualizar** to update an existing installation in place. Run **AionPepo.exe** for portable use. Double-click the tray icon to reopen the panel. **Iniciar con Windows** toggles startup at login. **Salir de Pepo** exits. Uninstall from Windows Settings. The binaries are unsigned. Keep Windows protections enabled.

## Privacy and cursor recovery

Pepo runs offline without accounts or telemetry. It uses pointer position, mouse buttons, cursor shape and window geometry. Game detection checks the foreground process and window locally, including titles for selected Minecraft hosts. It does not record keystrokes, read chats, take screenshots or inject input.

Disabling the red pointer, pausing or exiting restores the saved Windows cursor scheme. A separate helper watches the parent process for unexpected exits. If needed, close Pepo and run `AionPepo.exe --restore-cursor` from its folder.

## Build and test

Run the following command in PowerShell on Windows with .NET Framework installed.

```powershell
.\build.ps1
```

The script uses the Windows C# compiler, runs the motion, rendering and temporary shortcut tests, verifies the embedded executable and creates a ZIP with SHA-256 checksums under `dist`. It runs without package downloads or installation.

- `src/App` contains the vector renderer, motion and behavior, window contact, tray, cursor and startup controls.
- `src/Installer` contains version detection, the confirmation dialog, file and registry rollback, and isolated installer tests.
- From a new, empty test folder, run the built installer with `--self-test` for a temporary per-user installation test, or `--detect` for a read-only check. Detection codes are 10 for install, 11 for update, 12 for repair and 1 for an error.
- The app accepts `--check-panel` for control tests and `--smoke .` for a short overlay test with its own window. Close other copies first. Actual games, monitor layouts, cursor themes and chat clients may behave differently.

[MIT License](LICENSE).
