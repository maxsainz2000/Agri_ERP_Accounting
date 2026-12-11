Option Strict On
Option Explicit On
Option Compare Binary

Namespace Domain
    ''' <summary>
    ''' Explicit InnoDB row-lock mode for store read operations.
    ''' </summary>
    Public Enum RowLockMode
        None = 0
        Share = 1
        ForUpdate = 2
    End Enum

    ''' <summary>
    ''' Manila-calendar aggregation window for DailySummaryService.
    ''' </summary>
    Public Enum SummaryPeriodMode
        Daily = 0
        Weekly = 1
        Monthly = 2
    End Enum

    ''' <summary>
    ''' Cashier shift lifecycle status (Pos_CashierShifts.Status).
    ''' </summary>
    Public Enum CashierShiftStatus
        Open = 1
        Closed = 2
    End Enum

    ''' <summary>
    ''' E-wallet payment intent lifecycle status (Pos_PaymentIntents.Status).
    ''' Names match MariaDB ENUM values verbatim.
    ''' </summary>
    Public Enum PaymentIntentStatus
        Pending = 0
        Paid = 1
        Completed = 2
        Failed = 3
        Expired = 4
        Cancelled = 5
        PaidUnreconciled = 6
        RefundingUnreconciled = 7
        RefundingVoid = 8
        Refunded = 9
    End Enum

    ''' <summary>
    ''' Payment gateway refund execution status.
    ''' </summary>
    Public Enum GatewayRefundStatus
        Pending = 0
        Succeeded = 1
        Failed = 2
    End Enum
End Namespace
