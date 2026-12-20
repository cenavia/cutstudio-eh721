# CutStudio EH721 0.10 — Operaciones por capa y color

Guía de operación en español, adaptada a los principios de ASD-STE100: instrucciones directas, términos constantes y una acción por paso. No constituye una certificación ASD-STE100.

## 1. Preparación
1. Instale la versión 0.10 en Windows x64. Conserve la versión anterior.
2. Conecte el plotter por USB. Espere el estado de acceso comprobado.
3. Seleccione HP-GL inicializado (IN/SP1), si es el protocolo validado en su máquina.
4. Retire la cuchilla para las primeras pruebas. Instale un portabolígrafo compatible según el fabricante.
5. Fije el material y el origen. Mantenga las manos fuera de la zona de movimiento.

## 2. Prepare el archivo en CorelDRAW
1. Trabaje en milímetros, a escala 1:1.
2. Cree grupos o capas con los nombres CORTE, INTERIOR, DOBLEZ, PERFORACION, MARCADO y REFERENCIA.
3. Convierta los textos que sean trayectorias a curvas. Retire imágenes, efectos y objetos duplicados.
4. Exporte SVG simple con estilo en cada objeto o grupo. También puede abrir un CDR.
5. Compruebe los grupos después de importar. La conversión CDR puede perder los nombres de capa. Si ocurre, asigne los grupos por color de forma manual.

| Grupo | Operación | Color sugerido |
|---|---|---|
| CORTE | Corte exterior | Rojo |
| INTERIOR | Corte interior (se envía junto con Corte) | Verde |
| DOBLEZ | Hendido o trazado | Azul |
| PERFORACION | Perforación compatible con herramienta instalada | Amarillo |
| MARCADO | Marcado o trazado | Naranja |
| REFERENCIA | Excluido | Gris |

Los colores son sugerencias, no permisos de corte. Las líneas discontinuas se clasifican como doblez. El plotter recibe su trayectoria continua, no una sucesión de cortes discontinuos.

## 3. Clasifique las trayectorias
1. Pulse Abrir CDR / SVG.
2. Abra la pestaña Capas.
3. Seleccione cada grupo / color.
4. Revise su operación. Si aparece SinClasificar, elija la operación correcta.
5. Seleccione Referencia para las trayectorias que no deben enviarse. Los grupos identificados como referencia en el archivo están protegidos.
6. Seleccione la operación en Enviar solo.
7. Compruebe la cantidad de contornos activos. Las trayectorias verdes corresponden al trabajo; las punteadas no se incluyen. La superposición naranja de Geometría, si está activa, muestra el original de la operación.

## 4. Pruebe una operación
1. Seleccione Doblez o Marcado antes del corte exterior, cuando el proceso lo requiera.
2. Instale la herramienta adecuada con la máquina detenida. Configure velocidad y fuerza en el panel del plotter según el material y las instrucciones del fabricante.
3. Confirme la herramienta de esta operación.
4. Confirme origen, escala y dispositivo.
5. Pulse Enviar al plotter. Lea el mensaje de confirmación. Confirme solo si la trayectoria es segura.
6. Observe la ejecución física. El progreso mide bytes aceptados por Windows, no el trabajo físico terminado.
7. Antes de otra operación, compruebe el origen y que el material no se haya desplazado. IN/SP1 puede reinicializar la máquina. La aplicación conserva las coordenadas del diseño, pero no verifica el origen físico.
8. Para ejecutar Corte, seleccione Corte. Revise los contornos interiores y exteriores. Repita la confirmación.

**ADVERTENCIA:** La aplicación no cambia la herramienta ni ajusta automáticamente la fuerza. No utilice una cuchilla para marcar o hendir salvo que el fabricante y el material permitan esa operación. No presupone que el plotter admita corte de cuero ni perforación física.

## 5. Diseños complejos
1. Abra Geometría. Empiece con tolerancia 0 y sin eliminar duplicados.
2. Compare la vista original y la optimizada antes de activar la simplificación o deduplicación.
3. Si el trabajo supera 2048 bytes, consulte el perfil USB y el manual 0.8. El máximo lógico de 500000 bytes no es la capacidad verificada del búfer.
4. Para ampliar el límite, utilice pruebas progresivas con portabolígrafo. No aumente el límite si se pierden comandos o movimientos.
5. Si falla, detenga la máquina mediante su control físico, compruebe el búfer y el origen. No reenvíe automáticamente.

## 6. Ejercicios
- Modelo11_Completo.svg: 17 contornos. Seleccione Doblez (14) o Corte (3); mantenga 364 × 460 mm.
- Cartera_Hombre_PruebaCompleja.svg: 486 contornos; 9 de corte y 477 de perforación de prueba; tamaño 460 × 268 mm. Pruebe por separado, con portabolígrafo. Las perforaciones son círculos de ensayo, no órdenes de punzonado.
- Para una pieza real, valide material, márgenes, medidas, fuerza y herramienta antes de fabricar.

## 7. Si el botón está desactivado
Lea el motivo junto al botón. Compruebe: conexión, operación con contornos, material, límite USB, herramienta y confirmación de origen. La selección de otra operación revoca las confirmaciones anteriores. Exportar PLT guarda solo la operación activa y no mueve el equipo.
