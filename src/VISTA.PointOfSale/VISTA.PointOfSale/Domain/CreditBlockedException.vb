Option Strict On
Option Explicit On
Option Compare Binary

Namespace Domain
    ''' <summary>
    ''' Raised when a customer utang account is blocked or carries a non-zero balance at credit checkout.
    ''' </summary>
    Public Class CreditBlockedException
        Inherits InvalidOperationException

        Public ReadOnly Property CreditAccountId As Integer
        Public ReadOnly Property CurrentBalance As Decimal
        Public ReadOnly Property IsBlocked As Boolean

        Public Sub New(
            creditAccountId As Integer,
            currentBalance As Decimal,
            isBlocked As Boolean,
            Optional message As String = Nothing)

            MyBase.New(
                If(String.IsNullOrWhiteSpace(message),
                   $"Credit account #{creditAccountId} is blocked from new credit sales (CurrentBalance={currentBalance:0.00}, IsBlocked={isBlocked}).",
                   message))
            Me.CreditAccountId = creditAccountId
            Me.CurrentBalance = currentBalance
            Me.IsBlocked = isBlocked
        End Sub
    End Class
End Namespace
