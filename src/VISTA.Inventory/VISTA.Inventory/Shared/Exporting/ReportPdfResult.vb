Option Strict On
Option Explicit On
Option Compare Binary

Namespace Global.VISTA.Shared.Exporting
    Public Class ReportPdfResult
        Public Property PdfBytes As Byte() = Array.Empty(Of Byte)()
        Public Property PageImages As IReadOnlyList(Of Byte()) = Array.Empty(Of Byte())()
        Public Property SuggestedFileName As String = String.Empty
    End Class
End Namespace
