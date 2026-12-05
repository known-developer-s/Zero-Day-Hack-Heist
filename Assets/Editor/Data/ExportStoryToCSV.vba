' StoryData.xlsm 전용 - 저장 시 자동으로 CSV 내보내기
' 내보내는 위치: Assets/Resources/StoryData/<시트 이름>.csv
'
' 사용법:
' 1. StoryData.xlsx를 Excel로 열기
' 2. Alt + F11로 VBA 편집기 열기
' 3. 왼쪽 프로젝트 창에서 ThisWorkbook 더블클릭
' 4. 이 코드 전체 붙여넣기
' 5. 파일 > 다른 이름으로 저장 > "Excel 매크로 사용 통합 문서(*.xlsm)"로 같은 폴더에 StoryData.xlsm 저장
'
' GameData용 ExportToCSV.vba와 다른 점:
' - 이름이 _ 로 시작하는 시트는 내보내지 않음 (_Guide 같은 안내용 시트)
' - 마지막 행을 A열(id)이 아니라 모든 열 기준으로 찾음
'   (대사 이어지는 줄은 id가 비어 있어서 A열 기준이면 맨 끝 대사가 잘림)
' - 큰따옴표가 들어간 대사도 CSV 규칙대로 감쌈

Private Sub Workbook_BeforeSave(ByVal SaveAsUI As Boolean, Cancel As Boolean)
    On Error Resume Next
    ExportAllSheetsToCSV
End Sub

Private Sub ExportAllSheetsToCSV()
    Dim ws As Worksheet
    Dim csvPath As String
    Dim unityDataPath As String

    unityDataPath = ThisWorkbook.Path & "\..\..\Resources\StoryData\"

    If Dir(unityDataPath, vbDirectory) = "" Then
        MkDir unityDataPath
    End If

    For Each ws In ThisWorkbook.Worksheets
        ' _ 로 시작하는 시트는 안내/메모용이라 스킵
        If Left(ws.Name, 1) <> "_" Then
            csvPath = unityDataPath & ws.Name & ".csv"
            ExportSheetToCSV ws, csvPath
        End If
    Next ws
End Sub

Private Function FindLastRow(ws As Worksheet, lastCol As Long) As Long
    Dim j As Long
    Dim r As Long
    Dim maxRow As Long

    For j = 1 To lastCol
        r = ws.Cells(ws.Rows.Count, j).End(xlUp).Row
        If r > maxRow Then maxRow = r
    Next j

    FindLastRow = maxRow
End Function

Private Sub ExportSheetToCSV(ws As Worksheet, filePath As String)
    Dim lastRow As Long
    Dim lastCol As Long
    Dim i As Long, j As Long
    Dim line As String
    Dim cellValue As String
    Dim headerValue As String
    Dim stream As Object
    Dim isFirst As Boolean

    lastCol = ws.Cells(1, ws.Columns.Count).End(xlToLeft).Column
    lastRow = FindLastRow(ws, lastCol)

    If lastRow < 1 Or lastCol < 1 Then Exit Sub

    Set stream = CreateObject("ADODB.Stream")
    stream.Type = 2
    stream.Charset = "UTF-8"
    stream.Open

    For i = 1 To lastRow
        line = ""
        isFirst = True
        For j = 1 To lastCol
            ' _로 시작하는 컬럼은 스킵 (주석용)
            headerValue = CStr(ws.Cells(1, j).Value)
            If Left(headerValue, 1) = "_" Then GoTo NextColumn

            cellValue = CStr(ws.Cells(i, j).Value)

            ' 쉼표, 줄바꿈, 큰따옴표가 있으면 따옴표로 감싸고 내부 따옴표는 두 번 씀
            If InStr(cellValue, ",") > 0 Or InStr(cellValue, vbCr) > 0 Or InStr(cellValue, vbLf) > 0 Or InStr(cellValue, """") > 0 Then
                cellValue = """" & Replace(cellValue, """", """""") & """"
            End If

            If Not isFirst Then line = line & ","
            line = line & cellValue
            isFirst = False
NextColumn:
        Next j

        stream.WriteText line, 1
    Next i

    stream.SaveToFile filePath, 2
    stream.Close
    Set stream = Nothing
End Sub
