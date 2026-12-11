Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Security
Imports Xunit

Namespace SharedTests
    Public Class Argon2PasswordHasherTests
        <Fact>
        Public Sub HashAndVerify_ValidPassword_SucceedsAndUsesDistinctSalts()
            Dim hash1 As String = Argon2PasswordHasher.HashPassword("Vista2026!")
            Dim hash2 As String = Argon2PasswordHasher.HashPassword("Vista2026!")

            Assert.StartsWith("$argon2id$v=19$m=19456,t=2,p=1$", hash1, StringComparison.Ordinal)
            Assert.NotEqual(hash1, hash2)
            Assert.True(Argon2PasswordHasher.VerifyPassword("Vista2026!", hash1))
            Assert.True(Argon2PasswordHasher.VerifyPassword("Vista2026!", hash2))
            Assert.False(Argon2PasswordHasher.VerifyPassword("WrongPass!", hash1))
        End Sub

        <Theory>
        <InlineData(Nothing)>
        <InlineData("")>
        <InlineData("not-a-phc-hash")>
        <InlineData("$bcrypt$v=19$m=19456,t=2,p=1$AAAA$BBBB")>
        <InlineData("$argon2id$v=19$m=0,t=2,p=1$AAAA$BBBB")>
        <InlineData("$argon2id$v=19$m=19456,t=2$AAAA$BBBB")>
        <InlineData("$argon2id$v=19$m=19456,t=2,x=1$AAAA$BBBB")>
        <InlineData("$argon2id$v=19$m=19456,t=2,p=1$*$BBBB")>
        <InlineData("$argon2id$v=19$m=19456,t=2,p=1$AAAA$A")>
        Public Sub VerifyPassword_MalformedOrEmptyInputs_ReturnsFalse(badHash As String)
            Assert.False(Argon2PasswordHasher.VerifyPassword("Vista2026!", badHash))
        End Sub

        <Fact>
        Public Sub HashPassword_EmptyPlaintext_ThrowsArgumentException()
            Assert.Throws(Of ArgumentException)(
                Sub()
                    Dim unused = Argon2PasswordHasher.HashPassword("")
                End Sub)
        End Sub

        <Fact>
        Public Sub ValidatePasswordPolicy_EnforcesLengthAndDistinctness()
            Assert.False(Argon2PasswordHasher.ValidatePasswordPolicy("   ").IsValid)
            Assert.False(Argon2PasswordHasher.ValidatePasswordPolicy("short7").IsValid)
            Assert.False(Argon2PasswordHasher.ValidatePasswordPolicy("Vista2026!", "Vista2026!").IsValid)
            Assert.True(Argon2PasswordHasher.ValidatePasswordPolicy("NewVista2026!", "Vista2026!").IsValid)
        End Sub
    End Class
End Namespace
