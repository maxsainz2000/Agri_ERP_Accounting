Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.PointOfSale.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums

Namespace Repositories
    Public NotInheritable Class PosReceiptAndVatStore
        Implements IPosReceiptAndVatStore

        Private ReadOnly _connectionFactory As DbConnectionFactory

        Public Sub New(connectionFactory As DbConnectionFactory)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
        End Sub

        Public Async Function GetVatConfigurationAsync(
            Optional tx As IPosTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of VatConfiguration) Implements IPosReceiptAndVatStore.GetVatConfigurationAsync

            If tx Is Nothing Then
                Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Return Await ReadVatConfigAsync(conn, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
                End Using
            End If

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Return Await ReadVatConfigAsync(mysqlTx.Connection, mysqlTx.Transaction, lockMode, ct).ConfigureAwait(False)
        End Function

        Private Shared Async Function ReadVatConfigAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            lockMode As RowLockMode,
            ct As CancellationToken) As Task(Of VatConfiguration)

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "SELECT Id, IsVatRegistered, VatRate, NonVatPercentageTaxRate, EffectiveFrom, BusinessTIN, BusinessName, BusinessAddress, " &
                    "CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                    $"FROM Pos_VatConfiguration WHERE Id = 1 LIMIT 1{PosStoreSqlHelper.LockClause(lockMode)};"

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Not Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        Throw New InvalidOperationException("Singleton Pos_VatConfiguration (Id = 1) is missing.")
                    End If

                    Return New VatConfiguration() With {
                        .Id = reader.GetInt32Safe("Id"),
                        .IsVatRegistered = reader.GetBooleanSafe("IsVatRegistered"),
                        .VatRate = reader.GetDecimalSafe("VatRate"),
                        .NonVatPercentageTaxRate = reader.GetDecimalSafe("NonVatPercentageTaxRate"),
                        .EffectiveFrom = reader.GetUtcDateTime("EffectiveFrom"),
                        .BusinessTIN = reader.GetNullableString("BusinessTIN"),
                        .BusinessName = If(reader.GetNullableString("BusinessName"), String.Empty),
                        .BusinessAddress = reader.GetNullableString("BusinessAddress"),
                        .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                        .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                        .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                        .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                        .RowVersion = reader.GetUInt64Safe("RowVersion")
                    }
                End Using
            End Using
        End Function

        Public Async Function UpdateVatConfigurationAsync(
            tx As IPosTransaction,
            expectedRowVersion As ULong,
            request As UpdateVatSettingsRequest,
            effectiveFromUtc As DateTime,
            user As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.UpdateVatConfigurationAsync

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Dim normalizedTin As String = If(String.IsNullOrWhiteSpace(request.BusinessTIN), Nothing, request.BusinessTIN.Trim())

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pos_VatConfiguration " &
                    "SET IsVatRegistered = @isVat, VatRate = @vatRate, NonVatPercentageTaxRate = @pctRate, " &
                    "EffectiveFrom = @effFrom, BusinessTIN = @tin, BusinessName = @bizName, BusinessAddress = @bizAddr, " &
                    "ModifiedBy = @user, ModifiedAt = @now, RowVersion = RowVersion + 1 " &
                    "WHERE Id = 1 AND RowVersion = @rv;"
                cmd.Parameters.AddWithValue("@isVat", If(request.IsVatRegistered, 1, 0))
                cmd.Parameters.AddWithValue("@vatRate", request.VatRate)
                cmd.Parameters.AddWithValue("@pctRate", request.NonVatPercentageTaxRate)
                cmd.Parameters.AddWithValue("@effFrom", PosDateNormalization.EnsureUtc(effectiveFromUtc, NameOf(effectiveFromUtc)))
                cmd.Parameters.AddWithValue("@tin", PosStoreSqlHelper.ToDbValue(normalizedTin))
                cmd.Parameters.AddWithValue("@bizName", request.BusinessName)
                cmd.Parameters.AddWithValue("@bizAddr", PosStoreSqlHelper.ToDbValue(request.BusinessAddress))
                cmd.Parameters.AddWithValue("@user", user)
                cmd.Parameters.AddWithValue("@now", PosDateNormalization.EnsureUtc(utcNow, NameOf(utcNow)))
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function LockReceiptSequenceHeadAsync(
            tx As IPosTransaction,
            Optional ct As CancellationToken = Nothing) As Task(Of ReceiptSequenceHead) Implements IPosReceiptAndVatStore.LockReceiptSequenceHeadAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT FiscalYear, NextValue, LastIntegrityHash, RowVersion " &
                    "FROM Pos_ReceiptSequence WHERE Id = 1 FOR UPDATE;"
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Not Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        Throw New InvalidOperationException("Singleton Pos_ReceiptSequence (Id = 1) is missing.")
                    End If

                    Return New ReceiptSequenceHead() With {
                        .FiscalYear = reader.GetInt32Safe("FiscalYear"),
                        .NextValue = reader.GetInt32Safe("NextValue"),
                        .LastIntegrityHash = If(reader.GetNullableString("LastIntegrityHash"), String.Empty),
                        .RowVersion = reader.GetUInt64Safe("RowVersion")
                    }
                End Using
            End Using
        End Function

        Public Async Function UpdateReceiptSequenceHeadAsync(
            tx As IPosTransaction,
            newFiscalYear As Integer,
            nextValueAfterIssue As Integer,
            newHash As String,
            expectedRowVersion As ULong,
            user As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.UpdateReceiptSequenceHeadAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pos_ReceiptSequence " &
                    "SET FiscalYear = @fy, NextValue = @nextVal, LastIntegrityHash = @hash, " &
                    "ModifiedBy = @user, ModifiedAt = @now, RowVersion = RowVersion + 1 " &
                    "WHERE Id = 1 AND RowVersion = @rv;"
                cmd.Parameters.AddWithValue("@fy", newFiscalYear)
                cmd.Parameters.AddWithValue("@nextVal", nextValueAfterIssue)
                cmd.Parameters.AddWithValue("@hash", newHash)
                cmd.Parameters.AddWithValue("@user", user)
                cmd.Parameters.AddWithValue("@now", PosDateNormalization.EnsureUtc(utcNow, NameOf(utcNow)))
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function InsertOfficialReceiptAsync(
            tx As IPosTransaction,
            receipt As OfficialReceipt,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.InsertOfficialReceiptAsync

            If receipt Is Nothing Then Throw New ArgumentNullException(NameOf(receipt))
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)

            Try
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Pos_OfficialReceipts " &
                        "(TransactionId, ReceiptNumber, BusinessName, BusinessAddress, BusinessTIN, IssueDate, TotalAmount, VatAmount, IsVatRegistered, IntegrityHash, CreatedBy, CreatedAt) " &
                        "VALUES (@txId, @orNum, @bizName, @bizAddr, @tin, @issueDate, @total, @vat, @isVat, @hash, @createdBy, @createdAt); " &
                        "SELECT LAST_INSERT_ID();"
                    cmd.Parameters.AddWithValue("@txId", receipt.TransactionId)
                    cmd.Parameters.AddWithValue("@orNum", receipt.ReceiptNumber)
                    cmd.Parameters.AddWithValue("@bizName", receipt.BusinessName)
                    cmd.Parameters.AddWithValue("@bizAddr", PosStoreSqlHelper.ToDbValue(receipt.BusinessAddress))
                    cmd.Parameters.AddWithValue("@tin", PosStoreSqlHelper.ToDbValue(receipt.BusinessTIN))
                    cmd.Parameters.AddWithValue("@issueDate", PosDateNormalization.EnsureUtc(receipt.IssueDate, NameOf(receipt.IssueDate)))
                    cmd.Parameters.AddWithValue("@total", receipt.TotalAmount)
                    cmd.Parameters.AddWithValue("@vat", receipt.VatAmount)
                    cmd.Parameters.AddWithValue("@isVat", If(receipt.IsVatRegistered, 1, 0))
                    cmd.Parameters.AddWithValue("@hash", receipt.IntegrityHash)
                    cmd.Parameters.AddWithValue("@createdBy", receipt.CreatedBy)
                    cmd.Parameters.AddWithValue("@createdAt", PosDateNormalization.EnsureUtc(receipt.CreatedAt, NameOf(receipt.CreatedAt)))
                    Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
                End Using
            Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex) OrElse DatabaseConstraintHelper.IsForeignKeyViolation(ex) OrElse DatabaseConstraintHelper.IsSignal45000(ex)
                Throw PosStoreSqlHelper.TranslateConstraintException(ex)
            End Try
        End Function

        Public Async Function InsertReceiptIntegrityAsync(
            tx As IPosTransaction,
            integrity As ReceiptIntegrity,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.InsertReceiptIntegrityAsync

            If integrity Is Nothing Then Throw New ArgumentNullException(NameOf(integrity))
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)

            Try
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Pos_ReceiptIntegrity " &
                        "(ReceiptId, IntegrityHash, PreviousHash, RetentionExpiresAt, CanonicalPayload, CreatedBy, CreatedAt) " &
                        "VALUES (@rid, @hash, @prevHash, @retExp, @payload, @createdBy, @createdAt); " &
                        "SELECT LAST_INSERT_ID();"
                    cmd.Parameters.AddWithValue("@rid", integrity.ReceiptId)
                    cmd.Parameters.AddWithValue("@hash", integrity.IntegrityHash)
                    cmd.Parameters.AddWithValue("@prevHash", integrity.PreviousHash)
                    cmd.Parameters.AddWithValue("@retExp", PosDateNormalization.EnsureUtc(integrity.RetentionExpiresAt, NameOf(integrity.RetentionExpiresAt)))
                    cmd.Parameters.AddWithValue("@payload", integrity.CanonicalPayload)
                    cmd.Parameters.AddWithValue("@createdBy", integrity.CreatedBy)
                    cmd.Parameters.AddWithValue("@createdAt", PosDateNormalization.EnsureUtc(integrity.CreatedAt, NameOf(integrity.CreatedAt)))
                    Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
                End Using
            Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex) OrElse DatabaseConstraintHelper.IsForeignKeyViolation(ex) OrElse DatabaseConstraintHelper.IsSignal45000(ex)
                Throw PosStoreSqlHelper.TranslateConstraintException(ex)
            End Try
        End Function

        Public Async Function GetReceiptIntegrityBundleAsync(
            receiptId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of (Receipt As OfficialReceipt, Transaction As SalesTransaction, Integrity As ReceiptIntegrity)) Implements IPosReceiptAndVatStore.GetReceiptIntegrityBundleAsync

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Dim receipt As OfficialReceipt = Nothing
                Using rCmd As MySqlCommand = conn.CreateCommand()
                    rCmd.CommandText =
                        "SELECT Id, TransactionId, ReceiptNumber, BusinessName, BusinessAddress, BusinessTIN, IssueDate, " &
                        "TotalAmount, VatAmount, IsVatRegistered, IntegrityHash, CreatedBy, CreatedAt " &
                        "FROM Pos_OfficialReceipts WHERE Id = @rid LIMIT 1;"
                    rCmd.Parameters.AddWithValue("@rid", receiptId)
                    Using reader As MySqlDataReader = Await rCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            receipt = New OfficialReceipt() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .TransactionId = reader.GetInt32Safe("TransactionId"),
                                .ReceiptNumber = If(reader.GetNullableString("ReceiptNumber"), String.Empty),
                                .BusinessName = If(reader.GetNullableString("BusinessName"), String.Empty),
                                .BusinessAddress = reader.GetNullableString("BusinessAddress"),
                                .BusinessTIN = reader.GetNullableString("BusinessTIN"),
                                .IssueDate = reader.GetUtcDateTime("IssueDate"),
                                .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                                .VatAmount = reader.GetDecimalSafe("VatAmount"),
                                .IsVatRegistered = reader.GetBooleanSafe("IsVatRegistered"),
                                .IntegrityHash = If(reader.GetNullableString("IntegrityHash"), String.Empty),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt")
                            }
                        End If
                    End Using
                End Using

                If receipt Is Nothing Then
                    Return (Nothing, Nothing, Nothing)
                End If

                Dim txRecord As SalesTransaction = Nothing
                Using tCmd As MySqlCommand = conn.CreateCommand()
                    tCmd.CommandText =
                        "SELECT Id, TransactionNumber, TerminalId, TransactionDate, CustomerName, PaymentMethod, SubTotal, DiscountAmount, " &
                        "VatAmount, TotalAmount, AmountTendered, ChangeAmount, VatableSales, VatExemptSales, ZeroRatedSales, " &
                        "VatRateSnapshot, IsVatRegisteredSnapshot, IsVoided, VoidReason, CreditAccountId, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                        "FROM Pos_SalesTransactions WHERE Id = @txId LIMIT 1;"
                    tCmd.Parameters.AddWithValue("@txId", receipt.TransactionId)
                    Using reader As MySqlDataReader = Await tCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            txRecord = New SalesTransaction() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .TransactionNumber = If(reader.GetNullableString("TransactionNumber"), String.Empty),
                                .TerminalId = If(reader.GetNullableString("TerminalId"), String.Empty),
                                .TransactionDate = reader.GetUtcDateTime("TransactionDate"),
                                .CustomerName = reader.GetNullableString("CustomerName"),
                                .PaymentMethod = CType(reader.GetInt32Safe("PaymentMethod"), PaymentMethod),
                                .SubTotal = reader.GetDecimalSafe("SubTotal"),
                                .DiscountAmount = reader.GetDecimalSafe("DiscountAmount"),
                                .VatAmount = reader.GetDecimalSafe("VatAmount"),
                                .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                                .AmountTendered = reader.GetDecimalSafe("AmountTendered"),
                                .ChangeAmount = reader.GetDecimalSafe("ChangeAmount"),
                                .VatableSales = reader.GetDecimalSafe("VatableSales"),
                                .VatExemptSales = reader.GetDecimalSafe("VatExemptSales"),
                                .ZeroRatedSales = reader.GetDecimalSafe("ZeroRatedSales"),
                                .VatRateSnapshot = reader.GetDecimalSafe("VatRateSnapshot"),
                                .IsVatRegisteredSnapshot = reader.GetBooleanSafe("IsVatRegisteredSnapshot"),
                                .IsVoided = reader.GetBooleanSafe("IsVoided"),
                                .VoidReason = reader.GetNullableString("VoidReason"),
                                .CreditAccountId = reader.GetNullableInt32("CreditAccountId"),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                                .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                                .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                                .RowVersion = reader.GetUInt64Safe("RowVersion")
                            }
                        End If
                    End Using
                End Using

                If txRecord IsNot Nothing Then
                    Dim lines As New List(Of SalesTransactionLine)()
                    Using lCmd As MySqlCommand = conn.CreateCommand()
                        lCmd.CommandText =
                            "SELECT Id, TransactionId, ProductId, ProductName, Quantity, UnitPrice, DiscountAmount, LineTotal, " &
                            "Treatment, VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, CreatedBy, CreatedAt " &
                            "FROM Pos_SalesTransactionLines WHERE TransactionId = @txId ORDER BY Id ASC;"
                        lCmd.Parameters.AddWithValue("@txId", txRecord.Id)
                        Using reader As MySqlDataReader = Await lCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                            While Await reader.ReadAsync(ct).ConfigureAwait(False)
                                lines.Add(New SalesTransactionLine() With {
                                    .Id = reader.GetInt32Safe("Id"),
                                    .TransactionId = reader.GetInt32Safe("TransactionId"),
                                    .ProductId = reader.GetInt32Safe("ProductId"),
                                    .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                    .Quantity = reader.GetInt32Safe("Quantity"),
                                    .UnitPrice = reader.GetDecimalSafe("UnitPrice"),
                                    .DiscountAmount = reader.GetDecimalSafe("DiscountAmount"),
                                    .LineTotal = reader.GetDecimalSafe("LineTotal"),
                                    .Treatment = CType(reader.GetInt32Safe("Treatment"), VatTreatment),
                                    .VatableAmount = reader.GetDecimalSafe("VatableAmount"),
                                    .VatExemptAmount = reader.GetDecimalSafe("VatExemptAmount"),
                                    .ZeroRatedAmount = reader.GetDecimalSafe("ZeroRatedAmount"),
                                    .OutputVat = reader.GetDecimalSafe("OutputVat"),
                                    .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                    .CreatedAt = reader.GetUtcDateTime("CreatedAt")
                                })
                            End While
                        End Using
                    End Using
                    txRecord.Lines = lines
                End If

                Dim integrity As ReceiptIntegrity = Nothing
                Using iCmd As MySqlCommand = conn.CreateCommand()
                    iCmd.CommandText =
                        "SELECT Id, ReceiptId, IntegrityHash, PreviousHash, RetentionExpiresAt, CanonicalPayload, CreatedBy, CreatedAt " &
                        "FROM Pos_ReceiptIntegrity WHERE ReceiptId = @rid LIMIT 1;"
                    iCmd.Parameters.AddWithValue("@rid", receiptId)
                    Using reader As MySqlDataReader = Await iCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            integrity = New ReceiptIntegrity() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .ReceiptId = reader.GetInt32Safe("ReceiptId"),
                                .IntegrityHash = If(reader.GetNullableString("IntegrityHash"), String.Empty),
                                .PreviousHash = If(reader.GetNullableString("PreviousHash"), String.Empty),
                                .RetentionExpiresAt = reader.GetUtcDateTime("RetentionExpiresAt"),
                                .CanonicalPayload = If(reader.GetNullableString("CanonicalPayload"), String.Empty),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt")
                            }
                        End If
                    End Using
                End Using

                Return (receipt, txRecord, integrity)
            End Using
        End Function

        Public Async Function InsertTamperAuditLogAutocommitAsync(
            entry As TamperAuditInsertDto,
            Optional ct As CancellationToken = Nothing) As Task Implements IPosReceiptAndVatStore.InsertTamperAuditLogAutocommitAsync

            If entry Is Nothing Then Throw New ArgumentNullException(NameOf(entry))

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "INSERT INTO Acc_TamperAuditLog " &
                        "(DetectedAt, ReceiptId, ReceiptNumber, TamperKind, DetectedByService, ExpectedValue, ActualValue, AdditionalContextJson, SourceApp, MachineName, OperatingUser, CreatedAt, CreatedBy) " &
                        "VALUES (@detAt, @rid, @rNum, @kind, @svc, @exp, @act, @ctx, @src, @machine, @opUser, @createdAt, @createdBy);"
                    cmd.Parameters.AddWithValue("@detAt", PosDateNormalization.EnsureUtc(entry.DetectedAt, NameOf(entry.DetectedAt)))
                    cmd.Parameters.AddWithValue("@rid", entry.ReceiptId)
                    cmd.Parameters.AddWithValue("@rNum", entry.ReceiptNumber)
                    cmd.Parameters.AddWithValue("@kind", entry.TamperKind)
                    cmd.Parameters.AddWithValue("@svc", entry.DetectedByService)
                    cmd.Parameters.AddWithValue("@exp", PosStoreSqlHelper.ToDbValue(entry.ExpectedValue))
                    cmd.Parameters.AddWithValue("@act", PosStoreSqlHelper.ToDbValue(entry.ActualValue))
                    cmd.Parameters.AddWithValue("@ctx", PosStoreSqlHelper.ToDbValue(entry.AdditionalContextJson))
                    cmd.Parameters.AddWithValue("@src", entry.SourceApp)
                    cmd.Parameters.AddWithValue("@machine", entry.MachineName)
                    cmd.Parameters.AddWithValue("@opUser", entry.OperatingUser)
                    cmd.Parameters.AddWithValue("@createdAt", PosDateNormalization.EnsureUtc(entry.CreatedAt, NameOf(entry.CreatedAt)))
                    cmd.Parameters.AddWithValue("@createdBy", entry.CreatedBy)
                    Try
                        Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                    Catch ex As MySqlException When PosStoreSqlHelper.IsTranslatableConstraintException(ex)
                        Throw PosStoreSqlHelper.TranslateConstraintException(ex)
                    End Try
                End Using
            End Using
        End Function
    End Class
End Namespace
