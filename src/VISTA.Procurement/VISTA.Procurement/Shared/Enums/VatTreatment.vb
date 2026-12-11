Option Strict On
Option Explicit On
Option Compare Binary

Namespace Global.VISTA.Shared.Enums
    ''' <summary>
    ''' Philippine NIRC VAT classification for products, purchases, and sales lines.
    ''' </summary>
    Public Enum VatTreatment
        Vatable = 0
        Exempt = 1
        ZeroRated = 2
    End Enum
End Namespace
