# CutStudio EH721 v0.6.0 — piloto USB automático

Instala el EXE de este paquete en Windows x64. No reinstala ni sustituye el controlador USB existente. La instalación es independiente de v0.5 (cierra cualquier instancia anterior).

1. Inicia CutStudio con el plotter desconectado. El encabezado indicará que espera el USB.
2. Conecta y enciende el plotter EH721. Windows debe reconocer VID 0483 / PID 5750 con una interfaz USBPRINT. Para una sola interfaz USB compatible, CutStudio selecciona automáticamente el equipo y comprueba el acceso abriendo y cerrando el dispositivo, sin escribir comandos.
3. El estado verde **Conectado · acceso comprobado** significa que Windows permite abrir el dispositivo. No significa que el plotter haya ejecutado ningún corte.
4. Si el dispositivo aparece pero el acceso falla, revisa el cable y el controlador en el Administrador de dispositivos. La aplicación reintenta el acceso en aproximadamente 10 segundos (más el intervalo de detección); puedes pulsar Comprobar acceso. El Registro muestra el error de Windows. No se abren automáticamente puertos COM; Bluetooth se excluye.
5. Abre Diseño de prueba, revisa material, escala, origen y protocolo HP-GL inicializado, y confirma la casilla de seguridad. Realiza una prueba con portabolígrafo o cuchilla retirada. Pulsa Enviar al plotter y confirma el movimiento.
6. Desconecta y conecta de nuevo con el equipo inactivo. Se vuelve a comprobar el acceso; el diseño y la configuración actual se conservan durante la sesión, pero tendrás que confirmar nuevamente el origen, escala y dispositivo. No se reenvía ningún trabajo.
7. Si se desconecta durante la transmisión, se solicita cancelación local cuando llega la notificación de retirada. No garantiza detener la máquina ni elimina su buffer. Inspecciona el equipo antes de cualquier nuevo envío.

Se usan notificaciones de interfaz USB/USBPRINT de Windows (450 ms de agrupación según eventos), con detección periódica de respaldo cada 3,5 segundos. Si hay varias interfaces compatibles, selecciona la correcta. Si eliges un COM manualmente, no se cambia automáticamente a USB mientras esté seleccionado.

Motor CDR, HP-GL, DMPL experimental, geometría y límite USB de 2048 bytes conservados. La autoprueba de conexión simula dispositivos, no usa hardware real. El instalador no está firmado. La validación física de v0.6 queda pendiente.
