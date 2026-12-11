Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports Xunit

Namespace SharedTests
    Public Class SessionWriteGuardTests
        Implements IDisposable

        Public Sub New()
            SessionContext.ClearSession()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
        End Sub

        <Fact>
        Public Sub AssertCanWrite_Unauthenticated_ThrowsUnauthorizedWriteException()
            Assert.False(SessionContext.IsAuthenticated)
            Assert.Throws(Of UnauthorizedWriteException)(Sub() SessionWriteGuard.AssertCanWrite(UserRole.Manager))
            Assert.Throws(Of UnauthorizedWriteException)(Sub() SessionWriteGuard.AssertHasPermission(PermissionCodes.PUR_VIEW))
        End Sub

        <Fact>
        Public Sub AssertCanWrite_OwnerRole_AlwaysThrowsEvenIfListed()
            SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.PUR_VIEW, PermissionCodes.ACC_OWNER_DASHBOARD})
            Assert.True(SessionContext.IsAuthenticated)
            Assert.Equal(2, SessionContext.CurrentUserId)
            Assert.Equal("owner", SessionContext.CurrentUsername)
            Assert.Equal(UserRole.Owner, SessionContext.CurrentRole)
            Assert.True(SessionContext.HasPermission(PermissionCodes.PUR_VIEW))
            Assert.False(SessionContext.HasPermission("  "))
            Assert.Equal(2, SessionContext.Permissions.Count)

            Assert.Throws(Of UnauthorizedWriteException)(Sub() SessionWriteGuard.AssertCanWrite(UserRole.Owner, UserRole.Manager))
            Assert.Throws(Of UnauthorizedWriteException)(Sub() SessionWriteGuard.AssertHasPermission(PermissionCodes.PUR_VIEW))
        End Sub

        <Fact>
        Public Sub AssertCanWriteWithPermission_AuthorizedClerk_PassesWhenRoleAndPermissionMatch()
            SessionContext.InitializeSession(4, "p_clerk", UserRole.ProcurementClerk, {PermissionCodes.PUR_GOODS_RECEIVE})
            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_GOODS_RECEIVE, UserRole.ProcurementClerk, UserRole.Manager)

            Assert.Throws(Of UnauthorizedWriteException)(Sub() SessionWriteGuard.AssertCanWrite(UserRole.Manager))
            Assert.Throws(Of UnauthorizedWriteException)(Sub() SessionWriteGuard.AssertCanWrite())
            Assert.Throws(Of UnauthorizedWriteException)(Sub() SessionWriteGuard.AssertHasPermission(PermissionCodes.PUR_AP_PAY))
            Assert.Throws(Of ArgumentException)(Sub() SessionWriteGuard.AssertHasPermission(" "))
        End Sub

        <Fact>
        Public Sub InitializeSession_InvalidArguments_Throw()
            Assert.Throws(Of ArgumentException)(Sub() SessionContext.InitializeSession(1, " ", UserRole.Manager))
            Assert.Throws(Of ArgumentOutOfRangeException)(Sub() SessionContext.InitializeSession(1, "u", CType(999, UserRole)))
        End Sub

        <Fact>
        Public Sub PermissionCodes_ContainsExact34CanonicalCodes()
            Assert.Equal(34, PermissionCodes.AllCodes.Count)
            Assert.Equal(34, New HashSet(Of String)(PermissionCodes.AllCodes, StringComparer.Ordinal).Count)
        End Sub
    End Class
End Namespace
