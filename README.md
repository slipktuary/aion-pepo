# Aion Pepo 🐈

A tiny, colorful desktop cat for Windows. Pepo chases your pointer, jumps and changes coat whenever you click, and falls asleep when you stop moving. An original, offline hobby project.

![Pepo's eight coats and poses](assets/pepo-preview.png)

![Pepo aiming at the pointer with short-reach swats](assets/pepo-aim.png)

## Download · Descargar

Get the Windows ZIP from [Releases](../../releases/latest), extract it, and run `AionPepo-Setup.exe`. No administrator privileges are required. Search for **Aion Pepo** in the Start menu.

Descargá el ZIP de Windows en Releases, extraelo y ejecutá el instalador. Buscá **Aion Pepo** en Inicio. Funciona en Windows 10/11 con .NET Framework 4.x. Si Windows bloquea el ejecutable no firmado, **no desactives ninguna protección**. El código está disponible para inspección y compilación local.

## Features · Funciones

- Eight original color palettes; left/right mouse button presses change coat and trigger a jump.
- Smooth radial 2D chase and adjustable size.
- Optional taskbar play mode: Pepo perches on the top edge of the visible bottom taskbar, follows the pointer horizontally, and swats playfully toward the actual pointer, leaning from its rear paws with a short natural reach. Move away to return to free chase. No mouse clicks are simulated.
- Optional temporary red pointer for normal and link cursors; default diameter 7 px, adjustable from 4 to 18 px. Text and resize cursors stay intact.
- System tray cat icon: double-click to open the panel, right-click for settings and exit.
- Close (X), minimize, or Hide keep Pepo in the tray; **Exit** closes it and restores the Windows cursor.
- Start with Windows is opt-in and off by default; if enabled, Pepo opens in the tray on login.
- Optional game/fullscreen pause (enabled by default): hides Pepo, restores the standard cursor and stops raw mouse input while a recognized game or fullscreen window is foreground. It resumes when you return to the desktop. Toggle in the panel or tray; the preference is saved locally.
- Modo juego opcional, activado por defecto: podes desactivarlo si queres jugar con Pepo visible.
- Instalación por usuario, sin administrador; cierre y desinstalación desde Configuración > Aplicaciones instaladas.

## Privacy & safety · Privacidad y seguridad

Pepo runs offline: no accounts, telemetry, network calls, keyboard hooks, or stored activity. It queries pointer position and registers Raw Input only for mouse button events, without suppressing or injecting them. No system service or scheduled task is installed. Optional game mode classifies only the foreground process/window locally; qualifying window titles are used only for Minecraft detection in Java or its Windows host. No activity is recorded or transmitted. The optional red pointer temporarily replaces normal/link cursor images without writing the saved cursor scheme. Pausing, disabling the red point or exiting restores the Windows cursor scheme. A watchdog process checks the exact parent process and restores the scheme if it exits unexpectedly. If needed, close Pepo and run `AionPepo.exe --restore-cursor` from the installation folder.

This is unsigned hobby software, not a security-certified product. Hardware, screen scaling and Windows configurations vary. The self-test exercises motion, color transitions, cursor loading without changing it, tray icon rendering, taskbar detection, perch, swat transitions and cursor-targeted reach limits, small cursor loading, game/fullscreen classification and an isolated temporary shortcut. The interactive Windows overlay and installer have been tested on one Windows 11 PC; do not assume every configuration is validated.

## Build from source · Compilación

From a fresh checkout on Windows with .NET Framework and PowerShell:

```powershell
.\build.ps1
```

The build uses the Windows .NET Framework C# compiler, with no external packages or downloads. It generates the original cursor and icon, executes the non-interactive self-test, embeds the application into the installer, verifies the embedded hashes, and writes a ZIP and SHA-256 checksums under `dist/`. It does **not** install or start the desktop pet.

- `src/App/Program.cs`: app, animation, tray, cursor handling, startup preference, self-tests.
- `src/Installer/Setup.cs`: installer template; the build fills the payload hashes.
- `assets/pepo-preview.png`: original vector-rendered preview.

## Uninstall · Desinstalar

Choose **Salir de Pepo** in the tray first. Then remove Aion Pepo via Windows Settings > Installed apps. Its own Start Menu shortcut, optional startup shortcut and installation registration are removed. The installer does not touch unrelated files or applications.

Made for a bit of everyday joy. 🐾

## License / Licencia

[MIT](LICENSE). Free to use, modify and share subject to its terms.

