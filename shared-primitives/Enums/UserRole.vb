Option Strict On
Option Explicit On
Option Compare Binary

Namespace Global.VISTA.Shared.Enums
    ''' <summary>
    ''' Application-wide user roles mapped to Sys_UserAccounts.Role.
    ''' </summary>
    Public Enum UserRole
        Manager = 1
        Owner = 2
        SuperAdmin = 3
        ProcurementClerk = 4
        InventoryClerk = 5
        Cashier = 6
        Accountant = 7
    End Enum
End Namespace
