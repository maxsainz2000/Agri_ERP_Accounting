Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Data
Imports VISTA.Shared.Data
Imports Xunit

Namespace SharedTests
    Public Class MySqlReaderExtensionsTests
        <Fact>
        Public Sub ReaderExtensions_ConvertTypesAndHandleDbNullSafely()
            Dim table As New DataTable()
            table.Columns.Add("UtcCol", GetType(DateTime))
            table.Columns.Add("NullUtcCol", GetType(DateTime))
            table.Columns.Add("BoolSByte", GetType(SByte))
            table.Columns.Add("NullBool", GetType(Boolean))
            table.Columns.Add("BigIntDec", GetType(Decimal))
            table.Columns.Add("Int32Col", GetType(Integer))
            table.Columns.Add("RowVer", GetType(ULong))
            table.Columns.Add("MoneyCol", GetType(Decimal))
            table.Columns.Add("TextCol", GetType(String))

            Dim utcValue As New DateTime(2026, 11, 30, 8, 30, 0, DateTimeKind.Unspecified)
            table.Rows.Add(utcValue, DBNull.Value, CType(-1, SByte), DBNull.Value, 42D, 7, 15UL, 1234.56D, DBNull.Value)

            Using reader As DataTableReader = table.CreateDataReader()
                Assert.True(reader.Read())

                Dim dt As DateTime = reader.GetUtcDateTime("UtcCol")
                Assert.Equal(DateTimeKind.Utc, dt.Kind)
                Assert.Equal(2026, dt.Year)
                Assert.Null(reader.GetNullableUtcDateTime("NullUtcCol"))
                Assert.True(reader.GetBooleanSafe("BoolSByte"))
                Assert.False(reader.GetBooleanSafe("NullBool"))
                Assert.Null(reader.GetNullableBoolean("NullBool"))
                Assert.Equal(42L, reader.GetInt64Safe("BigIntDec"))
                Assert.Equal(7, reader.GetInt32Safe("Int32Col"))
                Assert.Equal(15UL, reader.GetUInt64Safe("RowVer"))
                Assert.Equal(1234.56D, reader.GetDecimalSafe("MoneyCol"))
                Assert.Null(reader.GetNullableString("TextCol"))
            End Using
        End Sub

        <Fact>
        Public Sub GetUtcDateTime_WhenDbNull_ThrowsInvalidOperationException()
            Dim table As New DataTable()
            table.Columns.Add("UtcCol", GetType(DateTime))
            table.Rows.Add(DBNull.Value)

            Using reader As DataTableReader = table.CreateDataReader()
                Assert.True(reader.Read())
                Assert.Throws(Of InvalidOperationException)(Sub() reader.GetUtcDateTime("UtcCol"))
            End Using
        End Sub

        <Fact>
        Public Sub ReaderExtensions_CoverAllNumericBooleanStringAndNullableBranches()
            Dim table As New DataTable()
            table.Columns.Add("BoolTrue", GetType(Boolean))
            table.Columns.Add("BoolByte", GetType(Byte))
            table.Columns.Add("BoolInt16", GetType(Short))
            table.Columns.Add("BoolInt32", GetType(Integer))
            table.Columns.Add("BoolInt64", GetType(Long))
            table.Columns.Add("BoolUInt64", GetType(ULong))
            table.Columns.Add("BoolDec", GetType(Decimal))
            table.Columns.Add("BoolStrOne", GetType(String))
            table.Columns.Add("BoolStrTrue", GetType(String))
            table.Columns.Add("BoolStrZero", GetType(String))
            table.Columns.Add("BoolStrFalse", GetType(String))
            table.Columns.Add("LocalDt", GetType(DateTime))
            table.Columns.Add("DtoCol", GetType(DateTimeOffset))
            table.Columns.Add("NullUInt64", GetType(ULong))
            table.Columns.Add("NonNullText", GetType(String))
            table.Columns.Add("NullInt32", GetType(Integer))
            table.Columns.Add("NullInt64", GetType(Long))
            table.Columns.Add("NullDec", GetType(Decimal))

            Dim localDt As New DateTime(2026, 11, 30, 16, 0, 0, DateTimeKind.Local)
            Dim dto As New DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.Zero)
            table.Rows.Add(True, CByte(1), CShort(1), 1, 1L, 1UL, 1D, "1", "true", "0", "false", localDt, dto, DBNull.Value, "hello", DBNull.Value, DBNull.Value, DBNull.Value)

            Using reader As DataTableReader = table.CreateDataReader()
                Assert.True(reader.Read())
                Assert.True(reader.GetBooleanSafe("BoolTrue"))
                Assert.True(reader.GetBooleanSafe("BoolByte"))
                Assert.True(reader.GetBooleanSafe("BoolInt16"))
                Assert.True(reader.GetBooleanSafe("BoolInt32"))
                Assert.True(reader.GetBooleanSafe("BoolInt64"))
                Assert.True(reader.GetBooleanSafe("BoolUInt64"))
                Assert.True(reader.GetBooleanSafe("BoolDec"))
                Assert.True(reader.GetBooleanSafe("BoolStrOne"))
                Assert.True(reader.GetBooleanSafe("BoolStrTrue"))
                Assert.False(reader.GetBooleanSafe("BoolStrZero"))
                Assert.False(reader.GetBooleanSafe("BoolStrFalse"))
                Assert.Equal(DateTimeKind.Utc, reader.GetUtcDateTime("LocalDt").Kind)
                Assert.Equal(DateTimeKind.Utc, reader.GetUtcDateTime("DtoCol").Kind)
                Assert.Equal(0UL, reader.GetUInt64Safe("NullUInt64"))
                Assert.Equal("hello", reader.GetNullableString("NonNullText"))
                Assert.Null(reader.GetNullableInt32("NullInt32"))
                Assert.Null(reader.GetNullableInt64("NullInt64"))
                Assert.Null(reader.GetNullableDecimal("NullDec"))
            End Using
        End Sub
    End Class
End Namespace
