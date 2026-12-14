Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Diagnostics
Imports System.Globalization
Imports System.IO
Imports System.Text
Imports System.Threading
Imports MySqlConnector
Imports VISTA.Accounting.Domain
Imports VISTA.Shared.Data

Namespace Repositories
    ''' <summary>
    ''' Executes consistent base-table SQL snapshots using vista_acc credentials only:
    ''' prefers local mysqldump.exe / mariadb-dump.exe and falls back automatically to pure-MySqlConnector.
    ''' </summary>
    Public NotInheritable Class DatabaseBackupExecutor
        Implements IDatabaseBackupExecutor

        Private Const MaxInsertBatchBytes As Integer = 1024 * 1024
        Private ReadOnly _factory As DbConnectionFactory

        Public Sub New(factory As DbConnectionFactory)
            If factory Is Nothing Then Throw New ArgumentNullException(NameOf(factory))
            _factory = factory
        End Sub

        Public Async Function ExecuteBackupAsync(
            outputPath As String,
            Optional allowExternalDumpTool As Boolean = True,
            Optional ct As CancellationToken = Nothing) As Task(Of DatabaseBackupResult) Implements IDatabaseBackupExecutor.ExecuteBackupAsync

            If String.IsNullOrWhiteSpace(outputPath) Then
                Throw New ArgumentException("Backup output path is required.", NameOf(outputPath))
            End If

            Dim fullPath As String = Path.GetFullPath(outputPath.Trim())
            Dim parentDir As String = Path.GetDirectoryName(fullPath)
            If Not String.IsNullOrWhiteSpace(parentDir) AndAlso Not Directory.Exists(parentDir) Then
                Directory.CreateDirectory(parentDir)
            End If

            Dim csb As New MySqlConnectionStringBuilder(_factory.ConnectionString)
            If String.IsNullOrWhiteSpace(csb.Database) Then
                Throw New InvalidOperationException("Database name is missing from the connection string.")
            End If

            Dim tmpPath As String = fullPath & ".tmp"
            Try
                If File.Exists(tmpPath) Then File.Delete(tmpPath)

                If allowExternalDumpTool Then
                    Dim dumpExe As String = FindDumpExecutable()
                    If Not String.IsNullOrWhiteSpace(dumpExe) Then
                        Dim externalOk As Boolean = Await TryRunExternalDumpAsync(dumpExe, csb, tmpPath, ct).ConfigureAwait(False)
                        If externalOk AndAlso File.Exists(tmpPath) Then
                            Dim fi As New FileInfo(tmpPath)
                            If fi.Length > 0 Then
                                Dim tblCount As Integer = Await CountBaseTablesAsync(ct).ConfigureAwait(False)
                                File.Move(tmpPath, fullPath, overwrite:=True)
                                Return New DatabaseBackupResult() With {
                                    .OutputPath = fullPath,
                                    .FileSizeBytes = New FileInfo(fullPath).Length,
                                    .EngineUsed = Path.GetFileName(dumpExe),
                                    .TableCount = tblCount,
                                    .CompletedAtUtc = ManilaBusinessClock.UtcNow()
                                }
                            End If
                        End If

                        If File.Exists(tmpPath) Then File.Delete(tmpPath)
                    End If
                End If

                Dim connectorTables As Integer = Await WritePureMySqlConnectorSnapshotAsync(csb, tmpPath, ct).ConfigureAwait(False)
                File.Move(tmpPath, fullPath, overwrite:=True)
                Return New DatabaseBackupResult() With {
                    .OutputPath = fullPath,
                    .FileSizeBytes = New FileInfo(fullPath).Length,
                    .EngineUsed = "MySqlConnector",
                    .TableCount = connectorTables,
                    .CompletedAtUtc = ManilaBusinessClock.UtcNow()
                }
            Catch
                Try
                    If File.Exists(tmpPath) Then File.Delete(tmpPath)
                Catch
                End Try
                Throw
            End Try
        End Function

        Private Shared Function FindDumpExecutable() As String
            Dim xamppDump As String = "C:\xampp\mysql\bin\mysqldump.exe"
            If File.Exists(xamppDump) Then
                Return xamppDump
            End If

            Dim pathEnv As String = Environment.GetEnvironmentVariable("PATH")
            If String.IsNullOrWhiteSpace(pathEnv) Then Return Nothing

            For Each name As String In {"mysqldump.exe", "mariadb-dump.exe"}
                For Each dirEntry As String In pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                    Try
                        Dim candidate As String = Path.Combine(dirEntry.Trim(), name)
                        If File.Exists(candidate) Then
                            Return candidate
                        End If
                    Catch
                    End Try
                Next
            Next

            Return Nothing
        End Function

        Private Shared Async Function TryRunExternalDumpAsync(
            dumpExe As String,
            csb As MySqlConnectionStringBuilder,
            tmpPath As String,
            ct As CancellationToken) As Task(Of Boolean)

            Dim dbName As String = csb.Database
            Dim args As New List(Of String) From {
                $"--host={csb.Server}",
                $"--port={csb.Port.ToString(CultureInfo.InvariantCulture)}",
                $"--user={csb.UserID}",
                "--single-transaction",
                "--skip-lock-tables",
                "--skip-triggers",
                "--no-tablespaces",
                "--default-character-set=utf8mb4",
                $"--result-file={tmpPath}",
                $"--ignore-table={dbName}.v_CurrentStock",
                $"--ignore-table={dbName}.v_ProductCatalog",
                $"--ignore-table={dbName}.v_InventoryValuation"
            }

            If csb.SslMode = MySqlSslMode.None Then
                args.Add("--skip-ssl")
            ElseIf csb.SslMode = MySqlSslMode.Required OrElse csb.SslMode = MySqlSslMode.VerifyCA OrElse csb.SslMode = MySqlSslMode.VerifyFull Then
                args.Add("--ssl")
            End If

            args.Add(dbName)

            Dim psi As New ProcessStartInfo() With {
                .FileName = dumpExe,
                .UseShellExecute = False,
                .RedirectStandardError = True,
                .RedirectStandardOutput = True,
                .CreateNoWindow = True
            }
            For Each a As String In args
                psi.ArgumentList.Add(a)
            Next

            If Not String.IsNullOrEmpty(csb.Password) Then
                psi.Environment("MYSQL_PWD") = csb.Password
            End If

            Try
                Using proc As New Process()
                    proc.StartInfo = psi
                    If Not proc.Start() Then Return False

                    Dim stderrTask As Task(Of String) = proc.StandardError.ReadToEndAsync()
                    Dim stdoutTask As Task(Of String) = proc.StandardOutput.ReadToEndAsync()

                    Using timeoutCts As CancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(ct)
                        timeoutCts.CancelAfter(TimeSpan.FromSeconds(300))
                        Try
                            Await proc.WaitForExitAsync(timeoutCts.Token).ConfigureAwait(False)
                        Catch
                            Try
                                If Not proc.HasExited Then proc.Kill(entireProcessTree:=True)
                            Catch
                            End Try
                            If ct.IsCancellationRequested Then Throw
                            Return False
                        End Try
                    End Using

                    Dim stderr As String = Await stderrTask.ConfigureAwait(False)
                    Await stdoutTask.ConfigureAwait(False)
                    If proc.ExitCode <> 0 Then
                        Trace.WriteLine($"[DatabaseBackupExecutor] {Path.GetFileName(dumpExe)} exited {proc.ExitCode}: {stderr}")
                        Return False
                    End If

                    Return True
                End Using
            Catch ex As OperationCanceledException
                Throw
            Catch ex As Exception
                Trace.WriteLine($"[DatabaseBackupExecutor] External dump tool error: {ex.Message}")
                Return False
            End Try
        End Function

        Private Async Function CountBaseTablesAsync(ct As CancellationToken) As Task(Of Integer)
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_TYPE = 'BASE TABLE';"
                    Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
                End Using
            End Using
        End Function

        Private Shared Async Function WritePureMySqlConnectorSnapshotAsync(
            sourceCsb As MySqlConnectionStringBuilder,
            tmpPath As String,
            ct As CancellationToken) As Task(Of Integer)

            Dim nonPooledCsb As New MySqlConnectionStringBuilder(sourceCsb.ConnectionString) With {
                .Pooling = False,
                .AllowZeroDateTime = False,
                .ConvertZeroDateTime = False,
                .DefaultCommandTimeout = 300
            }

            Dim utf8NoBom As New UTF8Encoding(encoderShouldEmitUTF8Identifier:=False)

            Using conn As New MySqlConnection(nonPooledCsb.ConnectionString)
                Await conn.OpenAsync(ct).ConfigureAwait(False)

                Dim snapshotStarted As Boolean = False
                Try
                    Using initCmd As MySqlCommand = conn.CreateCommand()
                        initCmd.CommandTimeout = 300
                        initCmd.CommandText =
                            "SET time_zone = '+00:00';" &
                            "SET TRANSACTION ISOLATION LEVEL REPEATABLE READ;" &
                            "START TRANSACTION WITH CONSISTENT SNAPSHOT, READ ONLY;"
                        Await initCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                        snapshotStarted = True
                    End Using

                    Dim tableNames As New List(Of String)()
                    Using tblCmd As MySqlCommand = conn.CreateCommand()
                        tblCmd.CommandTimeout = 300
                        tblCmd.CommandText = "SHOW FULL TABLES WHERE Table_type = 'BASE TABLE';"
                        Using reader As MySqlDataReader = Await tblCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                            While Await reader.ReadAsync(ct).ConfigureAwait(False)
                                tableNames.Add(reader.GetString(0))
                            End While
                        End Using
                    End Using
                    tableNames.Sort(StringComparer.OrdinalIgnoreCase)

                    Using writer As New StreamWriter(tmpPath, append:=False, encoding:=utf8NoBom, bufferSize:=65536)
                        Await writer.WriteLineAsync("-- VISTA Pure-MySqlConnector Consistent SQL Snapshot (Base Tables Only)").ConfigureAwait(False)
                        Await writer.WriteLineAsync($"-- GeneratedUtc: {ManilaBusinessClock.UtcNow().ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture)}Z").ConfigureAwait(False)
                        Await writer.WriteLineAsync("SET NAMES utf8mb4;").ConfigureAwait(False)
                        Await writer.WriteLineAsync("SET time_zone = '+00:00';").ConfigureAwait(False)
                        Await writer.WriteLineAsync("SET SQL_MODE='NO_AUTO_VALUE_ON_ZERO';").ConfigureAwait(False)
                        Await writer.WriteLineAsync("SET FOREIGN_KEY_CHECKS=0;").ConfigureAwait(False)
                        Await writer.WriteLineAsync().ConfigureAwait(False)

                        For Each tblName As String In tableNames
                            ct.ThrowIfCancellationRequested()

                            Dim escapedTbl As String = tblName.Replace("`", "``")
                            Dim createSql As String = String.Empty
                            Using createCmd As MySqlCommand = conn.CreateCommand()
                                createCmd.CommandTimeout = 300
                                createCmd.CommandText = $"SHOW CREATE TABLE `{escapedTbl}`;"
                                Using rdr As MySqlDataReader = Await createCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                                    If Await rdr.ReadAsync(ct).ConfigureAwait(False) Then
                                        createSql = rdr.GetString(1)
                                    End If
                                End Using
                            End Using

                            Await writer.WriteLineAsync($"DROP TABLE IF EXISTS `{escapedTbl}`;").ConfigureAwait(False)
                            Await writer.WriteLineAsync(createSql & ";").ConfigureAwait(False)
                            Await writer.WriteLineAsync().ConfigureAwait(False)

                            Dim columns As New List(Of String)()
                            Using colCmd As MySqlCommand = conn.CreateCommand()
                                colCmd.CommandTimeout = 300
                                colCmd.CommandText =
                                    "SELECT COLUMN_NAME " &
                                    "FROM INFORMATION_SCHEMA.COLUMNS " &
                                    "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tbl AND EXTRA NOT LIKE '%GENERATED%' " &
                                    "ORDER BY ORDINAL_POSITION;"
                                colCmd.Parameters.AddWithValue("@tbl", tblName)
                                Using rdr As MySqlDataReader = Await colCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                                    While Await rdr.ReadAsync(ct).ConfigureAwait(False)
                                        columns.Add(rdr.GetString(0))
                                    End While
                                End Using
                            End Using

                            If columns.Count = 0 Then Continue For

                            Dim colListSql As String = String.Join(", ", columns.Select(Function(c) $"`{c.Replace("`", "``")}`"))
                            Dim insertPrefix As String = $"INSERT INTO `{escapedTbl}` ({colListSql}) VALUES "
                            Dim batchBuilder As New StringBuilder()
                            Dim batchBytes As Integer = 0

                            Using dataCmd As MySqlCommand = conn.CreateCommand()
                                dataCmd.CommandTimeout = 300
                                dataCmd.CommandText = $"SELECT {colListSql} FROM `{escapedTbl}`;"
                                Using rdr As MySqlDataReader = Await dataCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                                    While Await rdr.ReadAsync(ct).ConfigureAwait(False)
                                        Dim rowSb As New StringBuilder("(")
                                        For i As Integer = 0 To columns.Count - 1
                                            If i > 0 Then rowSb.Append(",")
                                            rowSb.Append(FormatSqlLiteral(rdr.GetValue(i)))
                                        Next
                                        rowSb.Append(")")

                                        Dim rowStr As String = rowSb.ToString()
                                        Dim rowByteCount As Integer = utf8NoBom.GetByteCount(rowStr)

                                        If batchBuilder.Length > 0 AndAlso (batchBytes + rowByteCount + 2 > MaxInsertBatchBytes) Then
                                            batchBuilder.Append(";")
                                            Await writer.WriteLineAsync(batchBuilder.ToString()).ConfigureAwait(False)
                                            batchBuilder.Clear()
                                            batchBytes = 0
                                        End If

                                        If batchBuilder.Length = 0 Then
                                            batchBuilder.Append(insertPrefix)
                                            batchBytes = utf8NoBom.GetByteCount(insertPrefix)
                                        Else
                                            batchBuilder.Append(",")
                                            batchBytes += 1
                                        End If

                                        batchBuilder.Append(rowStr)
                                        batchBytes += rowByteCount
                                    End While
                                End Using
                            End Using

                            If batchBuilder.Length > 0 Then
                                batchBuilder.Append(";")
                                Await writer.WriteLineAsync(batchBuilder.ToString()).ConfigureAwait(False)
                                Await writer.WriteLineAsync().ConfigureAwait(False)
                            End If
                        Next

                        Await writer.WriteLineAsync("SET FOREIGN_KEY_CHECKS=1;").ConfigureAwait(False)
                        Await writer.FlushAsync().ConfigureAwait(False)
                    End Using

                    Using commitCmd As MySqlCommand = conn.CreateCommand()
                        commitCmd.CommandTimeout = 300
                        commitCmd.CommandText = "COMMIT;"
                        Await commitCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                        snapshotStarted = False
                    End Using

                    Return tableNames.Count
                Finally
                    If snapshotStarted Then
                        Try
                            Using rbCmd As MySqlCommand = conn.CreateCommand()
                                rbCmd.CommandText = "ROLLBACK;"
                                rbCmd.ExecuteNonQuery()
                            End Using
                        Catch
                        End Try
                    End If
                End Try
            End Using
        End Function

        Private Shared Function FormatSqlLiteral(value As Object) As String
            If value Is Nothing OrElse value Is DBNull.Value Then
                Return "NULL"
            End If

            If TypeOf value Is Boolean Then
                Return If(DirectCast(value, Boolean), "1", "0")
            End If

            If TypeOf value Is DateTime Then
                Dim dt As DateTime = DirectCast(value, DateTime)
                Return $"'{dt.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture)}'"
            End If

            If TypeOf value Is MySqlDateTime Then
                Dim mdt As MySqlDateTime = DirectCast(value, MySqlDateTime)
                If Not mdt.IsValidDateTime Then
                    Return "'0000-00-00 00:00:00'"
                End If
                Return $"'{mdt.GetDateTime().ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture)}'"
            End If

            If TypeOf value Is DateOnly Then
                Dim dOnly As DateOnly = DirectCast(value, DateOnly)
                Return $"'{dOnly.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}'"
            End If

            If TypeOf value Is TimeSpan Then
                Dim ts As TimeSpan = DirectCast(value, TimeSpan)
                Return $"'{ts.ToString("c", CultureInfo.InvariantCulture)}'"
            End If

            If TypeOf value Is Byte() Then
                Dim bytes As Byte() = DirectCast(value, Byte())
                If bytes.Length = 0 Then Return "X''"
                Return "0x" & Convert.ToHexString(bytes)
            End If

            If TypeOf value Is Byte OrElse TypeOf value Is SByte OrElse
               TypeOf value Is Int16 OrElse TypeOf value Is UInt16 OrElse
               TypeOf value Is Int32 OrElse TypeOf value Is UInt32 OrElse
               TypeOf value Is Int64 OrElse TypeOf value Is UInt64 OrElse
               TypeOf value Is Decimal OrElse TypeOf value Is Double OrElse TypeOf value Is Single Then
                Return Convert.ToString(value, CultureInfo.InvariantCulture)
            End If

            Dim str As String = Convert.ToString(value, CultureInfo.InvariantCulture)
            Dim sb As New StringBuilder("'", str.Length + 8)
            For Each ch As Char In str
                Select Case ch
                    Case "\"c
                        sb.Append("\\")
                    Case "'"c
                        sb.Append("\'")
                    Case ChrW(0)
                        sb.Append("\0")
                    Case ControlChars.Lf
                        sb.Append("\n")
                    Case ControlChars.Cr
                        sb.Append("\r")
                    Case ChrW(&H1A)
                        sb.Append("\Z")
                    Case Else
                        sb.Append(ch)
                End Select
            Next
            sb.Append("'"c)
            Return sb.ToString()
        End Function
    End Class
End Namespace
