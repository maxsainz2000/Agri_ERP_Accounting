Option Strict On
Option Explicit On
Option Compare Binary

Namespace Domain
    Public Enum RowLockMode
        None = 0
        Share = 1
        ForUpdate = 2
    End Enum

    Public Enum VatReturnPeriodType
        Monthly = 0
        Quarterly = 1
    End Enum

    Public Enum BirFormType
        Form2550M = 0
        Form2550Q = 1
        Form2551Q = 2
    End Enum

    Public Enum VatFilingStatus
        Draft = 0
        Generated = 1
        Filed = 2
        Amended = 3
    End Enum

    Public Enum ReportPeriodScope
        Monthly = 0
        Quarterly = 1
        Annual = 2
    End Enum

    Public Enum SalesSummaryRangeMode
        Daily = 0
        Weekly = 1
        Monthly = 2
        Custom = 3
    End Enum

    Public Enum VatReliefType
        SalesSls = 0
        PurchasesSlp = 1
    End Enum

    Public Enum ExpenseCategoryFilter
        All = 0
        Shrinkage = 1
        Operating = 2
    End Enum

    Public Enum TrialBalanceMode
        Unadjusted = 0
        Adjusted = 1
        PostClosing = 2
    End Enum

    Public Enum GlAccountType
        Asset = 0
        Liability = 1
        Equity = 2
        Revenue = 3
        Expense = 4
    End Enum

    Public Enum GlNormalBalance
        Debit = 0
        Credit = 1
    End Enum

    Public Enum GlCashFlowCategory
        Cash = 0
        OperatingWC = 1
        NonCashAdjustment = 2
        Investing = 3
        Financing = 4
        Excluded = 5
    End Enum

    Public Enum AgingPartyType
        AccountsReceivable = 0
        AccountsPayable = 1
    End Enum
End Namespace
