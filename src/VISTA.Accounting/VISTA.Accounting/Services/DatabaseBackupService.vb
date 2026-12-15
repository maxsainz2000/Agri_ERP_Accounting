Option Strict On
Option Explicit On
Option Compare Binary

Imports System.IO
Imports System.Threading
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class DatabaseBackupService
        Private ReadOnly _backupExecutor As IDatabaseBackupExecutor
        Private ReadOnly _activityLogStore As IActivityLogStore

        Public Sub New(backupExecutor As IDatabaseBackupExecutor, activityLogStore As IActivityLogStore)
            If backupExecutor Is Nothing Then Throw New ArgumentNullException(NameOf(backupExecutor))
            If activityLogStore Is Nothing Then Throw New ArgumentNullException(NameOf(activityLogStore))
            _backupExecutor = backupExecutor
            _activityLogStore = activityLogStore
        End Sub

        Public Async Function ExecuteBackupAsync(
            outputPath As String,
            Optional allowExternalDumpTool As Boolean = True,
            Optional ct As CancellationToken = Nothing) As Task(Of DatabaseBackupResult)

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.SYS_USER_MANAGE, UserRole.SuperAdmin)

            If String.IsNullOrWhiteSpace(outputPath) Then
                Throw New ArgumentException("Backup destination file path is required.", NameOf(outputPath))
            End If

            Dim trimmedPath As String = outputPath.Trim()
            Dim invalidChars As Char() = Path.GetInvalidPathChars()
            If trimmedPath.IndexOfAny(invalidChars) >= 0 Then
                Throw New ArgumentException("Backup destination path contains invalid characters.", NameOf(outputPath))
            End If

            If Not Path.IsPathRooted(trimmedPath) Then
                Throw New ArgumentException("Backup destination path must be a rooted path.", NameOf(outputPath))
            End If

            Dim parentDir As String = Path.GetDirectoryName(trimmedPath)
            Dim fileName As String = Path.GetFileName(trimmedPath)
            If String.IsNullOrWhiteSpace(parentDir) OrElse String.IsNullOrWhiteSpace(fileName) OrElse String.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(fileName)) Then
                Throw New ArgumentException("Backup destination must specify a valid rooted directory and file name.", NameOf(outputPath))
            End If
            If fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 Then
                Throw New ArgumentException("Backup file name contains invalid characters.", NameOf(outputPath))
            End If

            Dim ext As String = Path.GetExtension(trimmedPath)
            If Not String.Equals(ext, ".sql", StringComparison.OrdinalIgnoreCase) Then
                Throw New ArgumentException("Backup destination file must have a .sql extension.", NameOf(outputPath))
            End If

            Dim fullPath As String = Path.GetFullPath(trimmedPath)
            Dim result As DatabaseBackupResult = Await _backupExecutor.ExecuteBackupAsync(fullPath, allowExternalDumpTool, ct).ConfigureAwait(False)

            Await _activityLogStore.InsertActivityLogAutocommitAsync(
                New ActivityLogEntry() With {
                    .SourceApp = "VISTA.Accounting",
                    .UserId = SessionContext.CurrentUserId,
                    .Username = SessionContext.CurrentUsername,
                    .UserRole = CInt(SessionContext.CurrentRole),
                    .ActionType = ActivityActionTypes.DB_BACKUP,
                    .EntityType = "DatabaseBackup",
                    .EntityId = Path.GetFileName(result.OutputPath),
                    .Summary = $"Exported SQL backup ({result.TableCount} base tables, {result.FileSizeBytes} bytes) via {result.EngineUsed}.",
                    .OccurredAtUtc = ManilaBusinessClock.UtcNow(),
                    .IsSuccess = True
                },
                ct).ConfigureAwait(False)

            Return result
        End Function
    End Class
End Namespace
