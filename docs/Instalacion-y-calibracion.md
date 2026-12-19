# CutStudio EH721 v0.2.0 · Windows x64 autónomo

## Instalación
1. Extrae **todo** el ZIP en un directorio normal de Windows.
2. Ejecuta CutStudio_Setup.exe. Es un EXE x64 autónomo que incluye .NET 10 y
   el conversor nativo CDR libcdr 0.1.11 + librevenge con sus DLL.
3. Confirma la instalación. Se copia al perfil local del usuario y crea accesos
   directos del escritorio/Inicio; no requiere Visual Studio, Inkscape, CorelDRAW,
   acceso a Internet ni administrador. No instala drivers automáticamente.
4. Ejecuta Autoprueba CutStudio desde el menú Inicio. Verifica extracción de
   recursos y la geometría de 50 mm, sin transmitir comandos.
5. Abre un CDR real o SVG y compara todos los contornos con el original.
6. Si Windows advierte por falta de firma Authenticode, ten presente que este
   prototipo no está firmado. No desactives SmartScreen ni las políticas de seguridad
   de tu computador. Solicita revisión al administrador si se bloquea.
7. Desinstalar mediante Inicio > CutStudio EH721 > Desinstalar CutStudio.

## Controladores
- Ejecuta Controladores/Diagnostico_USB.cmd con el plotter desconectado inicialmente;
  sigue los pasos. Genera EH721_Diagnostico_USB.txt en el escritorio.
- Controladores/Controladores_oficiales.html abre la selección de enlaces OFICIALES
  según VID/PID. No se identifica el chip en la etiqueta EH721 y no se han
  redistribuido instaladores de drivers sin confirmación del dispositivo.
- Si Windows ya muestra un COM sano no instales un controlador adicional.
- Los drivers se descargan del fabricante; el programa funciona offline una vez
  que el driver correcto está instalado. El botón Controladores y diagnóstico abre
  esta misma carpeta desde CutStudio. El diagnóstico no cambia configuración.

## Importación autónoma y límites
CDR se convierte localmente a XHTML/SVG mediante cdr2xhtml.exe (libcdr), luego se
extrae una única página SVG y se interpretan contornos; no se ejecuta Inkscape.
SVG se interpreta directamente. Sólo trayectorias vectoriales, no impresión a
color sobre vinilo; Imprimir prueba envía una prueba visual ajustada a una
impresora Windows. HP-GL por COM ejecuta corte.
Se rechazan diseños multipágina, texto no convertido, imágenes, clones, CSS
complejo y efectos de recorte/máscara/filtro no admitidos. Convertir texto a curvas
desde el programa de origen y retirar bitmaps/efectos antes de importar. No se
garantiza compatibilidad con todas las generaciones CDR. Comprueba dimensiones
y todos los contornos. No soporta DMPL ni registro óptico ni compensación de
cuchilla; conserva editor de preparación WinForms original y geometría WPF.
No se ha migrado la interfaz completa a WPF.

## Primera prueba física
- Conecta USB/RS232, selecciona COM identificado; verifica manual/controlador
  para conocer baudios, 8N1, flujo y unidades/mm (9600, sin handshake y 40
  unidades/mm son hipótesis, no parámetros confirmados).
- Configura origen físico, material sujeto, velocidad baja y presión segura
  desde el panel. Usa un portabolígrafo compatible o retira cuchilla.
- Pulsa Diseño de prueba (cuadrado 50 mm) y revisa dimensiones. Confirma puerto,
  escala y origen. El envío pide confirmación adicional.
- Mide el cuadrado y calibra: nueva escala X = escala X actual × 50/ancho medido;
  idem Y. Repite antes de instalar cuchilla.
- La aplicación detiene nuevos envíos al cancelar, NO vacía el buffer ni garantiza
  que el plotter pare. Ten acceso al control físico según manual. El estado
  transmitido no confirma que haya terminado el corte. El límite piloto es 2 KB;
  aumenta sólo tras verificar control de flujo y capacidad del dispositivo.

## Verificación y código fuente
Se compiló .NET 10 SDK 10.0.405 en Linux para Windows x64, publicación self-contained
de archivo único. Compilación final correcta y PE32+ x64 comprobado. Los paquetes
nativos MSYS2 fueron verificados SHA-256 contra metadatos del repositorio; se
inspeccionó la clausura de dependencias DLL. Prueba .NET en Linux de extracción
de SVG desde XHTML prefijado (DTD ignorado), y rechazo de multipágina aprobada.
No se ha ejecutado el EXE en Windows, ni se ha conectado un EH721. Pendiente
validación del dispositivo y del CDR proporcionado por el usuario.
CodigoFuente incluye C#, csproj, recursos nativos, manifiestos y licencias.
Para compilar: dotnet publish CutStudio.csproj -c Release -r win-x64
Se requiere SDK .NET 10 sólo para compilar desde fuente. El EXE de instalación
ya generado no lo necesita. Consulte THIRD_PARTY.md antes de redistribuir.
