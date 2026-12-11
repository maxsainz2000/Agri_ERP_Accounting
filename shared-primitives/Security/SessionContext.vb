Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Enums

Namespace Global.VISTA.Shared.Security
    ''' <summary>
    ''' Process-local authenticated user session and DB-loaded RBAC permission set.
    ''' </summary>
    Public NotInheritable Class SessionContext
        Private Shared ReadOnly SyncRoot As New Object()
        Private Shared ReadOnly EmptyPermissions As IReadOnlySet(Of String) = New HashSet(Of String)(StringComparer.Ordinal)

        Private Shared _isAuthenticated As Boolean
        Private Shared _currentUserId As Integer
        Private Shared _currentUsername As String = String.Empty
        Private Shared _currentRole As UserRole
        Private Shared _permissions As IReadOnlySet(Of String) = EmptyPermissions

        Private Sub New()
        End Sub

        Public Shared ReadOnly Property IsAuthenticated As Boolean
            Get
                SyncLock SyncRoot
                    Return _isAuthenticated
                End SyncLock
            End Get
        End Property

        Public Shared ReadOnly Property CurrentUserId As Integer
            Get
                SyncLock SyncRoot
                    Return _currentUserId
                End SyncLock
            End Get
        End Property

        Public Shared ReadOnly Property CurrentUsername As String
            Get
                SyncLock SyncRoot
                    Return _currentUsername
                End SyncLock
            End Get
        End Property

        Public Shared ReadOnly Property CurrentRole As UserRole
            Get
                SyncLock SyncRoot
                    Return _currentRole
                End SyncLock
            End Get
        End Property

        Public Shared ReadOnly Property Permissions As IReadOnlySet(Of String)
            Get
                SyncLock SyncRoot
                    Return _permissions
                End SyncLock
            End Get
        End Property

        Public Shared Sub InitializeSession(
            userId As Integer,
            username As String,
            role As UserRole,
            Optional permissions As IEnumerable(Of String) = Nothing)

            If String.IsNullOrWhiteSpace(username) Then
                Throw New ArgumentException("Username cannot be empty.", NameOf(username))
            End If
            If Not System.Enum.IsDefined(GetType(UserRole), role) Then
                Throw New ArgumentOutOfRangeException(NameOf(role), "Invalid UserRole value.")
            End If

            Dim granted As New HashSet(Of String)(StringComparer.Ordinal)
            If permissions IsNot Nothing Then
                For Each code As String In permissions
                    If Not String.IsNullOrWhiteSpace(code) Then
                        granted.Add(code.Trim())
                    End If
                Next
            End If

            SyncLock SyncRoot
                _currentUserId = userId
                _currentUsername = username.Trim()
                _currentRole = role
                _permissions = granted
                _isAuthenticated = True
            End SyncLock
        End Sub

        Public Shared Function HasPermission(permissionCode As String) As Boolean
            If String.IsNullOrWhiteSpace(permissionCode) Then
                Return False
            End If

            SyncLock SyncRoot
                Return _isAuthenticated AndAlso _permissions.Contains(permissionCode)
            End SyncLock
        End Function

        Public Shared Sub ClearSession()
            SyncLock SyncRoot
                _isAuthenticated = False
                _currentUserId = 0
                _currentUsername = String.Empty
                _currentRole = Nothing
                _permissions = EmptyPermissions
            End SyncLock
        End Sub
    End Class
End Namespace
