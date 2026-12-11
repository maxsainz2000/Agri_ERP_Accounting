Option Strict On
Option Explicit On
Option Compare Binary

Namespace Global.VISTA.Shared.Enums
    ''' <summary>
    ''' Supported settlement methods shared across POS, Procurement AP, and Accounting.
    ''' </summary>
    Public Enum PaymentMethod
        Cash = 1
        GCash = 2
        BankTransfer = 3
        Credit = 4
    End Enum
End Namespace
