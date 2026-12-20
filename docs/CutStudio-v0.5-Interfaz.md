# CutStudio v0.5 — interfaz renovada

Actualización de presentación sobre v0.4, cuyo funcionamiento fue confirmado por el usuario. No se modifican Geometry.cs, Serial.cs, PlotterUsb.cs, ni el protocolo predeterminado HP-GL inicializado.

- Icono propio multirresolución en executable, ventana y accesos directos.
- Encabezado con identidad y estado de conexión separados, sin posiciones absolutas superpuestas.
- Barra de herramientas con tamaños y espaciado consistentes.
- Panel de material de dos columnas, pestañas compactas con scroll local.
- Barra inferior dividida en estado de transmisión y controles fijos; sigue siendo necesaria la confirmación física antes de enviar.
- Registros, conversión CDR/SVG y diagnóstico conservados.
- Interfaz maximizada inicialmente, con escala DPI.

## Instalar
Descarga el ZIP desde Releases, verifica SHA-256 y ejecuta CutStudio_Setup_v0.5.0.exe. Se instala aparte de v0.4. No contiene un nuevo controlador. No desactives medidas de seguridad si el EXE sin firma es bloqueado.

## Comprobación
Abre la aplicación, revisa las cuatro pestañas y usa el mismo perfil y valores de calibración que funcionaron anteriormente. Comprueba la escala y el origen antes de enviar; prueba primero sobre material de descarte. La automatización de Windows valida geometría vectorial, enumeración de dispositivos, accesibilidad de controles a 1024 × 640 y 1280 × 720; no hace corte ni verifica el comportamiento físico en tu unidad. La previsualización es una captura renderizada del programa en Windows.
