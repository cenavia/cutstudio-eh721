# CutStudio EH721

Aplicación de escritorio autónoma para Windows 10/11 x64 orientada a preparar y enviar diseños de corte al plotter EH721 por USB directo o puerto COM. C# / .NET 10, WinForms y geometría WPF. No necesita Inkscape ni CorelDRAW instalados.

## Versión 0.10.0 — operaciones por capas y colores

[Descargar instalador v0.10.0](https://github.com/cenavia/cutstudio-eh721/releases/download/v0.10.0-pilot.9/CutStudio_EH721_v0.10.0_USB_Piloto.zip) · [Manual de operaciones](https://github.com/cenavia/cutstudio-eh721/blob/pilot/v0.10-operations/docs/Manual_CutStudio_v0.10_Operaciones.md) · [Compilación y pruebas Windows](https://github.com/cenavia/cutstudio-eh721/actions/runs/50573700509).

Filtra corte (incluidos interiores), doblez, perforación y marcado; protege referencias y excluye grupos sin clasificar. Los colores sugieren operaciones, no autorizan corte. Conserva las coordenadas del diseño completo y exige confirmar la herramienta de las operaciones distintas de corte. No cambia fuerza ni herramienta automáticamente. La conversión CDR puede perder nombres de capas; verifique la clasificación. El perfil USB ampliado sigue siendo experimental. Código en `pilot/v0.10-operations`. Compilación y pruebas Windows aprobadas; validación en hardware pendiente.

## Versión 0.9.0 — optimización geométrica

[Descargar instalador](https://github.com/cenavia/cutstudio-eh721/releases/download/v0.9.0-pilot.8/CutStudio_EH721_v0.9.0_USB_Piloto.zip) · [Manual](https://github.com/cenavia/cutstudio-eh721/blob/pilot/v0.9-geometry/docs/Manual_CutStudio_v0.9_Geometria.md) · [Regresiones](https://github.com/cenavia/cutstudio-eh721/releases/download/v0.9.0-pilot.8/regression-result.txt).

Comparación visual original/optimizado, tolerancia y desviación medida, deduplicación exacta de contornos cíclicos/inversos y protección contra cruces propios introducidos. Compilación y pruebas Windows aprobadas; hardware pendiente. Instalación independiente.

## Versión 0.8.0 — USB extendido y optimización geométrica

[Descargar instalador](https://github.com/cenavia/cutstudio-eh721/releases/download/v0.8.0-pilot.7/CutStudio_EH721_v0.8.0_USB_Piloto.zip) · [Manual ASD-STE100 adaptado](https://github.com/cenavia/cutstudio-eh721/releases/download/v0.8.0-pilot.7/Manual_CutStudio_v0.8_ASD-STE100.html) · [Molde de cartera](https://github.com/cenavia/cutstudio-eh721/releases/download/v0.8.0-pilot.7/Cartera_Hombre_Modelo.zip).

Perfiles USB persistentes con autorización ampliada por sesión, transmisión de comandos completos por bloques y pausas, progreso por bytes de Windows, optimización geométrica opcional y eliminación de contornos exactos duplicados. Prueba Windows simulada: cartera 486 contornos, 74310 bytes, 460 × 268 mm; bloques equivalentes, cancelación y progreso aprobados. El flujo de hasta 2048 bytes se conserva. No se ha validado el búfer ni el corte físico de los trabajos ampliados. Use portabolígrafo y aumente el tamaño gradualmente. No se incluyen todavía nesting ni selección de capas. Instalación independiente.

## Versión 0.7.0 — corrección del molde Modelo11

[Descargar instalador v0.7.0](https://github.com/cenavia/cutstudio-eh721/releases/download/v0.7.0-pilot.6/CutStudio_EH721_v0.7.0_USB_Piloto.zip) · [Guía](https://github.com/cenavia/cutstudio-eh721/blob/pilot/v0.7-hpgl/docs/CutStudio-v0.7-HPGL.md) · [Resultados de regresión](https://github.com/cenavia/cutstudio-eh721/releases/download/v0.7.0-pilot.6/regression-result.txt).

Compacta trabajos HP-GL superiores al límite USB de 2048 bytes sin modificar las coordenadas. Modelo11_Corte.svg pasó de 2084 a 1836 bytes, con tres contornos y 364 × 460 mm; secuencia equivalente y botón habilitado con USB simulado. Mantiene límite USB y detección automática. Falta validar físicamente comandos compactos con este firmware. Instalación separada.

## Versión 0.6.0 — conexión USB automática

[Descargar instalador v0.6.0](https://github.com/cenavia/cutstudio-eh721/releases/download/v0.6.0-pilot.5/CutStudio_EH721_v0.6.0_USB_Piloto.zip) · [Guía paso a paso](https://github.com/cenavia/cutstudio-eh721/blob/pilot/v0.6-autoconnect/docs/CutStudio-v0.6-Conexion.md).

Detecta y comprueba automáticamente USBPRINT 0483:5750, reintenta el acceso, revoca la autorización al desconectar y no reanuda cortes automáticamente. Pruebas Windows de conexión simulada, geometría y UI aprobadas. Instalación independiente de v0.5; prueba física pendiente.

## Versión 0.5.0 — interfaz renovada

[Descargar instalador v0.5.0](https://github.com/cenavia/cutstudio-eh721/releases/tag/v0.5.0-pilot.4) · [Vista previa ejecutada en Windows](https://github.com/cenavia/cutstudio-eh721/releases/download/v0.5.0-pilot.4/layout-preview.png).

Nuevo icono propio de CutStudio, alineación de paneles, campos compactos y controles de corte fijos. Validaciones automatizadas de compilación, geometría y visibilidad en dos tamaños de ventana aprobadas. Motor de corte v0.4 conservado. La versión nueva requiere comprobación física; se instala aparte de v0.4.

## Versión 0.4.0 — piloto de interfaz y protocolo

[Descargar v0.4.0 piloto](https://github.com/cenavia/cutstudio-eh721/releases/tag/v0.4.0-pilot.2) · [Guía de prueba](https://github.com/cenavia/cutstudio-eh721/blob/pilot/v0.4-ui/docs/Piloto-v0.4-Interfaz-y-protocolo.md).

Interfaz con pestañas Conexión, Material, CDR y Registro; botones de envío fijos, estado del último envío y registro copiable. HP-GL inicializado y DMPL USB experimental. Compilación y autoprueba Windows aprobadas sin hardware; el corte físico no está validado. Instalación separada de v0.3.

## Versión 0.3.0 — piloto experimental USB STM32

[Descargar instalador v0.3.0 piloto](https://github.com/cenavia/cutstudio-eh721/releases/tag/v0.3.0-pilot.1) · [Guía de prueba USB](https://github.com/cenavia/cutstudio-eh721/blob/pilot/v0.3-usb/docs/Piloto-USB-v0.3.md).

Detecta USBPRINT del perfil `0483:5750`, filtra Bluetooth y comprueba acceso sin enviar comandos. Conserva COM y conversión CDR/SVG. Compilación y autoprueba Windows sin hardware aprobadas; la compatibilidad de escritura y corte físicos sigue pendiente. Se instala aparte de v0.2 y no sustituye controladores.

## Versión 0.2.0 — piloto

- Importación CDR con libcdr 0.1.11 y librevenge integrados; SVG nativo.
- Vista previa vectorial, dimensiones, espejo, márgenes y calibración X/Y.
- Exportación PLT/HP-GL y transmisión serial con confirmación manual.
- Instalador EXE autónomo; diagnóstico USB y enlaces a drivers oficiales.

Descarga el paquete de instalación en **Releases**. Consulta [instalación, configuración y calibración](docs/Instalacion-y-calibracion.md) antes de conectar el plotter.

Si Windows no detecta el plotter o aparece `The write timed out`, sigue la [guía de diagnóstico USB y primera prueba de corte](docs/Diagnostico-USB-y-prueba-de-corte.md).

## Estructura

- `src/CutStudio/`: código C#, proyecto y recurso de conversión nativo (incluye licencias y manifiestos).
- `drivers/`: diagnóstico USB y selección de controladores oficiales.
- `examples/`: muestras SVG para calibración sin cuchilla.
- `docs/`: documentación y SHA-256 del instalador.

## Compilar desde código fuente

Requiere SDK .NET 10 solamente para desarrollo:

```powershell
dotnet restore src/CutStudio/CutStudio.csproj
dotnet publish src/CutStudio/CutStudio.csproj -c Release -r win-x64 --self-contained true -o publish
```

Renombra `publish/CutStudio.exe` a `CutStudio_Setup.exe` para ejecutar su modo instalador. El ejecutable publicado es autónomo y no requiere SDK.

## Estado y seguridad física

Compilación Windows x64 realizada desde Linux; dependencias nativas verificadas contra hashes de sus paquetes. La ejecución en Windows, la importación de archivos CDR del usuario y la comunicación física con el EH721 están pendientes. La unidad USB no está identificada todavía; no instales drivers a ciegas. El instalador no tiene firma Authenticode.

Prueba primero con portabolígrafos o cuchilla retirada. Los valores de conexión son hipótesis, no datos confirmados del dispositivo. Cancelar transmisión no garantiza detener el movimiento físico. El programa no incluye registro óptico, DMPL ni compensación de cuchilla.

## Licencias

El código original se publica en repositorio público sin asignar licencia open source por defecto. Los componentes de terceros conservan sus licencias; consulta [THIRD_PARTY](src/CutStudio/THIRD_PARTY.md) y los avisos contenidos en `runtime.zip` antes de redistribuir el producto.
