Option Strict On
Option Explicit On
Option Compare Binary

Namespace Domain
    Public Enum PurchaseOrderStatus
        Draft = 1
        Submitted = 2
        Received = 3
        Verified = 4
        Closed = 5
        Cancelled = 6
    End Enum

    Public Enum VatReturnPeriodType
        Monthly = 0
        Quarterly = 1
    End Enum

    Public Enum RowLockMode
        None = 0
        Share = 1
        ForUpdate = 2
    End Enum

    Public Enum AccountsPayableFilter
        All = 0
        Outstanding = 1
        Overdue = 2
        Paid = 3
    End Enum
End Namespace
