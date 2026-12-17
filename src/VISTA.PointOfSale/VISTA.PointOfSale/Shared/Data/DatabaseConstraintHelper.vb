Option Strict On
Option Explicit On
Option Compare Binary

Imports MySqlConnector

Namespace Global.VISTA.Shared.Data
    ''' <summary>
    ''' Maps MariaDB SQLSTATE and error numbers to actionable domain diagnostics.
    ''' </summary>
    Public NotInheritable Class DatabaseConstraintHelper
        Private Sub New()
        End Sub

        Public Shared Function IsSignal45000(sqlState As String) As Boolean
            Return String.Equals(sqlState, "45000", StringComparison.Ordinal)
        End Function

        Public Shared Function IsSignal45000(ex As MySqlException) As Boolean
            Return ex IsNot Nothing AndAlso IsSignal45000(ex.SqlState)
        End Function

        Public Shared Function IsDuplicateKey(errorNumber As Integer) As Boolean
            Return errorNumber = 1062
        End Function

        Public Shared Function IsDuplicateKey(ex As MySqlException) As Boolean
            Return ex IsNot Nothing AndAlso IsDuplicateKey(ex.Number)
        End Function

        Public Shared Function IsForeignKeyViolation(errorNumber As Integer) As Boolean
            Return errorNumber = 1451 OrElse errorNumber = 1452
        End Function

        Public Shared Function IsForeignKeyViolation(ex As MySqlException) As Boolean
            Return ex IsNot Nothing AndAlso IsForeignKeyViolation(ex.Number)
        End Function

        Public Shared Function IsMissingTable(errorNumber As Integer) As Boolean
            Return errorNumber = 1146
        End Function

        Public Shared Function IsMissingTable(ex As MySqlException) As Boolean
            Return ex IsNot Nothing AndAlso IsMissingTable(ex.Number)
        End Function

        Public Shared Function IsAccessDenied(errorNumber As Integer) As Boolean
            Return errorNumber = 1142 OrElse errorNumber = 1143
        End Function

        Public Shared Function IsAccessDenied(ex As MySqlException) As Boolean
            Return ex IsNot Nothing AndAlso IsAccessDenied(ex.Number)
        End Function

        Public Shared Function TranslateErrorMessage(ex As MySqlException) As String
            If ex Is Nothing Then Throw New ArgumentNullException(NameOf(ex))
            Return TranslateErrorMessage(ex.Number, ex.SqlState, ex.Message)
        End Function

        Public Shared Function TranslateErrorMessage(errorNumber As Integer, sqlState As String, Optional rawMessage As String = Nothing) As String
            If IsSignal45000(sqlState) Then
                Return If(String.IsNullOrWhiteSpace(rawMessage),
                          "Operation blocked by BIR immutability or database business rule.",
                          rawMessage)
            End If

            If IsDuplicateKey(errorNumber) Then
                Return "A record with the same unique identifier already exists."
            End If

            If IsForeignKeyViolation(errorNumber) Then
                Return "This record is referenced by other transactions and cannot be deleted or linked to a missing parent."
            End If

            If IsMissingTable(errorNumber) Then
                Return "Required VISTA database schema objects are missing. Run db/01_schema.sql through db/09_cross_module_hardening.sql."
            End If

            If IsAccessDenied(errorNumber) Then
                Return "Database permission denied for the current VISTA module account."
            End If

            If DeadlockRetryHelper.IsTransientLockError(errorNumber) Then
                Return "The database is temporarily busy due to concurrent activity. Please retry."
            End If

            Return If(String.IsNullOrWhiteSpace(rawMessage),
                      $"Unexpected database error ({errorNumber}).",
                      rawMessage)
        End Function
    End Class
End Namespace
