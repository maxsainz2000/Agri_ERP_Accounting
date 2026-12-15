Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Threading.Tasks
Imports MySqlConnector

Namespace Global.VISTA.Shared.Data
    Public NotInheritable Class SchemaVerificationResult
        Public ReadOnly Property IsValid As Boolean
        Public ReadOnly Property AppliedCount As Integer
        Public ReadOnly Property LatestScript As String
        Public ReadOnly Property ErrorCode As Integer?
        Public ReadOnly Property Message As String

        Public Sub New(isValid As Boolean, appliedCount As Integer, latestScript As String, errorCode As Integer?, message As String)
            Me.IsValid = isValid
            Me.AppliedCount = appliedCount
            Me.LatestScript = latestScript
            Me.ErrorCode = errorCode
            Me.Message = message
        End Sub
    End Class

    ''' <summary>
    ''' Read-only startup verification against __SchemaMigrations (never executes DDL).
    ''' </summary>
    Public NotInheritable Class SchemaVersionVerifier
        Public Const AppMinRequiredScript As String = "08_procurement_closed_loop.sql"
        Public Const MinRequiredMigrationCount As Integer = 8

        Private Sub New()
        End Sub

        Public Shared Async Function VerifyAsync(
            factory As DbConnectionFactory,
            Optional cancellationToken As CancellationToken = Nothing) As Task(Of SchemaVerificationResult)

            If factory Is Nothing Then Throw New ArgumentNullException(NameOf(factory))

            Try
                Using connection As MySqlConnection = Await factory.OpenConnectionAsync(cancellationToken).ConfigureAwait(False)
                    Using cmd As MySqlCommand = connection.CreateCommand()
                        cmd.CommandText = "SELECT COUNT(*) AS AppliedCount, COALESCE(MAX(ScriptName), '') AS LatestScript FROM __SchemaMigrations;"
                        Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(False)
                            If Not Await reader.ReadAsync(cancellationToken).ConfigureAwait(False) Then
                                Return New SchemaVerificationResult(False, 0, String.Empty, Nothing, "Unable to read __SchemaMigrations.")
                            End If

                            Dim appliedCount As Integer = reader.GetInt32Safe("AppliedCount")
                            Dim latestScript As String = If(reader.GetNullableString("LatestScript"), String.Empty)

                            If appliedCount < MinRequiredMigrationCount OrElse String.CompareOrdinal(latestScript, AppMinRequiredScript) < 0 Then
                                Return New SchemaVerificationResult(
                                    False,
                                    appliedCount,
                                    latestScript,
                                    Nothing,
                                    $"Database schema is incomplete (applied={appliedCount}, latest='{latestScript}', required>='{AppMinRequiredScript}'). Apply db/01_schema.sql through db/{AppMinRequiredScript}.")
                            End If

                            Return New SchemaVerificationResult(True, appliedCount, latestScript, Nothing, "Schema verified.")
                        End Using
                    End Using
                End Using
            Catch ex As MySqlException
                Return New SchemaVerificationResult(
                    False,
                    0,
                    String.Empty,
                    ex.Number,
                    DatabaseConstraintHelper.TranslateErrorMessage(ex))
            Catch ex As Exception
                Return New SchemaVerificationResult(
                    False,
                    0,
                    String.Empty,
                    Nothing,
                    $"Database connection failed during schema verification: {ex.Message}")
            End Try
        End Function
    End Class
End Namespace
