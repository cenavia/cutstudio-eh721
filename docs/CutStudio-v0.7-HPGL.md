# CutStudio v0.7.0 — corrección para Modelo11
El usuario reportó Modelo11_Corte.svg (364 × 460 mm, 3 contornos, 2084 bytes) con USB conectado y autorización marcada, pero envío bloqueado por el límite piloto de 2048 bytes.

## Procedimiento
1. Cierre las versiones anteriores e instale el nuevo EXE. El controlador se conserva; se instala en carpeta independiente.
2. Conecte el EH721 por USB, espere el estado verde de acceso comprobado.
3. Abra Modelo11_Corte.svg (NO Modelo11_Completo.svg: contiene líneas de doblez).
4. Mantenga HP-GL inicializado, ancho de diseño 364 mm, material real suficiente, origen confirmado. La aplicación compacta automáticamente HP-GL cuando el flujo anterior supera 2048 bytes, agrupando como máximo cuatro parejas de coordenadas consecutivas en PD. La secuencia de puntos, orden de contornos, márgenes, dimensiones y estados de cuchilla se conservan. Los trabajos pequeños y DMPL mantienen su codificación anterior.
5. Revise tamaño y número de contornos en la vista previa. Marque la confirmación de origen, escala y dispositivo. El botón se habilita si el trabajo cabe en el límite USB.
6. Primera prueba de HP-GL compacto: use papel de descarte y portabolígrafo o cuchilla retirada. Compruebe todos los contornos y las dos perforaciones. No se ha comprobado el soporte de PD con varias coordenadas en este firmware físico.
7. Si el botón sigue bloqueado, lea el motivo visible abajo. El límite total de 2048 bytes sigue vigente para USB; los trabajos que lo superen aún después de compactarse se deben dividir en diseños independientes. No se implementa streaming de trabajos grandes sin validar control de flujo y búfer del equipo. El controlador Windows informa escritura, no finalización de corte.

Pruebas Windows: fixture del SVG real, comparación de flujo expandido antes/después, conservación de trabajos pequeños y DMPL, interfaz y conexión simulada, habilitación del botón para Modelo11 y bloqueo de trabajo mayor.
