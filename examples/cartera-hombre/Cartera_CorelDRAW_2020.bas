Attribute VB_Name = "CarteraCorel2020"
Option Explicit

' CorelDRAW 2020 (v22) VBA - original CutStudio wallet geometry.
' No external program, network access, or plotter commands.
Public Sub GenerarCartera2020()
    On Error GoTo Fallo
    Dim carpeta As String, destino As String, etapa As String
    Dim fso As Object, i As Long, doc As Document
    Dim nombres As Variant, archivo As String, opciones As New StructSaveAsOptions
    Set fso = CreateObject("Scripting.FileSystemObject")
    carpeta = InputBox("Carpeta de salida existente:", "Cartera CorelDRAW 2020", CreateObject("WScript.Shell").SpecialFolders("MyDocuments"))
    If Len(carpeta) = 0 Then Exit Sub
    If Not fso.FolderExists(carpeta) Then
        MsgBox "La carpeta no existe.", vbExclamation
        Exit Sub
    End If
    destino = fso.BuildPath(carpeta, "Cartera_2020_" & Format$(Now, "yyyymmdd_hhnnss"))
    If fso.FolderExists(destino) Then
        MsgBox "La carpeta de salida ya existe. Intente de nuevo.", vbExclamation
        Exit Sub
    End If
    fso.CreateFolder destino
    nombres = Array("Cartera_Hombre_Corte", "Cartera_Hombre_PruebaCompleja", "Cartera_Hombre_Guia")
    opciones.Filter = cdrCDR
    opciones.Version = cdrCurrentVersion
    opciones.Overwrite = False
    opciones.EmbedVBAProject = False
    For i = 0 To 2
        etapa = CStr(nombres(i))
        archivo = fso.BuildPath(destino, etapa & ".svg")
        EscribirSVG archivo, i
        Set doc = Application.CreateDocument
        doc.Unit = cdrMillimeter
        doc.ActivePage.SetSize 480, 288
        doc.ActiveLayer.Import archivo, cdrAutoSense
        If ActiveSelectionRange.Count = 0 Then Err.Raise vbObjectError + 201, , "No se importaron objetos."
        ' Do not silently resize an incorrectly imported design.
        If i < 2 Then
            If Abs(ActiveSelectionRange.SizeWidth - 460) > 0.5 Or Abs(ActiveSelectionRange.SizeHeight - 268) > 0.5 Then
                Err.Raise vbObjectError + 202, , "Escala incorrecta. Debe medir 460 x 268 mm. Revise el SVG importado."
            End If
        End If
        doc.SaveAs fso.BuildPath(destino, etapa & ".cdr"), opciones
    Next i
    MsgBox "Tres CDR y tres SVG generados en:" & vbCrLf & destino & vbCrLf & "Use solo Corte para produccion. PruebaCompleja solo con portaboligrafo.", vbInformation
    Exit Sub
Fallo:
    MsgBox "Etapa: " & etapa & vbCrLf & Err.Number & " - " & Err.Description & vbCrLf & "Revise la carpeta: " & destino, vbExclamation
End Sub


Private Sub EscribirSVG(ByVal archivo As String, ByVal variante As Long)
    Dim f As Integer, n As Long, mensaje As String
    On Error GoTo Fallo
    f = FreeFile
    Open archivo For Output Access Write As #f
    Print #f, "<svg xmlns=""http://www.w3.org/2000/svg"" width=""480mm"" height=""288mm"" viewBox=""0 0 480 288"">"
    If variante = 0 Then
        Print #f, "<g id=""CORTE"" fill=""none"" stroke=""#171717"" stroke-width=""0.2"">"
        Cortes f
        Print #f, "</g>"
    ElseIf variante = 1 Then
        Print #f, "<g id=""PERFORACION_PRUEBA"" fill=""none"" stroke=""#2563eb"" stroke-width=""0.2"">"
        Circulos f
        Print #f, "</g>"
        Print #f, "<g id=""CORTE"" fill=""none"" stroke=""#171717"" stroke-width=""0.2"">"
        Cortes f
        Print #f, "</g>"
    ElseIf variante = 2 Then
        Print #f, "<g id=""CORTE"" fill=""none"" stroke=""#111827"" stroke-width=""0.6"">"
        Cortes f
        Print #f, "</g>"
        Print #f, "<g id=""COSTURA"" fill=""none"" stroke=""#2563eb"" stroke-width=""0.45"">"
        Circulos f
        Print #f, "</g>"
        Print #f, "<g id=""DOBLEZ"" fill=""none"" stroke=""#dc2626"" stroke-width=""0.45"">"
        Print #f, "<path d=""M 125.0 14 V 101""/>"
        Print #f, "<path d=""M 360.0 14 V 96""/>"
        Print #f, "</g>"
        Print #f, "<text x=""125.0"" y=""57.5"" font-family=""Arial"" font-size=""4"" text-anchor=""middle"" fill=""#1e293b"">P1 Exterior<tspan x=""125.0"" dy=""5"">230 &#215; 95 mm</tspan></text>"
        Print #f, "<text x=""360.0"" y=""55.0"" font-family=""Arial"" font-size=""4"" text-anchor=""middle"" fill=""#1e293b"">P2 Forro<tspan x=""360.0"" dy=""5"">220 &#215; 90 mm</tspan></text>"
        Print #f, "<text x=""61.0"" y=""153.0"" font-family=""Arial"" font-size=""4"" text-anchor=""middle"" fill=""#1e293b"">P3 Tarjeta izquierda 1<tspan x=""61.0"" dy=""5"">102 &#215; 66 mm</tspan></text>"
        Print #f, "<text x=""173.0"" y=""146.5"" font-family=""Arial"" font-size=""4"" text-anchor=""middle"" fill=""#1e293b"">P4 Tarjeta izquierda 2<tspan x=""173.0"" dy=""5"">102 &#215; 53 mm</tspan></text>"
        Print #f, "<text x=""285.0"" y=""140.0"" font-family=""Arial"" font-size=""4"" text-anchor=""middle"" fill=""#1e293b"">P5 Tarjeta izquierda 3<tspan x=""285.0"" dy=""5"">102 &#215; 40 mm</tspan></text>"
        Print #f, "<text x=""397.0"" y=""153.0"" font-family=""Arial"" font-size=""4"" text-anchor=""middle"" fill=""#1e293b"">P6 Tarjeta derecha 1<tspan x=""397.0"" dy=""5"">102 &#215; 66 mm</tspan></text>"
        Print #f, "<text x=""61.0"" y=""228.5"" font-family=""Arial"" font-size=""4"" text-anchor=""middle"" fill=""#1e293b"">P7 Tarjeta derecha 2<tspan x=""61.0"" dy=""5"">102 &#215; 53 mm</tspan></text>"
        Print #f, "<text x=""173.0"" y=""240.0"" font-family=""Arial"" font-size=""4"" text-anchor=""middle"" fill=""#1e293b"">P8 Marco identificaci&#243;n<tspan x=""173.0"" dy=""5"">102 &#215; 76 mm</tspan></text>"
    End If
    Print #f, "</svg>"
    Close #f
    Exit Sub
Fallo:
    n = Err.Number
    mensaje = Err.Description
    On Error Resume Next
    Close #f
    On Error GoTo 0
    Err.Raise n, , mensaje
End Sub

Private Sub Cortes(ByVal f As Integer)
    Print #f, "<rect x=""10"" y=""10"" width=""230"" height=""95"" rx=""4""/>"
    Print #f, "<rect x=""250"" y=""10"" width=""220"" height=""90"" rx=""4""/>"
    Print #f, "<path d=""M 13 120 H 47.0 C 51.0 120 51.0 125 61.0 125 C 71.0 125 71.0 120 75.0 120 H 109 Q 112 120 112 123 V 183 Q 112 186 109 186 H 13 Q 10 186 10 183 V 123 Q 10 120 13 120 Z""/>"
    Print #f, "<path d=""M 125 120 H 159.0 C 163.0 120 163.0 125 173.0 125 C 183.0 125 183.0 120 187.0 120 H 221 Q 224 120 224 123 V 170 Q 224 173 221 173 H 125 Q 122 173 122 170 V 123 Q 122 120 125 120 Z""/>"
    Print #f, "<path d=""M 237 120 H 271.0 C 275.0 120 275.0 125 285.0 125 C 295.0 125 295.0 120 299.0 120 H 333 Q 336 120 336 123 V 157 Q 336 160 333 160 H 237 Q 234 160 234 157 V 123 Q 234 120 237 120 Z""/>"
    Print #f, "<path d=""M 349 120 H 383.0 C 387.0 120 387.0 125 397.0 125 C 407.0 125 407.0 120 411.0 120 H 445 Q 448 120 448 123 V 183 Q 448 186 445 186 H 349 Q 346 186 346 183 V 123 Q 346 120 349 120 Z""/>"
    Print #f, "<path d=""M 13 202 H 47.0 C 51.0 202 51.0 207 61.0 207 C 71.0 207 71.0 202 75.0 202 H 109 Q 112 202 112 205 V 252 Q 112 255 109 255 H 13 Q 10 255 10 252 V 205 Q 10 202 13 202 Z""/>"
    Print #f, "<rect x=""122"" y=""202"" width=""102"" height=""76"" rx=""4""/>"
    Print #f, "<rect x=""131"" y=""212"" width=""84"" height=""53"" rx=""4""/>"
End Sub

Private Sub Circulos(ByVal f As Integer)
    Lote f, "14,19.0;14,23.1;14,27.2;14,31.3;14,35.4;14,39.5;14,43.6;14,47.7;14,51.8;14,55.9;14,60.0;14,64.1;14,68.2;14,72.3;14,76.4"
    Lote f, "14,80.5;14,84.6;14,88.7;14,92.8;14,96.9;14,101.0;17.9643,101;21.9286,101;25.8929,101;29.8571,101;33.8214,101;37.7857,101;41.75,101;45.7143,101;49.6786,101"
    Lote f, "53.6429,101;57.6071,101;61.5714,101;65.5357,101;69.5,101;73.4643,101;77.4286,101;81.3929,101;85.3571,101;89.3214,101;93.2857,101;97.25,101;101.2143,101;105.1786,101;109.1429,101"
    Lote f, "113.1071,101;117.0714,101;121.0357,101;125.0,101;128.9643,101;132.9286,101;136.8929,101;140.8571,101;144.8214,101;148.7857,101;152.75,101;156.7143,101;160.6786,101;164.6429,101;168.6071,101"
    Lote f, "172.5714,101;176.5357,101;180.5,101;184.4643,101;188.4286,101;192.3929,101;196.3571,101;200.3214,101;204.2857,101;208.25,101;212.2143,101;216.1786,101;220.1429,101;224.1071,101;228.0714,101"
    Lote f, "232.0357,101;236,19.0;236,23.1;236,27.2;236,31.3;236,35.4;236,39.5;236,43.6;236,47.7;236,51.8;236,55.9;236,60.0;236,64.1;236,68.2;236,72.3"
    Lote f, "236,76.4;236,80.5;236,84.6;236,88.7;236,92.8;236,96.9;236,101.0;254,19.0;254,23.0526;254,27.1053;254,31.1579;254,35.2105;254,39.2632;254,43.3158;254,47.3684"
    Lote f, "254,51.4211;254,55.4737;254,59.5263;254,63.5789;254,67.6316;254,71.6842;254,75.7368;254,79.7895;254,83.8421;254,87.8947;254,91.9474;254,96.0;258.0,96;262.0,96;266.0,96"
    Lote f, "270.0,96;274.0,96;278.0,96;282.0,96;286.0,96;290.0,96;294.0,96;298.0,96;302.0,96;306.0,96;310.0,96;314.0,96;318.0,96;322.0,96;326.0,96"
    Lote f, "330.0,96;334.0,96;338.0,96;342.0,96;346.0,96;350.0,96;354.0,96;358.0,96;362.0,96;366.0,96;370.0,96;374.0,96;378.0,96;382.0,96;386.0,96"
    Lote f, "390.0,96;394.0,96;398.0,96;402.0,96;406.0,96;410.0,96;414.0,96;418.0,96;422.0,96;426.0,96;430.0,96;434.0,96;438.0,96;442.0,96;446.0,96"
    Lote f, "450.0,96;454.0,96;458.0,96;462.0,96;466,19.0;466,23.0526;466,27.1053;466,31.1579;466,35.2105;466,39.2632;466,43.3158;466,47.3684;466,51.4211;466,55.4737;466,59.5263"
    Lote f, "466,63.5789;466,67.6316;466,71.6842;466,75.7368;466,79.7895;466,83.8421;466,87.8947;466,91.9474;466,96.0;14,129.0;14,133.0769;14,137.1538;14,141.2308;14,145.3077;14,149.3846"
    Lote f, "14,153.4615;14,157.5385;14,161.6154;14,165.6923;14,169.7692;14,173.8462;14,177.9231;14,182.0;17.9167,182;21.8333,182;25.75,182;29.6667,182;33.5833,182;37.5,182;41.4167,182"
    Lote f, "45.3333,182;49.25,182;53.1667,182;57.0833,182;61.0,182;64.9167,182;68.8333,182;72.75,182;76.6667,182;80.5833,182;84.5,182;88.4167,182;92.3333,182;96.25,182;100.1667,182"
    Lote f, "104.0833,182;108,129.0;108,133.0769;108,137.1538;108,141.2308;108,145.3077;108,149.3846;108,153.4615;108,157.5385;108,161.6154;108,165.6923;108,169.7692;108,173.8462;108,177.9231;108,182.0"
    Lote f, "126,129.0;126,133.0;126,137.0;126,141.0;126,145.0;126,149.0;126,153.0;126,157.0;126,161.0;126,165.0;126,169.0;129.9167,169;133.8333,169;137.75,169;141.6667,169"
    Lote f, "145.5833,169;149.5,169;153.4167,169;157.3333,169;161.25,169;165.1667,169;169.0833,169;173.0,169;176.9167,169;180.8333,169;184.75,169;188.6667,169;192.5833,169;196.5,169;200.4167,169"
    Lote f, "204.3333,169;208.25,169;212.1667,169;216.0833,169;220,129.0;220,133.0;220,137.0;220,141.0;220,145.0;220,149.0;220,153.0;220,157.0;220,161.0;220,165.0;220,169.0"
    Lote f, "238,129.0;238,132.8571;238,136.7143;238,140.5714;238,144.4286;238,148.2857;238,152.1429;238,156.0;241.9167,156;245.8333,156;249.75,156;253.6667,156;257.5833,156;261.5,156;265.4167,156"
    Lote f, "269.3333,156;273.25,156;277.1667,156;281.0833,156;285.0,156;288.9167,156;292.8333,156;296.75,156;300.6667,156;304.5833,156;308.5,156;312.4167,156;316.3333,156;320.25,156;324.1667,156"
    Lote f, "328.0833,156;332,129.0;332,132.8571;332,136.7143;332,140.5714;332,144.4286;332,148.2857;332,152.1429;332,156.0;350,129.0;350,133.0769;350,137.1538;350,141.2308;350,145.3077;350,149.3846"
    Lote f, "350,153.4615;350,157.5385;350,161.6154;350,165.6923;350,169.7692;350,173.8462;350,177.9231;350,182.0;353.9167,182;357.8333,182;361.75,182;365.6667,182;369.5833,182;373.5,182;377.4167,182"
    Lote f, "381.3333,182;385.25,182;389.1667,182;393.0833,182;397.0,182;400.9167,182;404.8333,182;408.75,182;412.6667,182;416.5833,182;420.5,182;424.4167,182;428.3333,182;432.25,182;436.1667,182"
    Lote f, "440.0833,182;444,129.0;444,133.0769;444,137.1538;444,141.2308;444,145.3077;444,149.3846;444,153.4615;444,157.5385;444,161.6154;444,165.6923;444,169.7692;444,173.8462;444,177.9231;444,182.0"
    Lote f, "14,211.0;14,215.0;14,219.0;14,223.0;14,227.0;14,231.0;14,235.0;14,239.0;14,243.0;14,247.0;14,251.0;17.9167,251;21.8333,251;25.75,251;29.6667,251"
    Lote f, "33.5833,251;37.5,251;41.4167,251;45.3333,251;49.25,251;53.1667,251;57.0833,251;61.0,251;64.9167,251;68.8333,251;72.75,251;76.6667,251;80.5833,251;84.5,251;88.4167,251"
    Lote f, "92.3333,251;96.25,251;100.1667,251;104.0833,251;108,211.0;108,215.0;108,219.0;108,223.0;108,227.0;108,231.0;108,235.0;108,239.0;108,243.0;108,247.0;108,251.0"
    Lote f, "126,211.0;126,214.9375;126,218.875;126,222.8125;126,226.75;126,230.6875;126,234.625;126,238.5625;126,242.5;126,246.4375;126,250.375;126,254.3125;126,258.25;126,262.1875;126,266.125"
    Lote f, "126,270.0625;126,274.0;129.9167,274;133.8333,274;137.75,274;141.6667,274;145.5833,274;149.5,274;153.4167,274;157.3333,274;161.25,274;165.1667,274;169.0833,274;173.0,274;176.9167,274"
    Lote f, "180.8333,274;184.75,274;188.6667,274;192.5833,274;196.5,274;200.4167,274;204.3333,274;208.25,274;212.1667,274;216.0833,274;220,211.0;220,214.9375;220,218.875;220,222.8125;220,226.75"
    Lote f, "220,230.6875;220,234.625;220,238.5625;220,242.5;220,246.4375;220,250.375;220,254.3125;220,258.25;220,262.1875;220,266.125;220,270.0625;220,274.0"
End Sub

Private Sub Lote(ByVal f As Integer, ByVal datos As String)
    Dim par As Variant, xy As Variant
    For Each par In Split(datos, ";")
        xy = Split(CStr(par), ",")
        Print #f, "<circle cx=""" & xy(0) & """ cy=""" & xy(1) & """ r=""0.55""/>"
    Next par
End Sub
