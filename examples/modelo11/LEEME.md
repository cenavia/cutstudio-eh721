# Molde para caja — Modelo 11
Reconstrucción vectorial de la referencia enviada. Medidas estimadas por proporción, NO levantadas de una pieza física. Escala inicial: panel central de 100 × 100 mm. El contorno mide 364 × 460 mm; la página mide 384 × 480 mm (10 mm de margen alrededor). El diseño usa cuatro solapas diagonales de 18 mm, dos pestañas laterales de 36 y 28 mm, dos extensiones de cierre de 50 mm, dos lengüetas redondeadas de 27 × 30 mm y perforaciones Ø 6,5 mm. Todo se escala proporcionalmente cuando se cambia el lado en la macro. No se ha calculado compensación de espesor de cartón o tolerancia de ensamble.

## Generar los archivos nativos de CorelDRAW en Windows
1. Descargue y descomprima el paquete. Abra CorelDRAW para Windows con VBA instalado.
2. Abra el editor de scripts/macros (Alt+F11, o Herramientas > Scripts/Macros > Editor; el nombre depende de la versión).
3. En el Explorador de proyectos seleccione un proyecto VBA editable, preferiblemente cree un proyecto GMS nuevo desde la ventana acoplable Scripts/Macros. Si no aparece el explorador, Ctrl+R.
4. En el editor seleccione File > Import File (Archivo > Importar archivo), seleccione Modelo11.bas. La macro importa un módulo de texto; no es un archivo .GMS ni un ejecutable.
5. Abra el módulo Modelo11 y sitúe el cursor dentro de Public Sub GenerarModelo11(). Pulse F5. Alternativamente use el diálogo Ejecutar macro de CorelDRAW y seleccione GenerarModelo11.
6. Indique el lado del panel central (100 mm por defecto; 20–200 mm admitidos por la macro, no necesariamente por el plotter), y una carpeta existente. Por defecto se usa Documentos.
7. CorelDRAW crea dos documentos desde cero mediante su API de curvas, círculos y capas. Guarda los CDR con su versión instalada y sufijo de fecha/hora. No modifica documentos que estaban abiertos ni sobrescribe archivos de salida.
8. Guarde el proyecto GMS si desea volver a ejecutar la macro. No reduzca globalmente la seguridad de macros. Si faltan las herramientas VBA, revise la instalación de CorelDRAW y si su edición incluye VBA. Como alternativa, abra el SVG y use Archivo > Guardar como > CDR.

## Archivos generados
- Modelo11_[fecha_hora]_Completo.cdr: capa CORTE (contorno exterior y dos orificios) y capa DOBLEZ - NO CORTAR (14 segmentos guía).
- Modelo11_[fecha_hora]_Corte.cdr: únicamente 3 contornos cerrados. No contiene líneas guía ni texto.
- Los SVG adjuntos reproducen las mismas geometrías en la escala inicial, sin depender de CorelDRAW.

## Prueba en CutStudio EH721
Abra SOLO el archivo Corte.cdr o Modelo11_Corte.svg. No envíe el archivo Completo: CutStudio puede interpretar las líneas azules de doblez como trayectorias de cuchilla, aun si están punteadas, ocultas o en otra capa. Verifique en la previsualización que hay 3 contornos cerrados, ancho 364 mm y alto 460 mm (si eligió lado de 100 mm). Use el ancho útil real del material y configure el origen y márgenes; con 10 mm por lado requiere al menos 384 × 480 mm. La opción de ancho del diseño corresponde al contorno total, NO al panel central. Mantenga HP-GL inicializado si es el protocolo que ya funcionó. Si el trabajo excede el límite USB de 2048 bytes de la versión piloto, la aplicación puede bloquearlo; no quite la protección. Comience con papel de descarte y portabolígrafo; marque los dobleces por separado sin cuchilla. Valide el armado y la medida del cartón antes de producir varias unidades.

## Verificación
SVG: geometría revisada visualmente; 3 trayectorias cerradas para corte y 14 segmentos de doblez en el completo. Macro: escrita con API VBA documentada por Corel; no ejecutada aquí porque no hay CorelDRAW instalado. Verifique en su versión; si ocurre un error, envíe el número, descripción y línea.

Referencias oficiales:
- https://community.coreldraw.com/sdk/api/draw/26/m/application.createcurve?lang=vba
- https://community.coreldraw.com/sdk/api/draw/27/m/document.saveas?lang=vba
- https://product.corel.com/help/CorelDRAW/540111137/Main/EN/Documentation/CorelDRAW-Macros.html
