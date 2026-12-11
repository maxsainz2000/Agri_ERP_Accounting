Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Threading.Tasks
Imports MySqlConnector

Namespace Global.VISTA.Shared.Data
    ''' <summary>
    ''' Opens parameterized MySqlConnector connections pinned to UTC session time_zone.
    ''' </summary>
    Public NotInheritable Class DbConnectionFactory
        Private ReadOnly _connectionString As String

        Public Sub New(connectionString As String)
            If String.IsNullOrWhiteSpace(connectionString) Then
                Throw New ArgumentException("Connection string cannot be empty.", NameOf(connectionString))
            End If

            _connectionString = connectionString
        End Sub

        Public ReadOnly Property ConnectionString As String
            Get
                Return _connectionString
            End Get
        End Property

        Public Async Function OpenConnectionAsync(Optional cancellationToken As CancellationToken = Nothing) As Task(Of MySqlConnection)
            Dim connection As New MySqlConnection(_connectionString)
            Try
                Await connection.OpenAsync(cancellationToken).ConfigureAwait(False)
                Using cmd As MySqlCommand = connection.CreateCommand()
                    cmd.CommandText = "SET time_zone = '+00:00';"
                    Await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(False)
                End Using

                Return connection
            Catch
                connection.Dispose()
                Throw
            End Try
        End Function
    End Class
End Namespace
