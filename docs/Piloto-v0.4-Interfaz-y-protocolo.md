# CutStudio v0.4.0 - interfaz y diagnóstico de envío (piloto)

La v0.3 ya identificó el STM32 de la unidad (0483:5750) y abrió USBPRINT. El usuario informó que después de confirmar el envío no hubo movimiento. La v0.4 no da por resuelta la comunicación física.

## Instalar

Descarga el ZIP publicado en Releases, verifica SHA-256, extrae y ejecuta CutStudio_Setup_v0.4.0.exe. No está firmado; no desactives las protecciones. Es autónomo y se instala en una carpeta independiente.

## Qué cambió

- Ventana maximizada inicialmente, con cuatro pestañas: Conexión, Material, CDR y Registro.
- Botones Enviar al plotter, Cancelar y confirmación fijos en la parte inferior, fuera del scroll de las pestañas. El estado de último envío permanece separado de los mensajes de preparación.
- CDR: estado de los archivos del motor, verificación de recursos y acceso al diagnóstico. No necesita Inkscape.
- Registro copiable con hora, protocolo, dispositivo, bytes, comandos y resultado. No se sube a Internet.
- Protocolo HP-GL inicializado con IN y SP1 como alternativa al básico de la v0.3. DMPL experimental sólo por USB directo. Valores iniciales al cambiar de protocolo: 40 unidades/mm HP-GL, 39.370 unidades/mm DMPL, por validar. No hay envío automático ni cola RAW nueva.

## Primera prueba

1. Antes de conectar, comprueba que no hay un trabajo pendiente de la sesión anterior. Retira la cuchilla o usa portabolígrafo compatible y papel; no coloques manos en la trayectoria. Ten disponible la parada física.
2. Enciende el plotter, conecta USB y abre v0.4. Comprueba que el panel físico esté en modo normal, Speed / Force. Si está en modo MOVE u Offline, consulta el manual antes de enviar.
3. En Conexión, elige el STM32 USB directo. Pulsa Comprobar acceso (sin corte).
4. Carga Diseño de prueba (50 mm) y verifica origen, escala, orientación y márgenes. Los comandos de inicialización podrían cambiar ajustes o mover el equipo, según firmware.
5. Selecciona HP-GL inicializado (IN/SP1), verifica los parámetros y confirma origen/escala/dispositivo.
6. Pulsa Enviar al plotter una sola vez y confirma el aviso. Observa la barra fija y el cabezal.
7. Si Windows acepta los bytes pero no hay movimiento, copia el Registro y compártelo. No repitas el trabajo ni cambies a DMPL mientras exista posibilidad de datos pendientes. Confirma la prueba interna del panel. Después de verificar ausencia de trabajos pendientes, se puede evaluar DMPL experimental de manera supervisada siguiendo el mismo procedimiento.
8. DMPL está restringido a USB directo; su variante de inicialización y unidades no están validadas con este firmware. No uses material definitivo hasta medir el patrón.

Windows puede completar la escritura aunque el firmware ignore los comandos. El indicador no confirma corte físico. La cancelación local no garantiza detener la máquina. Aún no hay validación de transporte RAW mediante cola ni acuse de recibo del firmware.

## Referencias de compatibilidad

- https://signcut.freshdesk.com/support/solutions/articles/19000160678-my-cutter-model-is-not-included-in-the-supported-machines-list-
- https://wiki.hackerspace-bielefeld.de/index.php?title=Schneidplotter
- https://en.wikipedia.org/wiki/DMPL

La compatibilidad de cada protocolo de esta unidad debe comprobarse físicamente.
