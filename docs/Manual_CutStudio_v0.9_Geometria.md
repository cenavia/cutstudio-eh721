# CutStudio v0.9 — Geometría
Complemento del manual v0.8, adaptación en español de ASD-STE100. No constituye una certificación.

## GEO-02 — Comparar el resultado
1. Abra un archivo de corte.
2. Abra la pestaña Geometría.
3. Introduzca una tolerancia de 0,025 mm.
4. Marque Superponer original (naranja).
5. Observe el contorno original y el resultado verde.
6. Lea los nodos, duplicados y desviación máxima.
7. Si la diferencia no es aceptable, establezca la tolerancia en 0.
8. Si necesita eliminar cortes idénticos, marque Eliminar contornos idénticos.
9. Compruebe las dimensiones y el número de contornos.
10. Confirme el origen y la escala.
11. Pruebe sobre papel con portabolígrafo.

La detección de duplicados exactos incluye contornos cerrados con otro nodo inicial y sentido inverso. No elimina solapes parciales. La protección conservadora conserva una trayectoria cuando su resultado tiene cruces propios o excede el tamaño de comprobación. La desviación se calcula respecto de la polilínea aplanada, no de la curva Bézier original. No garantiza la topología entre contornos distintos ni la precisión mecánica.

Los perfiles USB de v0.8 permanecen experimentales. La prueba física requiere comprobación. Use archivos separados para corte y referencias en v0.9.
