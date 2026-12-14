Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.Accounting.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Security

Namespace Repositories
    Public NotInheritable Class ActivityLogStore
        Implements IActivityLogStore

        Private ReadOnly _factory As DbConnectionFactory

        Public Sub New(factory As DbConnectionFactory)
            If factory Is Nothing Then Throw New ArgumentNullException(NameOf(factory))
            _factory = factory
        End Sub

        Public Async Function GetLogsAsync(
            filter As ActivityLogFilter,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ActivityLogRecord)) Implements IActivityLogStore.GetLogsAsync

            Dim effective As ActivityLogFilter = If(filter, New ActivityLogFilter())
            Dim limitVal As Integer = Math.Max(1, Math.Min(500, effective.Limit))

            Dim list As New List(Of ActivityLogRecord)()
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim clauses As New List(Of String)()

                    If Not String.IsNullOrWhiteSpace(effective.SourceApp) Then
                        clauses.Add("SourceApp = @sourceApp")
                        cmd.Parameters.AddWithValue("@sourceApp", effective.SourceApp.Trim())
                    End If

                    If Not String.IsNullOrWhiteSpace(effective.ActionType) Then
                        clauses.Add("ActionType = @actionType")
                        cmd.Parameters.AddWithValue("@actionType", effective.ActionType.Trim())
                    End If

                    If Not String.IsNullOrWhiteSpace(effective.UsernameSearch) Then
                        clauses.Add("Username LIKE @userPattern")
                        cmd.Parameters.AddWithValue("@userPattern", $"%{effective.UsernameSearch.Trim()}%")
                    End If

                    If effective.FromManilaDate.HasValue Then
                        Dim fromUtc As DateTime = DateTime.SpecifyKind(effective.FromManilaDate.Value.Date, DateTimeKind.Utc).AddHours(-8)
                        clauses.Add("OccurredAt >= @fromUtc")
                        AddUtcDateTimeParam(cmd, "@fromUtc", fromUtc)
                    End If

                    If effective.ToManilaDate.HasValue Then
                        Dim toUtcExclusive As DateTime = DateTime.SpecifyKind(effective.ToManilaDate.Value.Date.AddDays(1), DateTimeKind.Utc).AddHours(-8)
                        clauses.Add("OccurredAt < @toUtc")
                        AddUtcDateTimeParam(cmd, "@toUtc", toUtcExclusive)
                    End If

                    Dim whereSql As String = If(clauses.Count > 0, "WHERE " & String.Join(" AND ", clauses) & " ", String.Empty)
                    cmd.CommandText =
                        "SELECT Id, OccurredAt, SourceApp, UserId, Username, UserRole, ActionType, EntityType, EntityId, Summary, MachineName, IsSuccess " &
                        "FROM Sys_ActivityLogs " &
                        whereSql &
                        "ORDER BY OccurredAt DESC, Id DESC " &
                        "LIMIT @limit;"
                    cmd.Parameters.AddWithValue("@limit", limitVal)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            list.Add(New ActivityLogRecord() With {
                                .Id = reader.GetInt64Safe("Id"),
                                .OccurredAtUtc = reader.GetUtcDateTime("OccurredAt"),
                                .SourceApp = reader.GetString("SourceApp"),
                                .UserId = reader.GetNullableInt32("UserId"),
                                .Username = reader.GetString("Username"),
                                .UserRole = reader.GetNullableInt32("UserRole"),
                                .ActionType = reader.GetString("ActionType"),
                                .EntityType = reader.GetNullableString("EntityType"),
                                .EntityId = reader.GetNullableString("EntityId"),
                                .Summary = reader.GetString("Summary"),
                                .MachineName = reader.GetString("MachineName"),
                                .IsSuccess = reader.GetBooleanSafe("IsSuccess")
                            })
                        End While
                    End Using
                End Using
            End Using

            Return list
        End Function

        Public Async Function InsertActivityLogAutocommitAsync(
            entry As ActivityLogEntry,
            Optional ct As CancellationToken = Nothing) As Task Implements IActivityLogStore.InsertActivityLogAutocommitAsync

            Await ActivityLogWriter.WriteAutocommitAsync(_factory, entry, ct).ConfigureAwait(False)
        End Function
    End Class
End Namespace
