# Diagnóstico USB y primera prueba de corte — EH721 / KH-720

**Aplicación:** CutStudio v0.2.0 · Windows 10/11 x64  
**Caso:** error de comunicación `The write timed out` al enviar el diseño de prueba.

> La etiqueta del equipo indica EH721; el panel coincide con variantes KH-720. La interfaz USB y el protocolo de esta unidad aún no se han confirmado. No se requiere instalar de nuevo CutStudio para realizar el diagnóstico.

## Comprobación rápida (recomendada)

Descarga [Comprobar_Plotter_USB.cmd](../drivers/Comprobar_Plotter_USB.cmd) mediante el botón de descarga de archivos de GitHub (Download raw file). Guarda el archivo con su extensión `.cmd`. Cierra cualquier aplicación de corte y ejecútalo solo si confías en su origen. Sigue los dos pasos de desconexión y conexión. No instala controladores, no cambia la configuración ni transmite al plotter.

La pantalla muestra si Windows detectó un puerto USB-serial, una interfaz USB sin COM, un posible error USB o ningún dispositivo USB nuevo. Solo una conexión USB-serial sana es candidata para CutStudio v0.2; el resultado no confirma que el plotter acepte HP-GL. Si Windows bloquea la ejecución, no desactives las protecciones: usa el procedimiento manual de esta guía.

## 1. Cerrar la aplicación y comprobar el equipo

1. Cierra CutStudio y cualquier software de corte.
2. Desconecta el cable USB del computador.
3. Enciende el plotter. Retira la cuchilla o utiliza un portabolígrafos compatible sobre material de prueba. Mantén manos y objetos fuera de las partes móviles.
4. Comprueba que la pantalla muestre Speed y Force. La tecla MOVE puede realizar una prueba interna en algunas variantes; consulta el manual de tu unidad. Si no responde, revisa el estado del panel antes de intentar enviar comandos.
5. Conecta el cable USB directamente al PC, sin hub.

## 2. Identificar el dispositivo en Windows

1. Pulsa **Windows + R**.
2. Escribe `devmgmt.msc` y pulsa Enter.
3. Abre **Puertos (COM y LPT)**, **Controladoras de bus serie universal**, **Otros dispositivos** e **Impresoras**, si aparecen.
4. Desconecta y reconecta el cable USB del plotter. Observa qué entrada desaparece y vuelve a aparecer.
5. Haz clic derecho en esa entrada → **Propiedades** → **Detalles** → **Id. de hardware**. Copia todos los identificadores y revisa en General el estado del dispositivo.

### Comprobación precisa con PowerShell

Abre Windows PowerShell. Con el plotter encendido pero el USB desconectado, ejecuta:

```powershell
$antes = @(Get-PnpDevice -PresentOnly)
```

Conecta el cable, espera unos segundos y ejecuta en la misma ventana:

```powershell
$despues = @(Get-PnpDevice -PresentOnly)
$nuevos = @($despues | Where-Object {
    $_.InstanceId -notin $antes.InstanceId
})
$nuevos | Format-List Status, Class, FriendlyName, InstanceId
foreach ($d in $nuevos) {
    Get-PnpDeviceProperty -InstanceId $d.InstanceId `
        -KeyName 'DEVPKEY_Device_HardwareIds' `
        -ErrorAction SilentlyContinue |
        Format-List InstanceId, Data
}
```

Para listar exclusivamente los puertos presentes:

```powershell
Get-PnpDevice -Class Ports -PresentOnly |
    Format-Table Status, FriendlyName, InstanceId -AutoSize -Wrap
```

También puedes ejecutar `Diagnostico_USB.cmd` desde la carpeta Controladores del paquete de CutStudio.

## 3. Interpretar el resultado

| Resultado | Qué hacer |
| --- | --- |
| USB-SERIAL CH340 / CH341 (COMx), estado OK | Selecciona ese COM en CutStudio. Confirma que desaparece al desconectar el plotter. |
| USB Serial Port (COMx) | Verifica el ID de hardware y que corresponde al plotter. Usa el COM asignado. |
| Serie estándar sobre el vínculo Bluetooth (COM3/COM4) | No seleccionar para una conexión USB. En el diagnóstico inicial estos dos puertos eran Bluetooth. |
| USB Printing Support / Compatibilidad con impresoras USB | No es un COM. La v0.2 solo transmite por COM; documenta la interfaz para evaluar soporte USB directo. No sustituyas el driver por WinUSB indiscriminadamente. |
| Dispositivo desconocido con VID/PID | Identifica el fabricante y el controlador exacto. |
| USB desconocido / error de descriptor | Prueba cable, otro puerto y otro PC antes de instalar controladores. |
| No aparece ningún dispositivo nuevo | Revisa cable de datos, conectores, alimentación y prueba en otro PC. Un driver adicional no resuelve necesariamente un fallo de enumeración. |

## 4. Controlador USB

El CH340/CH341 es candidato, no un chipset confirmado. Si el ID de hardware corresponde a estos chips (por ejemplo, USB\\VID_1A86&PID_7523, común en CH340), utiliza el instalador del fabricante:

- [WCH CH341SER.EXE — descarga oficial](https://www.wch-ic.com/downloads/CH341SER_EXE.html).
- Windows 10/11: controlador de puerto COM virtual.

Si ya se instaló, no es necesario repetirlo mientras Windows no identifique el dispositivo. Para otro VID/PID, consulta el controlador del fabricante correspondiente. No desactives Defender, SmartScreen ni la exigencia de firma.

## 5. Configurar CutStudio

1. Abre CutStudio.
2. Pulsa **Actualiza puertos**.
3. En **Puerto COM**, selecciona exclusivamente el puerto USB identificado en el paso 2.
4. Introduce estos parámetros de partida, solo tras confirmar compatibilidad con el manual o perfil del equipo:

| Parámetro | Valor inicial por validar |
| --- | --- |
| Puerto | COM asignado al USB |
| Baudios | 9600 |
| Bits de datos, paridad, parada | 8N1 |
| Control de flujo | Sin control |
| Unidades por mm X | 40 |
| Unidades por mm Y | 40 |
| Protocolo | HP-GL |

No confundas 720 mm de alimentación nominal con ancho efectivo de corte. No aumentes el área de trabajo sin verificarla. No marques la opción de envío superior a 2 KB durante la prueba inicial.

## 6. Ejecutar la primera prueba

1. Comprueba el origen físico, la trayectoria libre y la fijación del material. Mantén la cuchilla retirada o usa portabolígrafos.
2. Selecciona **Diseño de prueba**: el diseño integrado mide 50 × 50 mm.
3. Verifica las dimensiones, los contornos y que el espejo y los ejes sean apropiados.
4. Marca **Confirmé puerto, origen y escala** únicamente cuando estén verificados.
5. Pulsa **Enviar al plotter** y acepta la confirmación.
6. Observa el resultado sin acercarte al cabezal. Si hay movimiento inesperado, usa el control físico de parada previsto por el equipo.
7. Mide el resultado y ajusta las unidades/mm solo si hay comunicación funcional.

**Imprimir prueba** genera una prueba visual para una impresora Windows, no envía el corte al plotter. **Exportar PLT** guarda los comandos de corte sin transmitirlos.

## 7. Si reaparece `The write timed out`

1. No reenvíes repetidamente el trabajo: puede haber datos pendientes en el dispositivo.
2. Verifica que el COM seleccionado no sea Bluetooth y que corresponda al USB.
3. Cierra otras aplicaciones que puedan usar el mismo puerto.
4. Revisa el estado del dispositivo y el cable.
5. Confirma en el manual o perfil del equipo los baudios y el control de flujo antes de cambiarlos.
6. Si Windows reconoce solo una interfaz USB de impresora, detén las pruebas COM: la aplicación v0.2 todavía no la soporta directamente.

## 8. Evidencias para reportar

- Modelo de la etiqueta física y versión de Windows.
- Captura del Administrador de dispositivos con el USB conectado.
- Resultado de PowerShell de los pasos anteriores: nombre, clase, estado, VID/PID y COM (si existe).
- Resultado de la prueba interna del panel.
- Captura del error y parámetros seleccionados en CutStudio.

Al compartir evidencias públicamente, oculta cualquier número de serie o dato personal. No publiques credenciales.

## Estado de compatibilidad

La aplicación ya se ejecutó en Windows y muestra la prueba de calibración. El intento mediante COM4 agotó su tiempo de espera; ese COM estaba identificado previamente como Bluetooth. Todavía no se ha validado la comunicación física USB ni el corte desde el programa. La siguiente mejora propuesta es detectar VID/PID, distinguir Bluetooth de USB y evaluar transporte USB directo según la interfaz encontrada.

## Referencias

- [Microsoft — Get-PnpDevice](https://learn.microsoft.com/es-es/powershell/module/pnpdevice/get-pnpdevice)
- [Microsoft — Identificadores de hardware](https://learn.microsoft.com/en-us/windows-hardware/drivers/install/hardware-ids)
- [Manual de instalación de CutStudio](Instalacion-y-calibracion.md)
