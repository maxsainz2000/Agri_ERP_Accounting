Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Data

Namespace Global.VISTA.Shared.Exporting
    Public NotInheritable Class ReportTableSection
        Public Property Heading As String = String.Empty
        Public Property Columns As IReadOnlyList(Of String) = Array.Empty(Of String)()
        Public Property ColumnWeights As IReadOnlyList(Of Single) = Array.Empty(Of Single)()
        Public Property FirstRightAlignedColumn As Integer = Integer.MaxValue
        Public Property Rows As IReadOnlyList(Of IReadOnlyList(Of String)) = Array.Empty(Of IReadOnlyList(Of String))()
        Public Property BoldRowIndices As IReadOnlyCollection(Of Integer) = Array.Empty(Of Integer)()
    End Class

    Public NotInheritable Class ReportDocumentSpec
        Public Property Title As String = String.Empty
        Public Property Subtitle As String = String.Empty
        Public Property SellerName As String = String.Empty
        Public Property SellerAddress As String = String.Empty
        Public Property SellerTin As String = String.Empty
        Public Property Columns As IReadOnlyList(Of String) = Array.Empty(Of String)()
        Public Property FirstRightAlignedColumn As Integer = Integer.MaxValue
        Public Property Rows As IReadOnlyList(Of IReadOnlyList(Of String)) = Array.Empty(Of IReadOnlyList(Of String))()
        Public Property SummaryLines As IReadOnlyList(Of String) = Array.Empty(Of String)()
        Public Property Sections As IReadOnlyList(Of ReportTableSection) = Array.Empty(Of ReportTableSection)()
        Public Property FooterNote As String = String.Empty
        Public Property SuggestedFileName As String = "VISTA_Report.pdf"
        Public Property GeneratedAtUtc As DateTime = ManilaBusinessClock.UtcNow()
    End Class
End Namespace
