# Generar el molde de cartera en CorelDRAW 2020 (v22)

## Requisitos
- CorelDRAW 2020 para Windows con Visual Basic for Applications (VBA).
- Descargar [Cartera_CorelDRAW_2020.bas](Cartera_CorelDRAW_2020.bas). Es un módulo de texto VBA autónomo, no un CDR ni un archivo GMS. No requiere descargar los SVG por separado.
- Una carpeta local en la que tenga permiso de escritura.

## Procedimiento
1. Abra CorelDRAW 2020.
2. Presione Alt+F11 para abrir el editor VBA. Si no aparece, compruebe que VBA está instalado y consulte la ventana acoplable Scripts/Macros.
3. Seleccione un proyecto GMS editable propio. Si es necesario, cree un proyecto de macros desde la ventana acoplable Scripts.
4. En el editor, seleccione File > Import File (Archivo > Importar archivo).
5. Seleccione Cartera_CorelDRAW_2020.bas.
6. Abra el módulo CarteraCorel2020. Sitúe el cursor dentro de Public Sub GenerarCartera2020() y pulse F5.
7. Indique una carpeta existente (por defecto, Documentos).
8. Espere a que aparezca la confirmación. Abra la subcarpeta Cartera_2020_AAAAMMDD_HHMMSS.
9. Verifique la escala de cada documento y la distribución dentro de la página de 480 × 288 mm. El conjunto de corte mide 460 × 268 mm.

No se sobrescriben archivos previos. La macro genera los SVG originales a partir de datos incorporados y usa Layer.Import y Document.SaveAs de CorelDRAW 2020. No transmite al plotter. No modifica documentos abiertos anteriormente.

## Archivos de salida
| Archivo | Uso |
|---|---|
| Cartera_Hombre_Corte.cdr | 9 contornos: 8 piezas y ventana de identificación. |
| Cartera_Hombre_PruebaCompleja.cdr | 486 contornos: incluye 477 círculos; solo prueba en papel con portabolígrafo. |
| Cartera_Hombre_Guia.cdr | Rótulos, doblez y costura para consulta. No enviar al plotter. |
| Tres SVG con los mismos nombres | Originales vectoriales y alternativa de importación. |

Si la macro encuentra dimensiones de corte fuera de una tolerancia de 0,5 mm, detiene la generación sin guardar ese CDR. Revise la escala manualmente. Si ocurre un error, anote el número, descripción y etapa. Si VBA no está disponible, abra los SVG del release v0.8 en CorelDRAW y use Archivo > Guardar como > CDR.

No reduzca la seguridad global de macros. Revise el código antes de ejecutar.

## Verificación y limitaciones
Los tres SVG emitidos por el código fueron comparados con los SVG originales de la cartera y coinciden estructuralmente. La macro emplea métodos de la API 2020, pero no fue ejecutada en una instalación de CorelDRAW; su compatibilidad práctica y el CDR importado en CutStudio siguen pendientes de validación. El molde es un prototipo de confección y requiere validar el armado.

Referencias:
- [CorelDRAW 2020: Layer.Import](https://community.coreldraw.com/sdk/api/draw/22/m/layer.import?lang=vba)
- [CorelDRAW 2020: Document.SaveAs](https://community.coreldraw.com/sdk/api/draw/22/m/document.saveas?lang=vba)
- [CorelDRAW 2020: Page.SetSize](https://community.coreldraw.com/sdk/api/draw/22/m/page.setsize?lang=vba)
