# OptiPC — Optimizador de Windows personal

Responde siempre en español. Lee también `CLAUDE.local.md` si existe (notas privadas que no se suben a GitHub).

## Qué es
App de escritorio para optimizar Windows, estilo CeitoTweaks pero enfocada **solo en optimización**
(nada de entrenador de puntería, clips ni comandos de voz por ahora). Proyecto personal de uso privado.

## Equipos objetivo
- Portátiles gamer con dos gráficas: NVIDIA dedicada + Intel integrada (Optimus), Windows 11.
- Portátiles con procesador Ryzen y gráfica AMD integrada.
- Debe funcionar con un antivirus de comportamiento activo (se prueba con Bitdefender).

## Requisitos (no negociables)
1. Interfaz visual (nada de menús en consola).
2. **100 % local:** ninguna conexión a internet ni a servidores externos, ninguna descarga, ninguna telemetría.
3. Cada cambio se puede deshacer: guardar el valor original antes de tocarlo y ofrecer punto de restauración.
4. Cada ajuste marcado como **Seguro / Precaución / Riesgoso**, con explicación honesta de la contra.
5. Solo ajustes con efecto real y documentado. Nada de placebo (ej.: tocar HPET, desactivar mitigaciones
   de Spectre, "Nagle off" como mejora general, etc.).
6. Detectar el hardware y ocultar lo que no aplica (ej.: ajustes NVIDIA en un equipo AMD).

## Historia: por qué la v1 fue bloqueada
La v1 era un único script PowerShell + WPF (`OptiPC.ps1` + `OptiPC.bat`). **Bitdefender Advanced Threat
Defense la bloqueó** (`SuspiciousBehavior` / `Atc4.Detection`) y puso en cuarentena el .ps1, el .bat,
la DLL temporal que genera `Add-Type` en `%TEMP%`, y de paso dos archivos de NVIDIA
(`MessageBusRouter`, `NvMessageBusBroadcast`).
No era malware, pero se comportaba como tal. Causas probables:
- Ocultaba su propia ventana de consola (`ShowWindow(GetConsoleWindow(), 0)`) y usaba `-WindowStyle Hidden`.
- `-ExecutionPolicy Bypass` + auto-elevación a administrador.
- `Add-Type` compilando C# en tiempo de ejecución (deja DLLs con nombre aleatorio en `%TEMP%`).
- Cambios masivos de registro y servicios desde PowerShell.

## Reglas para la versión nueva
- **No usar scripts PowerShell como app principal.** La v2 es una app compilada normal en C# + WPF
  sobre .NET 10 (ver "Decisiones técnicas de la v2").
- No ocultar ventanas, no compilar código en tiempo de ejecución, no escribir ejecutables en `%TEMP%`,
  no lanzar PowerShell oculto, no ofuscar nada.
- Hacer los cambios con APIs directas (Microsoft.Win32.Registry, ServiceController, powercfg visible)
  y registrar cada acción en un log legible.
- Antes de probarla en un PC real: probarla con Bitdefender activo y, si es posible, en una máquina
  virtual. Si Bitdefender la marca igual, **no** pedir que se desactive el antivirus; buscar la causa o
  reportar falso positivo a Bitdefender.
- No tocar archivos ni servicios de NVIDIA más allá de lo listado abajo.

## Funciones de la v1 que se quieren conservar
- **Inicio:** resumen del equipo, espacio en disco, "Aplicar recomendados" (solo Seguros),
  "Crear punto de restauración", "Deshacer todos los cambios", consejos según el equipo
  (cargador conectado, NitroSense/MyASUS en modo Rendimiento, drivers al día).
- **Juegos:** Modo Juego, apagar Game DVR, prioridad MMCSS para juegos, optimizaciones de juegos en ventana
  (Win11), HAGS (solo GPU dedicada, Precaución), quitar aceleración del mouse, quitar aviso de Teclas especiales.
- **Energía:** plan Máximo rendimiento duplicado (Precaución en portátil), desactivar Power Throttling,
  desactivar Inicio rápido.
- **Windows:** Edge sin segundo plano, quitar sugerencias/apps promocionadas, Widgets (Win11) / Noticias e
  intereses (Win10), quitar Bing del menú Inicio, apps de la Tienda en segundo plano (Precaución),
  transparencias y animaciones (recomendado solo con gráfica integrada).
- **Privacidad:** telemetría (DiagTrack, dmwappushservice, AllowTelemetry), ID de publicidad,
  experiencias personalizadas, historial de actividad, telemetría de NVIDIA si existe el servicio.
- **Red:** no compartir actualizaciones (DODownloadMode=0), que Windows no apague la tarjeta de red.
- **Gráfica:** elegir qué .exe usa la GPU de alto rendimiento (HKCU\Software\Microsoft\DirectX\UserGpuPreferences,
  `GpuPreference=2;`), guías de Panel NVIDIA y AMD Adrenalin.
- **Almacenamiento:** limpieza de temporales/Windows Update/volcados/cachés (sin seguir uniones de carpetas),
  desactivar hibernación, carpetas más pesadas, limpieza DISM visible.
- **Programas de inicio:** activar/desactivar entradas de Run y carpeta Inicio usando las claves StartupApproved
  (igual que el Administrador de tareas).

## Decisiones técnicas de la v2 (dic. 2026)
- **C# + WPF, .NET 10 (LTS hasta nov. 2028).** No .NET 8: su soporte terminó en nov. 2026.
- **Sin paquetes NuGet.** Solo lo que traen `Microsoft.NETCore.App` y `Microsoft.WindowsDesktop.App`.
  Verificado en dic. 2026: `ServiceController` (System.ServiceProcess.ServiceController) y `System.Management`
  (WMI) **no** vienen en el framework, requieren NuGet. Por eso:
  - Punto de restauración: `SRSetRestorePointW` (srclient.dll) por P/Invoke, no WMI. Requiere administrador
    y Protección del sistema activa en C:. Windows omite el punto si ya se creó otro en las últimas 24 h
    (`SystemRestorePointCreationFrequency`); avisarlo en la interfaz.
  - Servicios (telemetría, etc.): **pendiente de decidir** antes de la etapa que los toque:
    P/Invoke a advapi32 (`OpenSCManager`/`ChangeServiceConfig`) o el paquete oficial de Microsoft.
- Detección de hardware **sin WMI**: registro (CPU, BIOS, clase de adaptadores de pantalla por `VEN_`),
  `GlobalMemoryStatusEx` y `DriveInfo`.
- P/Invoke declarado con `[DllImport]` (compilado), nunca código generado en tiempo de ejecución.
- Aceleración del mouse: `SystemParametersInfo(SPI_SETMOUSE)` con `SPIF_UPDATEINIFILE | SPIF_SENDCHANGE`,
  para que se aplique al momento sin cerrar sesión.
- Respaldo de valores originales en `%LOCALAPPDATA%\OptiPC\backup.json` (no se sobrescribe si ya existe)
  y log legible en `%LOCALAPPDATA%\OptiPC\log.txt`.
- Compilación "aburrida": carpeta normal, sin single-file, sin recorte, sin ofuscar, con metadatos de versión.
- Repositorio: https://github.com/JuiceeWrldd/optiPC.git (rama `main`). Código en `src/OptiPC/`.

## Plan por etapas (probar con Bitdefender activo al final de cada una)
1. **Etapa 1 (actual):** manifiesto `asInvoker` (sin administrador). Ventana + detección de hardware +
   3 ajustes Seguros en HKCU: Game DVR, aceleración del mouse, ID de publicidad.
2. **Etapa 2:** manifiesto `requireAdministrator` + punto de restauración con `SRSetRestorePointW`.
3. Después: crecer por secciones (Juegos, Energía, Windows, Privacidad...), probando cada vez.
Si Bitdefender marca la app en una etapa, el cambio de esa etapa es el sospechoso.

## Estado
- Nov. 2026: v1 bloqueada por el antivirus y descartada.
- Dic. 2026: etapa 1 escrita y compilada; el antivirus no la alertó.
