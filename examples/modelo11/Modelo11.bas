Attribute VB_Name = "Modelo11"
Option Explicit

' Modelo 11 - coordinates in mm, at a panel side of 100 mm.
' CorelDRAW VBA; no external libraries, network, or plotter commands.
Public Sub GenerarModelo11()
    On Error GoTo Fallo
    Dim entrada As String, lado As Double, f As Double
    Dim carpeta As String, prefijo As String
    Dim doc As Document, docCorte As Document
    Dim opciones As New StructSaveAsOptions
    entrada = InputBox("Lado del panel central (mm). Se escala todo el molde.", "Modelo 11", "100")
    If Len(entrada) = 0 Then Exit Sub
    If Not IsNumeric(entrada) Then
        MsgBox "Ingrese una medida numerica.", vbExclamation
        Exit Sub
    End If
    lado = CDbl(entrada)
    If lado < 20 Or lado > 200 Then
        MsgBox "Use un lado entre 20 y 200 mm. Revise el ancho y largo util del plotter.", vbExclamation
        Exit Sub
    End If
    f = lado / 100#
    carpeta = InputBox("Carpeta de salida existente:", "Guardar archivos CDR", CreateObject("WScript.Shell").SpecialFolders("MyDocuments"))
    If Len(carpeta) = 0 Then Exit Sub
    If Not CreateObject("Scripting.FileSystemObject").FolderExists(carpeta) Then
        MsgBox "La carpeta no existe.", vbExclamation
        Exit Sub
    End If
    If Right$(carpeta, 1) <> Chr$(92) Then carpeta = carpeta & Chr$(92)
    prefijo = carpeta & "Modelo11_" & Format$(Now, "yyyymmdd_hhnnss")
    If Len(Dir$(prefijo & "_Completo.cdr")) > 0 Or Len(Dir$(prefijo & "_Corte.cdr")) > 0 Then
        MsgBox "Ya existen archivos con ese nombre. Ejecute nuevamente.", vbExclamation
        Exit Sub
    End If
    Set doc = NuevoMolde(f, True)
    opciones.Filter = cdrCDR
    opciones.Version = cdrCurrentVersion
    opciones.Overwrite = False
    opciones.EmbedVBAProject = False
    doc.SaveAs prefijo & "_Completo.cdr", opciones
    Set docCorte = NuevoMolde(f, False)
    docCorte.SaveAs prefijo & "_Corte.cdr", opciones
    MsgBox "Archivos generados:" & vbCrLf & prefijo & "_Completo.cdr" & vbCrLf & prefijo & "_Corte.cdr", vbInformation
    Exit Sub
Fallo:
    MsgBox "No se completo la generacion: " & Err.Number & " - " & Err.Description & vbCrLf & "Revise si se guardo alguno de los documentos.", vbExclamation
End Sub

Private Function X(ByVal valor As Double, ByVal f As Double) As Double
    X = valor * f
End Function

Private Function Y(ByVal valor As Double, ByVal f As Double) As Double
    Y = (480# - valor) * f
End Function

Private Function NuevoMolde(ByVal f As Double, ByVal conDoblez As Boolean) As Document
    Dim doc As Document, lyr As Layer, crv As Curve, sp As SubPath, shp As Shape
    Set doc = Application.CreateDocument
    doc.Unit = cdrMillimeter
    doc.DrawingOriginX = 0
    doc.DrawingOriginY = 0
    doc.ActivePage.SetSize 384# * f, 480# * f
    Set lyr = doc.ActivePage.CreateLayer("CORTE")
    ' Holes first, exterior last.
    Set shp = lyr.CreateEllipse2(X(196, f), Y(23.5, f), 3.25 * f, 3.25 * f)
    shp.ConvertToCurves
    EstiloCorte shp
    Set shp = lyr.CreateEllipse2(X(196, f), Y(456.5, f), 3.25 * f, 3.25 * f)
    shp.ConvertToCurves
    EstiloCorte shp
    Set crv = Application.CreateCurve(doc)
    Set sp = crv.CreateSubPath(X(146, f), Y(40, f))
    sp.AppendLineSegment X(182.5, f), Y(40, f)
    sp.AppendLineSegment X(182.5, f), Y(23.5, f)
    sp.AppendCurveSegment2 X(196, f), Y(10, f), X(182.5, f), Y(16.04416, f), X(188.54416, f), Y(10, f)
    sp.AppendCurveSegment2 X(209.5, f), Y(23.5, f), X(203.45584, f), Y(10, f), X(209.5, f), Y(16.04416, f)
    sp.AppendLineSegment X(209.5, f), Y(40, f)
    sp.AppendLineSegment X(246, f), Y(40, f)
    sp.AppendLineSegment X(246, f), Y(190, f)
    sp.AppendLineSegment X(260, f), Y(172, f)
    sp.AppendLineSegment X(332, f), Y(172, f)
    sp.AppendLineSegment X(346, f), Y(190, f)
    sp.AppendLineSegment X(374, f), Y(190, f)
    sp.AppendLineSegment X(374, f), Y(290, f)
    sp.AppendLineSegment X(346, f), Y(290, f)
    sp.AppendLineSegment X(332, f), Y(308, f)
    sp.AppendLineSegment X(260, f), Y(308, f)
    sp.AppendLineSegment X(246, f), Y(290, f)
    sp.AppendLineSegment X(246, f), Y(440, f)
    sp.AppendLineSegment X(209.5, f), Y(440, f)
    sp.AppendLineSegment X(209.5, f), Y(456.5, f)
    sp.AppendCurveSegment2 X(196, f), Y(470, f), X(209.5, f), Y(463.95584, f), X(203.45584, f), Y(470, f)
    sp.AppendCurveSegment2 X(182.5, f), Y(456.5, f), X(188.54416, f), Y(470, f), X(182.5, f), Y(463.95584, f)
    sp.AppendLineSegment X(182.5, f), Y(440, f)
    sp.AppendLineSegment X(146, f), Y(440, f)
    sp.AppendLineSegment X(146, f), Y(290, f)
    sp.AppendLineSegment X(132, f), Y(308, f)
    sp.AppendLineSegment X(60, f), Y(308, f)
    sp.AppendLineSegment X(46, f), Y(290, f)
    sp.AppendLineSegment X(10, f), Y(290, f)
    sp.AppendLineSegment X(10, f), Y(190, f)
    sp.AppendLineSegment X(46, f), Y(190, f)
    sp.AppendLineSegment X(60, f), Y(172, f)
    sp.AppendLineSegment X(132, f), Y(172, f)
    sp.AppendLineSegment X(146, f), Y(190, f)
    sp.Closed = True
    Set shp = lyr.CreateCurve(crv)
    EstiloCorte shp
    If conDoblez Then
        Set lyr = doc.ActivePage.CreateLayer("DOBLEZ - NO CORTAR")
        FoldLine doc, lyr, f, 146, 190, 246, 190
        FoldLine doc, lyr, f, 146, 290, 246, 290
        FoldLine doc, lyr, f, 146, 190, 146, 290
        FoldLine doc, lyr, f, 246, 190, 246, 290
        FoldLine doc, lyr, f, 146, 90, 246, 90
        FoldLine doc, lyr, f, 146, 390, 246, 390
        FoldLine doc, lyr, f, 46, 190, 46, 290
        FoldLine doc, lyr, f, 346, 190, 346, 290
        FoldLine doc, lyr, f, 46, 190, 146, 190
        FoldLine doc, lyr, f, 246, 190, 346, 190
        FoldLine doc, lyr, f, 46, 290, 146, 290
        FoldLine doc, lyr, f, 246, 290, 346, 290
        FoldLine doc, lyr, f, 182.5, 40, 209.5, 40
        FoldLine doc, lyr, f, 182.5, 440, 209.5, 440
    End If
    Set NuevoMolde = doc
End Function

Private Sub EstiloCorte(ByVal shp As Shape)
    shp.Fill.ApplyNoFill
    shp.Outline.SetProperties 0.2, , CreateRGBColor(23, 23, 23)
End Sub

Private Sub FoldLine(ByVal doc As Document, ByVal lyr As Layer, ByVal f As Double, ByVal x1 As Double, ByVal y1 As Double, ByVal x2 As Double, ByVal y2 As Double)
    Dim crv As Curve, sp As SubPath, shp As Shape
    Set crv = Application.CreateCurve(doc)
    Set sp = crv.CreateSubPath(X(x1, f), Y(y1, f))
    sp.AppendLineSegment X(x2, f), Y(y2, f)
    Set shp = lyr.CreateCurve(crv)
    shp.Fill.ApplyNoFill
    shp.Outline.SetProperties 0.25, , CreateRGBColor(37, 99, 184)
    ' A dash style is cosmetic; a separate layer and cut-only file are the safeguards.
    On Error Resume Next
    With shp.Outline.Style
        .DashCount = 1
        .DashLength(1) = 12
        .GapLength(1) = 6
    End With
    On Error GoTo 0
End Sub
