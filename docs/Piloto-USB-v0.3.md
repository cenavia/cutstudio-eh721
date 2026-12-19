# CutStudio EH721 v0.3.0 — piloto USB STM32

La unidad física se presentó como XLI STM32 USB DEVICE, VID 0483, PID 5750, y USBPRINT / UnknownPrinter, sin puerto COM propio. Los COM3/COM4 del diagnóstico eran Bluetooth. El piloto utiliza la interfaz USBPRINT nativa si está registrada y asociada a ese VID/PID (incluyendo su nodo padre); no cambia controladores. Estos IDs pueden ser reutilizados por otros equipos STM32: confirma la identidad física desconectando y reconectando el USB. No conecta impresoras arbitrarias.

## Instalación y prueba

1. Descarga el instalador piloto desde Releases, una vez que la compilación y la autoprueba de Windows hayan terminado correctamente. Verifica SHA-256. El EXE es autónomo, sin firma Authenticode. No desactives medidas de seguridad si Windows lo bloquea.
2. Instala en tu perfil de Windows; v0.2 queda separada.
3. Enciende el plotter y conecta USB directamente. Cierra otros programas de corte o impresión.
4. Abre CutStudio EH721 v0.3. Al detectar un único USBPRINT del perfil, lo selecciona. La barra superior indica detección; se actualiza periódicamente. Si sólo se detecta el nodo USB pero no USBPRINT, revisa el controlador nativo de Windows. No instales CH340 ni reemplaces por WinUSB para esta prueba.
5. Pulsa **Comprobar acceso (sin corte)**. Abre y cierra el dispositivo sin transmitir datos. No confirma la respuesta HP-GL. Si falla, captura el error Win32; no fuerces permisos o drivers.
6. Retira la cuchilla o instala portabolígrafo. Configura origen, material, velocidad y presión seguros en el panel. Pulsa **Diseño de prueba**. Comprueba el tamaño de 50 mm, la orientación, el margen y el ancho útil real.
7. Marca **Confirmé puerto, origen y escala** sólo tras comprobarlo. Pulsa Enviar al plotter y acepta la advertencia física. En USB directo no se usan baudios ni control de flujo.
8. Verifica físicamente el resultado y mide el patrón. Si falla, no repitas el envío hasta comprobar que el equipo no conserva datos. Mantén acceso al control de parada física.

## Estados y límites

- Detectado: Windows expone una interfaz del perfil.
- Acceso comprobado: se abrió y cerró la interfaz; no se enviaron comandos.
- Datos transmitidos: Windows completó la escritura; no acredita corte ni interpretación HP-GL.
- Se excluyen entradas Bluetooth conocidas. Otros COM se pueden seleccionar manualmente y deben identificarse físicamente.
- El transporte USB usa SetupAPI y CreateFile/WriteFile overlapped con cancelación local y límite de 2 KiB. Una cancelación puede esperar al controlador y no detiene la mecánica.
- No se crean colas de impresión ni se instala driver. Si USBPRINT no permite escritura directa en esta variante, habrá que evaluar una cola RAW específica o el protocolo del fabricante.
- No hay validación física todavía, acuse de recibo del firmware, ni confirmación de 40 unidades/mm. La autoprueba CI sólo verifica extracción runtime, geometría y enumeración Windows sin enviar comandos.
- El modo de impresión en papel no corta. Se mantiene CDR/SVG y exportación PLT.
