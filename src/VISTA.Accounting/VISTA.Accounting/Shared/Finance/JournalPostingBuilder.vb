Option Strict On
Option Explicit On
Option Compare Binary

Namespace Global.VISTA.Shared.Finance
    Public Enum JournalEntryType
        Opening = 1
        Operational = 2
        Adjusting = 3
        Closing = 4
    End Enum

    Public NotInheritable Class JournalPostingLine
        Public ReadOnly Property AccountCode As String
        Public ReadOnly Property Debit As Decimal
        Public ReadOnly Property Credit As Decimal
        Public ReadOnly Property LineMemo As String

        Public Sub New(accountCode As String, debit As Decimal, credit As Decimal, Optional lineMemo As String = Nothing)
            Me.AccountCode = accountCode
            Me.Debit = debit
            Me.Credit = credit
            Me.LineMemo = lineMemo
        End Sub
    End Class

    Public NotInheritable Class JournalPostingDraft
        Public ReadOnly Property EntryType As JournalEntryType
        Public ReadOnly Property SourceApp As String
        Public ReadOnly Property SourceReference As String
        Public ReadOnly Property PeriodId As Integer
        Public ReadOnly Property EntryDateUtc As DateTime
        Public ReadOnly Property Description As String
        Public ReadOnly Property CreatedBy As String
        Public ReadOnly Property Lines As IReadOnlyList(Of JournalPostingLine)
        Public ReadOnly Property TotalDebit As Decimal
        Public ReadOnly Property TotalCredit As Decimal
        Public ReadOnly Property ReversedJournalEntryId As Integer?

        Public Sub New(
            entryType As JournalEntryType,
            sourceApp As String,
            sourceReference As String,
            periodId As Integer,
            entryDateUtc As DateTime,
            description As String,
            createdBy As String,
            lines As IReadOnlyList(Of JournalPostingLine),
            totalDebit As Decimal,
            totalCredit As Decimal,
            Optional reversedJournalEntryId As Integer? = Nothing)

            Me.EntryType = entryType
            Me.SourceApp = sourceApp
            Me.SourceReference = sourceReference
            Me.PeriodId = periodId
            Me.EntryDateUtc = entryDateUtc
            Me.Description = description
            Me.CreatedBy = createdBy
            Me.Lines = lines
            Me.TotalDebit = totalDebit
            Me.TotalCredit = totalCredit
            Me.ReversedJournalEntryId = reversedJournalEntryId
        End Sub
    End Class

    ''' <summary>
    ''' Pure Decimal double-entry journal builder asserting balanced Dr = Cr before persistence.
    ''' </summary>
    Public NotInheritable Class JournalPostingBuilder
        Private ReadOnly _lines As New List(Of JournalPostingLine)()

        Public Function AddDebit(accountCode As String, amount As Decimal, Optional memo As String = Nothing) As JournalPostingBuilder
            Dim code As String = ValidateAccountCode(accountCode)
            Dim rounded As Decimal = Math.Round(amount, 2, MidpointRounding.ToEven)
            If rounded <= 0D Then
                Throw New ArgumentOutOfRangeException(NameOf(amount), "Debit amount must be greater than 0.00.")
            End If
            _lines.Add(New JournalPostingLine(code, rounded, 0D, NormalizeMemo(memo)))
            Return Me
        End Function

        Public Function AddCredit(accountCode As String, amount As Decimal, Optional memo As String = Nothing) As JournalPostingBuilder
            Dim code As String = ValidateAccountCode(accountCode)
            Dim rounded As Decimal = Math.Round(amount, 2, MidpointRounding.ToEven)
            If rounded <= 0D Then
                Throw New ArgumentOutOfRangeException(NameOf(amount), "Credit amount must be greater than 0.00.")
            End If
            _lines.Add(New JournalPostingLine(code, 0D, rounded, NormalizeMemo(memo)))
            Return Me
        End Function

        Public Function Build(
            entryType As JournalEntryType,
            sourceApp As String,
            sourceRef As String,
            periodId As Integer,
            entryDateUtc As DateTime,
            description As String,
            createdBy As String,
            Optional reversedJournalEntryId As Integer? = Nothing) As JournalPostingDraft

            If Not [Enum].IsDefined(GetType(JournalEntryType), entryType) Then
                Throw New ArgumentOutOfRangeException(NameOf(entryType), "Invalid journal entry type.")
            End If
            If String.IsNullOrWhiteSpace(sourceApp) Then
                Throw New ArgumentException("SourceApp is required.", NameOf(sourceApp))
            End If
            If String.IsNullOrWhiteSpace(sourceRef) Then
                Throw New ArgumentException("SourceReference is required.", NameOf(sourceRef))
            End If
            If periodId <= 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(periodId), "PeriodId must be positive.")
            End If
            If String.IsNullOrWhiteSpace(description) Then
                Throw New ArgumentException("Description is required.", NameOf(description))
            End If
            If String.IsNullOrWhiteSpace(createdBy) Then
                Throw New ArgumentException("CreatedBy is required.", NameOf(createdBy))
            End If
            If reversedJournalEntryId.HasValue AndAlso reversedJournalEntryId.Value <= 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(reversedJournalEntryId), "ReversedJournalEntryId must be positive.")
            End If
            If _lines.Count < 2 Then
                Throw New InvalidOperationException("A balanced journal entry requires at least two lines.")
            End If

            Dim totalDebit As Decimal = 0D
            Dim totalCredit As Decimal = 0D
            For Each line As JournalPostingLine In _lines
                totalDebit += line.Debit
                totalCredit += line.Credit
            Next

            If totalDebit <= 0D OrElse totalDebit <> totalCredit Then
                Throw New InvalidOperationException($"Journal entry is unbalanced (Debit={totalDebit:N2}, Credit={totalCredit:N2}).")
            End If

            Dim normalizedUtc As DateTime = If(
                entryDateUtc.Kind = DateTimeKind.Local,
                entryDateUtc.ToUniversalTime(),
                DateTime.SpecifyKind(entryDateUtc, DateTimeKind.Utc))

            Return New JournalPostingDraft(
                entryType,
                sourceApp.Trim(),
                sourceRef.Trim(),
                periodId,
                normalizedUtc,
                description.Trim(),
                createdBy.Trim(),
                _lines.ToArray(),
                totalDebit,
                totalCredit,
                reversedJournalEntryId)
        End Function

        Private Shared Function ValidateAccountCode(accountCode As String) As String
            If String.IsNullOrWhiteSpace(accountCode) Then
                Throw New ArgumentException("AccountCode is required.", NameOf(accountCode))
            End If
            Return accountCode.Trim()
        End Function

        Private Shared Function NormalizeMemo(memo As String) As String
            If String.IsNullOrWhiteSpace(memo) Then
                Return Nothing
            End If
            Dim trimmed As String = memo.Trim()
            Return If(trimmed.Length > 200, trimmed.Substring(0, 200), trimmed)
        End Function
    End Class
End Namespace
