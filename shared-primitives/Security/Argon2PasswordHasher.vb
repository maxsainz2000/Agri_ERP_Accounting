Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Security.Cryptography
Imports System.Text
Imports Konscious.Security.Cryptography

Namespace Global.VISTA.Shared.Security
    ''' <summary>
    ''' Argon2id password hasher (19,456 KiB, t=2, p=1, 16-byte salt, 32-byte hash) with PHC encoding.
    ''' </summary>
    Public NotInheritable Class Argon2PasswordHasher
        Public Const MemorySizeKiB As Integer = 19456
        Public Const Iterations As Integer = 2
        Public Const DegreeOfParallelism As Integer = 1
        Public Const SaltLength As Integer = 16
        Public Const HashLength As Integer = 32
        Public Const MinPasswordLength As Integer = 8

        Private Sub New()
        End Sub

        Public Shared Function HashPassword(plaintext As String) As String
            If String.IsNullOrEmpty(plaintext) Then
                Throw New ArgumentException("Password cannot be null or empty.", NameOf(plaintext))
            End If

            Dim salt As Byte() = RandomNumberGenerator.GetBytes(SaltLength)
            Dim hash As Byte() = ComputeHash(plaintext, salt, MemorySizeKiB, Iterations, DegreeOfParallelism, HashLength)
            Dim saltB64 As String = Convert.ToBase64String(salt).TrimEnd("="c)
            Dim hashB64 As String = Convert.ToBase64String(hash).TrimEnd("="c)
            Return $"$argon2id$v=19$m={MemorySizeKiB},t={Iterations},p={DegreeOfParallelism}${saltB64}${hashB64}"
        End Function

        Public Shared Function VerifyPassword(plaintext As String, encodedHash As String) As Boolean
            If String.IsNullOrEmpty(plaintext) OrElse String.IsNullOrWhiteSpace(encodedHash) Then
                Return False
            End If

            Dim parts As String() = encodedHash.Split("$"c)
            ' Expected: ["", "argon2id", "v=19", "m=...,t=...,p=...", "<salt>", "<hash>"]
            If parts.Length <> 6 Then
                Return False
            End If
            If Not String.Equals(parts(1), "argon2id", StringComparison.Ordinal) Then
                Return False
            End If

            Dim memoryKiB As Integer = 0
            Dim iterationsCount As Integer = 0
            Dim parallelism As Integer = 0
            If Not TryParseParams(parts(3), memoryKiB, iterationsCount, parallelism) Then
                Return False
            End If

            Dim salt As Byte() = Nothing
            Dim expectedHash As Byte() = Nothing
            If Not TryFromBase64Unpadded(parts(4), salt) OrElse Not TryFromBase64Unpadded(parts(5), expectedHash) Then
                Return False
            End If
            If salt.Length < 8 OrElse expectedHash.Length < 16 Then
                Return False
            End If

            Dim actualHash As Byte() = ComputeHash(plaintext, salt, memoryKiB, iterationsCount, parallelism, expectedHash.Length)
            Return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash)
        End Function

        Public Shared Function ValidatePasswordPolicy(newPassword As String, Optional currentPassword As String = Nothing) As (IsValid As Boolean, ErrorMessage As String)
            If String.IsNullOrWhiteSpace(newPassword) Then
                Return (False, "Password cannot be empty or whitespace.")
            End If

            If newPassword.Length < MinPasswordLength Then
                Return (False, $"Password must be at least {MinPasswordLength} characters long.")
            End If

            If Not String.IsNullOrEmpty(currentPassword) AndAlso String.Equals(newPassword, currentPassword, StringComparison.Ordinal) Then
                Return (False, "New password must be different from your current password.")
            End If

            Return (True, String.Empty)
        End Function

        Private Shared Function ComputeHash(
            plaintext As String,
            salt As Byte(),
            memoryKiB As Integer,
            iterationsCount As Integer,
            parallelism As Integer,
            outputLength As Integer) As Byte()

            Using hasher As New Argon2id(Encoding.UTF8.GetBytes(plaintext))
                hasher.Salt = salt
                hasher.MemorySize = memoryKiB
                hasher.Iterations = iterationsCount
                hasher.DegreeOfParallelism = parallelism
                Return hasher.GetBytes(outputLength)
            End Using
        End Function

        Private Shared Function TryParseParams(paramSegment As String, ByRef memoryKiB As Integer, ByRef iterationsCount As Integer, ByRef parallelism As Integer) As Boolean
            Dim tokens As String() = paramSegment.Split(","c)
            If tokens.Length <> 3 Then
                Return False
            End If

            For Each token As String In tokens
                Dim kv As String() = token.Split("="c)
                If kv.Length <> 2 Then Return False
                Dim val As Integer
                If Not Integer.TryParse(kv(1), NumberStyles.Integer, CultureInfo.InvariantCulture, val) OrElse val <= 0 Then
                    Return False
                End If

                Select Case kv(0)
                    Case "m"
                        memoryKiB = val
                    Case "t"
                        iterationsCount = val
                    Case "p"
                        parallelism = val
                    Case Else
                        Return False
                End Select
            Next

            Return memoryKiB > 0 AndAlso iterationsCount > 0 AndAlso parallelism > 0
        End Function

        Private Shared Function TryFromBase64Unpadded(value As String, ByRef bytes As Byte()) As Boolean
            If String.IsNullOrWhiteSpace(value) Then
                Return False
            End If

            Dim remainder As Integer = value.Length Mod 4
            Dim padded As String = value
            If remainder = 2 Then
                padded = value & "=="
            ElseIf remainder = 3 Then
                padded = value & "="
            ElseIf remainder = 1 Then
                Return False
            End If

            Try
                bytes = Convert.FromBase64String(padded)
                Return True
            Catch ex As FormatException
                bytes = Nothing
                Return False
            End Try
        End Function
    End Class
End Namespace
