# CutStudio EH721 — Manual de uso y pruebas
**Versión 0.8.0 · Windows 10/11 x64 · Piloto**

## 1. Alcance y convenciones
Este manual adapta a español las reglas de escritura procedural de ASD-STE100, edición 9 (2025). No constituye una certificación STE. Utiliza imperativos, acciones individuales, términos constantes y pasos numerados. El producto prepara diseños vectoriales y transmite HP-GL al EH721. El funcionamiento físico de los bloques ampliados no está validado.

| Término | Significado |
|---|---|
| Trabajo | Conjunto de comandos del diseño |
| Bloque | Grupo de comandos completos |
| Acceso comprobado | Windows permite abrir el dispositivo |
| Transmisión completa | Windows aceptó todos los bytes |
| Corte completo | El operador verificó el movimiento y la pieza |
| Tolerancia | Desviación máxima permitida en la simplificación de la polilínea original, en mm |

**ADVERTENCIA:** El botón Cancelar envío no detiene necesariamente el movimiento físico. Mantenga disponible el control de parada o apagado de la máquina. No toque el material mientras se mueve.

**PRECAUCIÓN:** No presuponga que el EH721 corta cuero o cartón de cualquier espesor. Valide el material, la fuerza, la cuchilla y la capacidad de su unidad. Use un portabolígrafo o retire la cuchilla durante las pruebas.

## 2. INST-01 — Instalar CutStudio
**Requisitos:** Windows x64, controlador previamente operativo, USB 0483:5750.
1. Cierre todas las versiones de CutStudio.
2. Descargue el ZIP de la versión 0.8.
3. Extraiga el ZIP en una carpeta.
4. Compruebe el SHA-256 contra el archivo SHA256.txt.
5. Ejecute CutStudio_Setup_v0.8.0.exe.
6. Confirme la instalación.
7. Abra CutStudio desde el acceso directo v0.8.

**Resultado:** CutStudio abre la interfaz principal. La versión anterior permanece instalada.
**Nota:** El instalador no tiene firma digital. No desactive SmartScreen ni el antivirus. Verifique el origen del paquete.

## 3. CON-01 — Conectar el plotter
1. Cargue papel de descarte en el plotter.
2. Ajuste los rodillos según el material.
3. Instale un portabolígrafo o retire la cuchilla.
4. Conecte el cable USB.
5. Encienda el plotter.
6. Abra CutStudio.
7. Espere el indicador verde «Conectado · acceso comprobado».
8. Seleccione HP-GL inicializado (IN/SP1).

**Resultado:** Windows permite el acceso USB. Esto no demuestra que el plotter haya ejecutado un comando.

## 4. CAL-01 — Calibrar
1. Pulse Diseño de prueba.
2. Abra la pestaña Material.
3. Introduzca el ancho útil real del material.
4. Introduzca la longitud útil real del material.
5. Introduzca el margen.
6. Configure el origen desde el panel físico.
7. Marque «Confirmé origen, escala y dispositivo».
8. Pulse Enviar al plotter.
9. Lea la advertencia.
10. Confirme el movimiento.
11. Espere la parada física del cabezal.
12. Mida el cuadrado de 50 mm.
13. Verifique el resultado contra la medida del diseño.

**Resultado:** El cuadrado mide 50 mm en cada eje dentro de la tolerancia requerida. Si no coincide, ajuste la calibración X/Y antes de cortar.

## 5. DIS-01 — Importar un diseño
1. En CorelDRAW, convierta los textos a curvas.
2. Separe las referencias y las líneas de doblez del corte.
3. Guarde el diseño de corte como CDR o SVG.
4. Abra CutStudio.
5. Pulse Abrir CDR / SVG.
6. Seleccione el archivo.
7. Revise los contornos en la vista previa.
8. Compruebe el ancho del diseño.
9. Compruebe la longitud del diseño.
10. Compruebe el número de contornos.

**PRECAUCIÓN:** CutStudio aún no selecciona operaciones por capas. Utilice archivos separados para corte, guías y prueba de perforación.

## 6. USB-01 — Configurar el perfil
Abra la pestaña USB.

| Campo | Valor inicial | Función |
|---|---:|---|
| Habilitar USB extendido (piloto) | Desactivado | Autoriza la prueba por bloques en la sesión |
| Máximo trabajo (bytes) | 16384 | Límite ampliado del trabajo |
| Bloque (bytes) | 512 | Tamaño máximo de cada bloque HP-GL |
| Pausa USB (ms) | 1000 | Tiempo mínimo entre bloques |
| Tolerancia (mm) | 0 | Simplificación de geometría |
| Eliminar contornos idénticos | Desactivado | Elimina duplicados exactos en igual orden o inverso |

Los límites seleccionables son 2048, 16384, 65536, 262144 y 500000 bytes. Los bloques seleccionables son 128, 256, 512, 1024 y 2048 bytes. La pausa admite 250 a 5000 ms. Estos valores son parámetros de prueba, no capacidades confirmadas del fabricante.

1. Seleccione el límite de trabajo.
2. Seleccione el tamaño de bloque.
3. Introduzca la pausa USB.
4. Pulse Guardar perfil.

**Resultado:** CutStudio conserva los parámetros. La autorización del modo extendido no se conserva al reiniciar.

## 7. USB-02 — Validar trabajos grandes
**ADVERTENCIA:** El modo extendido no recibe confirmación del búfer del EH721. Una pausa no garantiza que haya espacio en el búfer. No utilice material de producción antes de validar el perfil.
1. Complete CAL-01.
2. Abra un diseño de prueba que supere 2048 bytes.
3. Abra la pestaña USB.
4. Seleccione 16384 bytes como límite.
5. Seleccione 512 bytes como bloque.
6. Introduzca 1000 ms como pausa.
7. Marque «Habilitar USB extendido (piloto)».
8. Marque la confirmación de origen, escala y dispositivo.
9. Pulse Enviar al plotter.
10. Lea la advertencia específica del modo extendido.
11. Confirme la prueba.
12. Observe el movimiento durante toda la prueba.
13. Espere la parada física del cabezal.
14. Compare los contornos con la vista previa.
15. Registre el número de bytes y el resultado.

Si una prueba es correcta, repita el procedimiento con un trabajo mayor. Aumente el límite de forma gradual. No aumente el límite y reduzca la pausa simultáneamente.

**Resultado:** El operador determina si el perfil es apto para esa clase de trabajo. La barra representa bytes enviados a Windows, no avance físico.

## 8. GEO-01 — Optimizar geometría
1. Importe un diseño.
2. Anote el número de nodos mostrado.
3. Abra la pestaña USB.
4. Introduzca una tolerancia de 0,05 mm.
5. Revise la vista previa.
6. Compare el número de nodos con el valor inicial.
7. Compruebe las dimensiones y los contornos.
8. Si hay cambios no aceptables, establezca la tolerancia en 0.
9. Active Eliminar contornos idénticos solo si no necesita repetir cortes.
10. Revise de nuevo la vista previa.
11. Confirme el origen, escala y dispositivo.

**Nota:** La simplificación conserva los extremos y limita la desviación respecto a la polilínea aplanada. No certifica la topología. Las trayectorias muy pequeñas o largas se conservan. La eliminación de duplicados exactos no elimina solapes parciales ni busca todas las rotaciones posibles de un contorno.

## 9. MOD-01 — Probar la cartera
El paquete Cartera_Hombre contiene ocho piezas, una ventana de identificación y 477 círculos de prueba. El contorno conjunto mide 460 × 268 mm. El tamaño de página es 480 × 288 mm.

1. Abra Cartera_Hombre_Corte.svg.
2. Compruebe los nueve contornos.
3. Compruebe el ancho de 460 mm.
4. Compruebe la longitud de 268 mm.
5. Ejecute CAL-01 si no ha calibrado el equipo.
6. Abra Cartera_Hombre_PruebaCompleja.svg para probar la transmisión ampliada.
7. Compruebe los 486 contornos.
8. Consulte el número de bytes indicado.
9. Seleccione el menor límite que admita el trabajo.
10. Ejecute USB-02 sobre papel después de validar trabajos intermedios.

**PRECAUCIÓN:** Los círculos representan referencias de costura. No use la cuchilla para crear esos orificios en cuero sin validar un proceso apropiado. No envíe Cartera_Hombre_Guia.svg: incluye rótulos y líneas de referencia.

## 10. CDR-01 — Guardar la cartera en CorelDRAW
1. Abra CorelDRAW.
2. Abra Cartera_Hombre_Corte.svg.
3. Compruebe la escala en milímetros.
4. Seleccione Archivo > Guardar como.
5. Seleccione el formato CDR.
6. Guarde Cartera_Hombre_Corte.cdr.
7. Repita el procedimiento con la guía si necesita editarla.

**Resultado:** CorelDRAW genera un archivo CDR nativo. CutStudio no crea archivos CDR.

## 11. DIA-01 — Resolver problemas
| Síntoma | Acción |
|---|---|
| USB desconectado | Compruebe el cable y los controladores existentes. |
| No aparece verde | Pulse Comprobar acceso. Consulte Registro. |
| Botón bloqueado: límite USB | Consulte los bytes. Compacte, divida o pruebe un perfil extendido. |
| Botón bloqueado: confirmar | Revise el origen. Marque la confirmación. |
| Diseño fuera del material | Compruebe las medidas físicas. Ajuste el material o divida el diseño. |
| Corte incompleto o movimiento incorrecto | Detenga físicamente la máquina. Inspeccione el búfer. No reenvíe automáticamente. |
| Error o desconexión durante el envío | Cancele el envío local. Inspeccione la máquina. Configure nuevamente el origen. |
| Texto no admitido | Convierta el texto a curvas en CorelDRAW. |
| SmartScreen | Verifique la procedencia. No desactive la protección. |

## 12. Restricciones de la versión
- USB extendido es experimental. No hay confirmación de capacidad del búfer ni flujo físico.
- Se conserva la ruta anterior para trabajos de hasta 2048 bytes.
- DMPL mantiene el límite de 2048 bytes; el perfil extendido solo aplica a HP-GL.
- El trabajo máximo de la aplicación es 500000 bytes.
- No hay reenvío automático, registro óptico, compensación de cuchilla, nesting ni selección de capas todavía.
- Las pruebas de Windows son simuladas; el plotter físico y el armado de la cartera requieren verificación.

## Referencia metodológica
ASD-STE100, Issue 9, Part 1, Section 5: Procedural writing. Adaptación al español, no certificada.
https://www.asd-ste100.org/assets/files/ASD-STE100_ISSUE9.pdf
