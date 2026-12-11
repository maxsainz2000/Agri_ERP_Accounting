Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Data.Common
Imports System.Globalization
Imports System.Runtime.CompilerServices

Namespace Global.VISTA.Shared.Data
    ''' <summary>
    ''' DBNull-safe and Option-Strict-safe DbDataReader extensions for MariaDB / MySqlConnector.
    ''' </summary>
    Public Module MySqlReaderExtensions
        <Extension()>
        Public Function GetUtcDateTime(reader As DbDataReader, columnName As String) As DateTime
            Dim result As DateTime? = GetNullableUtcDateTime(reader, columnName)
            If Not result.HasValue Then
                Throw New InvalidOperationException($"Column '{columnName}' was unexpectedly NULL.")
            End If

            Return result.Value
        End Function

        <Extension()>
        Public Function GetNullableUtcDateTime(reader As DbDataReader, columnName As String) As DateTime?
            If reader Is Nothing Then Throw New ArgumentNullException(NameOf(reader))
            Dim ordinal As Integer = reader.GetOrdinal(columnName)
            If reader.IsDBNull(ordinal) Then
                Return Nothing
            End If

            Dim raw As Object = reader.GetValue(ordinal)
            If TypeOf raw Is DateTime Then
                Dim dt As DateTime = DirectCast(raw, DateTime)
                If dt.Kind = DateTimeKind.Local Then
                    Return dt.ToUniversalTime()
                End If
                Return DateTime.SpecifyKind(dt, DateTimeKind.Utc)
            End If

            If TypeOf raw Is DateTimeOffset Then
                Return DirectCast(raw, DateTimeOffset).UtcDateTime
            End If

            Dim parsed As DateTime = Convert.ToDateTime(raw, CultureInfo.InvariantCulture)
            Return DateTime.SpecifyKind(parsed, DateTimeKind.Utc)
        End Function

        <Extension()>
        Public Function GetBooleanSafe(reader As DbDataReader, columnName As String) As Boolean
            Dim result As Boolean? = GetNullableBoolean(reader, columnName)
            Return If(result.HasValue, result.Value, False)
        End Function

        <Extension()>
        Public Function GetNullableBoolean(reader As DbDataReader, columnName As String) As Boolean?
            If reader Is Nothing Then Throw New ArgumentNullException(NameOf(reader))
            Dim ordinal As Integer = reader.GetOrdinal(columnName)
            If reader.IsDBNull(ordinal) Then
                Return Nothing
            End If

            Dim raw As Object = reader.GetValue(ordinal)
            If TypeOf raw Is Boolean Then
                Return DirectCast(raw, Boolean)
            End If
            If TypeOf raw Is SByte Then
                Return DirectCast(raw, SByte) <> 0
            End If
            If TypeOf raw Is Byte Then
                Return DirectCast(raw, Byte) <> 0
            End If
            If TypeOf raw Is Short Then
                Return DirectCast(raw, Short) <> 0
            End If
            If TypeOf raw Is Integer Then
                Return DirectCast(raw, Integer) <> 0
            End If
            If TypeOf raw Is Long Then
                Return DirectCast(raw, Long) <> 0L
            End If
            If TypeOf raw Is ULong Then
                Return DirectCast(raw, ULong) <> 0UL
            End If
            If TypeOf raw Is Decimal Then
                Return DirectCast(raw, Decimal) <> 0D
            End If

            Dim text As String = Convert.ToString(raw, CultureInfo.InvariantCulture)
            If String.Equals(text, "1", StringComparison.Ordinal) OrElse String.Equals(text, "true", StringComparison.OrdinalIgnoreCase) Then
                Return True
            End If
            If String.Equals(text, "0", StringComparison.Ordinal) OrElse String.Equals(text, "false", StringComparison.OrdinalIgnoreCase) Then
                Return False
            End If

            Return Convert.ToBoolean(raw, CultureInfo.InvariantCulture)
        End Function

        <Extension()>
        Public Function GetInt64Safe(reader As DbDataReader, columnName As String) As Long
            Dim result As Long? = GetNullableInt64(reader, columnName)
            Return If(result.HasValue, result.Value, 0L)
        End Function

        <Extension()>
        Public Function GetNullableInt64(reader As DbDataReader, columnName As String) As Long?
            If reader Is Nothing Then Throw New ArgumentNullException(NameOf(reader))
            Dim ordinal As Integer = reader.GetOrdinal(columnName)
            If reader.IsDBNull(ordinal) Then
                Return Nothing
            End If

            Return Convert.ToInt64(reader.GetValue(ordinal), CultureInfo.InvariantCulture)
        End Function

        <Extension()>
        Public Function GetInt32Safe(reader As DbDataReader, columnName As String) As Integer
            Dim result As Integer? = GetNullableInt32(reader, columnName)
            Return If(result.HasValue, result.Value, 0)
        End Function

        <Extension()>
        Public Function GetNullableInt32(reader As DbDataReader, columnName As String) As Integer?
            If reader Is Nothing Then Throw New ArgumentNullException(NameOf(reader))
            Dim ordinal As Integer = reader.GetOrdinal(columnName)
            If reader.IsDBNull(ordinal) Then
                Return Nothing
            End If

            Return Convert.ToInt32(reader.GetValue(ordinal), CultureInfo.InvariantCulture)
        End Function

        <Extension()>
        Public Function GetUInt64Safe(reader As DbDataReader, columnName As String) As ULong
            If reader Is Nothing Then Throw New ArgumentNullException(NameOf(reader))
            Dim ordinal As Integer = reader.GetOrdinal(columnName)
            If reader.IsDBNull(ordinal) Then
                Return 0UL
            End If

            Return Convert.ToUInt64(reader.GetValue(ordinal), CultureInfo.InvariantCulture)
        End Function

        <Extension()>
        Public Function GetDecimalSafe(reader As DbDataReader, columnName As String) As Decimal
            Dim result As Decimal? = GetNullableDecimal(reader, columnName)
            Return If(result.HasValue, result.Value, 0D)
        End Function

        <Extension()>
        Public Function GetNullableDecimal(reader As DbDataReader, columnName As String) As Decimal?
            If reader Is Nothing Then Throw New ArgumentNullException(NameOf(reader))
            Dim ordinal As Integer = reader.GetOrdinal(columnName)
            If reader.IsDBNull(ordinal) Then
                Return Nothing
            End If

            Return Convert.ToDecimal(reader.GetValue(ordinal), CultureInfo.InvariantCulture)
        End Function

        <Extension()>
        Public Function GetNullableString(reader As DbDataReader, columnName As String) As String
            If reader Is Nothing Then Throw New ArgumentNullException(NameOf(reader))
            Dim ordinal As Integer = reader.GetOrdinal(columnName)
            If reader.IsDBNull(ordinal) Then
                Return Nothing
            End If

            Return Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture)
        End Function
    End Module
End Namespace
