Option Strict On
Option Explicit On
Option Compare Binary

Imports MySqlConnector
Imports VISTA.Shared.Data
Imports Xunit

Namespace SharedTests
    Public Class DatabaseConstraintHelperTests
        <Fact>
        Public Sub ConstraintPredicates_IdentifySqlStateAndErrorCodes()
            Assert.True(DatabaseConstraintHelper.IsSignal45000("45000"))
            Assert.False(DatabaseConstraintHelper.IsSignal45000("23000"))

            Assert.True(DatabaseConstraintHelper.IsDuplicateKey(1062))
            Assert.False(DatabaseConstraintHelper.IsDuplicateKey(1146))

            Assert.True(DatabaseConstraintHelper.IsForeignKeyViolation(1451))
            Assert.True(DatabaseConstraintHelper.IsForeignKeyViolation(1452))
            Assert.False(DatabaseConstraintHelper.IsForeignKeyViolation(1062))

            Assert.True(DatabaseConstraintHelper.IsMissingTable(1146))
            Assert.True(DatabaseConstraintHelper.IsAccessDenied(1142))
            Assert.True(DatabaseConstraintHelper.IsAccessDenied(1143))

            Assert.False(DatabaseConstraintHelper.IsSignal45000(CType(Nothing, MySqlException)))
            Assert.False(DatabaseConstraintHelper.IsDuplicateKey(CType(Nothing, MySqlException)))
            Assert.False(DatabaseConstraintHelper.IsForeignKeyViolation(CType(Nothing, MySqlException)))
            Assert.False(DatabaseConstraintHelper.IsMissingTable(CType(Nothing, MySqlException)))
            Assert.False(DatabaseConstraintHelper.IsAccessDenied(CType(Nothing, MySqlException)))
        End Sub

        <Fact>
        Public Sub TranslateErrorMessage_ReturnsClearMessagesForAllKnownErrors()
            Assert.Contains("BIR-official-receipt-immutable", DatabaseConstraintHelper.TranslateErrorMessage(1644, "45000", "BIR-official-receipt-immutable"))
            Assert.Contains("immutability", DatabaseConstraintHelper.TranslateErrorMessage(1644, "45000", Nothing))
            Assert.Contains("unique identifier", DatabaseConstraintHelper.TranslateErrorMessage(1062, "23000"))
            Assert.Contains("referenced", DatabaseConstraintHelper.TranslateErrorMessage(1451, "23000"))
            Assert.Contains("schema objects are missing", DatabaseConstraintHelper.TranslateErrorMessage(1146, "42S02"))
            Assert.Contains("permission denied", DatabaseConstraintHelper.TranslateErrorMessage(1142, "42000"))
            Assert.Contains("temporarily busy", DatabaseConstraintHelper.TranslateErrorMessage(1213, "40001"))
            Assert.Contains("Unexpected database error", DatabaseConstraintHelper.TranslateErrorMessage(9999, "HY000", Nothing))
            Assert.Equal("raw error", DatabaseConstraintHelper.TranslateErrorMessage(9999, "HY000", "raw error"))
            Assert.Throws(Of ArgumentNullException)(Sub() DatabaseConstraintHelper.TranslateErrorMessage(CType(Nothing, MySqlException)))
        End Sub
    End Class
End Namespace
