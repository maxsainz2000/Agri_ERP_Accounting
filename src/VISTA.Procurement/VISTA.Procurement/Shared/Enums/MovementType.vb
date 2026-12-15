Option Strict On
Option Explicit On
Option Compare Binary

Namespace Global.VISTA.Shared.Enums
    ''' <summary>
    ''' Canonical movement type constants stored in Inv_StockMovements.MovementType.
    ''' </summary>
    Public NotInheritable Class MovementType
        Public Const Sale As String = "Sale"
        Public Const Receipt As String = "Receipt"
        Public Const Shrinkage As String = "Shrinkage"
        Public Const [Return] As String = "Return"
        Public Const VendorReturn As String = "VendorReturn"
        Public Const Adjustment As String = "Adjustment"

        Private Sub New()
        End Sub
    End Class
End Namespace
