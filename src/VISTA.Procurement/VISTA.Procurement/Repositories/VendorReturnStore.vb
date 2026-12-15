Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.Procurement.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums

Namespace Repositories
    Public NotInheritable Class VendorReturnStore
        Implements IVendorReturnStore

        Private ReadOnly _connectionFactory As DbConnectionFactory

        Public Sub New(connectionFactory As DbConnectionFactory)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
        End Sub

        Public Async Function GetReturnableReceiptLinesAsync(
            poId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReturnableReceiptLineDto)) Implements IVendorReturnStore.GetReturnableReceiptLinesAsync

            Dim results As New List(Of ReturnableReceiptLineDto)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT gr.Id AS GoodsReceiptId, gr.ReceiptNumber, po.Id AS PurchaseOrderId, po.OrderNumber, " &
                        "po.VendorId, COALESCE(v.Name, '') AS VendorName, " &
                        "grl.Id AS GoodsReceiptLineId, b.Id AS StockBatchId, grl.ProductId, grl.ProductName, " &
                        "grl.QuantityReceived, COALESCE(ret.PriorReturned, 0) AS PriorReturnedQuantity, " &
                        "b.QuantityRemaining AS BatchQuantityRemaining, b.RemainingGlCost AS BatchRemainingGlCost, " &
                        "grl.UnitCost AS GrossUnitCost, b.UnitCost AS ExVatUnitCost, grl.VatClassification " &
                        "FROM Pur_GoodsReceipts gr " &
                        "INNER JOIN Pur_PurchaseOrders po ON po.Id = gr.PurchaseOrderId " &
                        "LEFT JOIN Pur_Vendors v ON v.Id = po.VendorId " &
                        "INNER JOIN Pur_GoodsReceiptLines grl ON grl.GoodsReceiptId = gr.Id " &
                        "INNER JOIN Inv_StockBatches b ON b.SourcePurchaseOrderId = po.Id AND b.ProductId = grl.ProductId " &
                        "LEFT JOIN (" &
                        "    SELECT GoodsReceiptLineId, SUM(QuantityReturned) AS PriorReturned " &
                        "    FROM Pur_VendorReturnLines " &
                        "    GROUP BY GoodsReceiptLineId" &
                        ") ret ON ret.GoodsReceiptLineId = grl.Id " &
                        "WHERE po.Id = @poId AND po.IsDeleted = 0 AND grl.QuantityReceived > 0 " &
                        "ORDER BY gr.Id ASC, grl.Id ASC, b.Id ASC;"
                    cmd.Parameters.AddWithValue("@poId", poId)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(New ReturnableReceiptLineDto() With {
                                .GoodsReceiptId = reader.GetInt32Safe("GoodsReceiptId"),
                                .ReceiptNumber = If(reader.GetNullableString("ReceiptNumber"), String.Empty),
                                .PurchaseOrderId = reader.GetInt32Safe("PurchaseOrderId"),
                                .OrderNumber = If(reader.GetNullableString("OrderNumber"), String.Empty),
                                .VendorId = reader.GetInt32Safe("VendorId"),
                                .VendorName = If(reader.GetNullableString("VendorName"), String.Empty),
                                .GoodsReceiptLineId = reader.GetInt32Safe("GoodsReceiptLineId"),
                                .StockBatchId = reader.GetInt32Safe("StockBatchId"),
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                .QuantityReceived = reader.GetInt32Safe("QuantityReceived"),
                                .PriorReturnedQuantity = reader.GetInt32Safe("PriorReturnedQuantity"),
                                .BatchQuantityRemaining = reader.GetInt32Safe("BatchQuantityRemaining"),
                                .BatchRemainingGlCost = reader.GetDecimalSafe("BatchRemainingGlCost"),
                                .GrossUnitCost = reader.GetDecimalSafe("GrossUnitCost"),
                                .ExVatUnitCost = reader.GetDecimalSafe("ExVatUnitCost"),
                                .VatClassification = CType(reader.GetInt32Safe("VatClassification"), VatTreatment)
                            })
                        End While
                    End Using
                End Using
            End Using
            Return results
        End Function

        Public Async Function GetVendorReturnsAsync(
            Optional vendorId As Integer? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VendorReturn)) Implements IVendorReturnStore.GetVendorReturnsAsync

            Dim results As New List(Of VendorReturn)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim whereSql As String = If(vendorId.HasValue, "WHERE vr.VendorId = @vendorId ", String.Empty)
                    cmd.CommandText =
                        "SELECT vr.Id, vr.ReturnNumber, vr.GoodsReceiptId, vr.PurchaseOrderId, " &
                        "COALESCE(po.OrderNumber, '') AS OrderNumber, COALESCE(gr.ReceiptNumber, '') AS ReceiptNumber, " &
                        "vr.VendorId, COALESCE(v.Name, '') AS VendorName, vr.ReturnDate, vr.Reason, vr.Notes, " &
                        "vr.SettlementMode, vr.SupplierCreditMemoRef, vr.TotalGrossAmount, vr.TotalExVatAmount, " &
                        "vr.TotalVatAmount, vr.AuthorizedBy, vr.CreatedBy, vr.CreatedAt, vr.ModifiedBy, vr.ModifiedAt, vr.RowVersion " &
                        "FROM Pur_VendorReturns vr " &
                        "LEFT JOIN Pur_PurchaseOrders po ON po.Id = vr.PurchaseOrderId " &
                        "LEFT JOIN Pur_GoodsReceipts gr ON gr.Id = vr.GoodsReceiptId " &
                        "LEFT JOIN Pur_Vendors v ON v.Id = vr.VendorId " &
                        whereSql &
                        "ORDER BY vr.ReturnDate DESC, vr.Id DESC;"
                    If vendorId.HasValue Then
                        cmd.Parameters.AddWithValue("@vendorId", vendorId.Value)
                    End If
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(MapHeader(reader))
                        End While
                    End Using
                End Using
            End Using
            Return results
        End Function

        Public Async Function GetVendorReturnByIdAsync(
            returnId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of VendorReturn) Implements IVendorReturnStore.GetVendorReturnByIdAsync

            Dim header As VendorReturn = Nothing
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT vr.Id, vr.ReturnNumber, vr.GoodsReceiptId, vr.PurchaseOrderId, " &
                        "COALESCE(po.OrderNumber, '') AS OrderNumber, COALESCE(gr.ReceiptNumber, '') AS ReceiptNumber, " &
                        "vr.VendorId, COALESCE(v.Name, '') AS VendorName, vr.ReturnDate, vr.Reason, vr.Notes, " &
                        "vr.SettlementMode, vr.SupplierCreditMemoRef, vr.TotalGrossAmount, vr.TotalExVatAmount, " &
                        "vr.TotalVatAmount, vr.AuthorizedBy, vr.CreatedBy, vr.CreatedAt, vr.ModifiedBy, vr.ModifiedAt, vr.RowVersion " &
                        "FROM Pur_VendorReturns vr " &
                        "LEFT JOIN Pur_PurchaseOrders po ON po.Id = vr.PurchaseOrderId " &
                        "LEFT JOIN Pur_GoodsReceipts gr ON gr.Id = vr.GoodsReceiptId " &
                        "LEFT JOIN Pur_Vendors v ON v.Id = vr.VendorId " &
                        "WHERE vr.Id = @id LIMIT 1;"
                    cmd.Parameters.AddWithValue("@id", returnId)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            header = MapHeader(reader)
                        End If
                    End Using
                End Using

                If header Is Nothing Then Return Nothing

                Using lineCmd As MySqlCommand = conn.CreateCommand()
                    lineCmd.CommandText =
                        "SELECT Id, VendorReturnId, GoodsReceiptLineId, StockBatchId, ProductId, ProductName, " &
                        "QuantityReturned, GrossUnitCost, ExVatUnitCost, VatClassification, GrossLineTotal, " &
                        "VatableSalesReversal, VatAmountReversal, GlInventoryCostReversal, CreatedBy, CreatedAt " &
                        "FROM Pur_VendorReturnLines WHERE VendorReturnId = @vrId ORDER BY Id ASC;"
                    lineCmd.Parameters.AddWithValue("@vrId", header.Id)
                    Using reader As MySqlDataReader = Await lineCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            header.Lines.Add(New VendorReturnLine() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .VendorReturnId = reader.GetInt32Safe("VendorReturnId"),
                                .GoodsReceiptLineId = reader.GetInt32Safe("GoodsReceiptLineId"),
                                .StockBatchId = reader.GetInt32Safe("StockBatchId"),
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                .QuantityReturned = reader.GetInt32Safe("QuantityReturned"),
                                .GrossUnitCost = reader.GetDecimalSafe("GrossUnitCost"),
                                .ExVatUnitCost = reader.GetDecimalSafe("ExVatUnitCost"),
                                .VatClassification = CType(reader.GetInt32Safe("VatClassification"), VatTreatment),
                                .GrossLineTotal = reader.GetDecimalSafe("GrossLineTotal"),
                                .VatableSalesReversal = reader.GetDecimalSafe("VatableSalesReversal"),
                                .VatAmountReversal = reader.GetDecimalSafe("VatAmountReversal"),
                                .GlInventoryCostReversal = reader.GetDecimalSafe("GlInventoryCostReversal"),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt")
                            })
                        End While
                    End Using
                End Using
            End Using
            Return header
        End Function

        Public Async Function GetGoodsReceiptHeaderShareAsync(
            tx As IPurchasingTransaction,
            goodsReceiptId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of GoodsReceipt) Implements IVendorReturnStore.GetGoodsReceiptHeaderShareAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Dim gr As GoodsReceipt = Nothing
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT Id, PurchaseOrderId, ReceiptNumber, ReceivedDate, ReceivedBy, SupplierInvoiceNumber, SupplierDeliveryReceiptNumber, Notes, CreatedBy, CreatedAt " &
                    "FROM Pur_GoodsReceipts WHERE Id = @id LIMIT 1 LOCK IN SHARE MODE;"
                cmd.Parameters.AddWithValue("@id", goodsReceiptId)
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        gr = New GoodsReceipt() With {
                            .Id = reader.GetInt32Safe("Id"),
                            .PurchaseOrderId = reader.GetInt32Safe("PurchaseOrderId"),
                            .ReceiptNumber = If(reader.GetNullableString("ReceiptNumber"), String.Empty),
                            .ReceivedDate = reader.GetUtcDateTime("ReceivedDate"),
                            .ReceivedBy = reader.GetNullableString("ReceivedBy"),
                            .SupplierInvoiceNumber = reader.GetNullableString("SupplierInvoiceNumber"),
                            .SupplierDeliveryReceiptNumber = reader.GetNullableString("SupplierDeliveryReceiptNumber"),
                            .Notes = reader.GetNullableString("Notes"),
                            .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                            .CreatedAt = reader.GetUtcDateTime("CreatedAt")
                        }
                    End If
                End Using
            End Using

            If gr Is Nothing Then Return Nothing

            Using lineCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                lineCmd.Transaction = mysqlTx.Transaction
                lineCmd.CommandText =
                    "SELECT Id, GoodsReceiptId, ProductId, ProductName, QuantityOrdered, QuantityReceived, UnitCost, ExpiryDate, SupplierLotNumber, " &
                    "HasDiscrepancy, DiscrepancyNotes, VatClassification, VatableSales, VatAmount, CreatedBy, CreatedAt " &
                    "FROM Pur_GoodsReceiptLines WHERE GoodsReceiptId = @grId ORDER BY Id ASC LOCK IN SHARE MODE;"
                lineCmd.Parameters.AddWithValue("@grId", gr.Id)
                Using reader As MySqlDataReader = Await lineCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        gr.Lines.Add(New GoodsReceiptLine() With {
                            .Id = reader.GetInt32Safe("Id"),
                            .GoodsReceiptId = reader.GetInt32Safe("GoodsReceiptId"),
                            .ProductId = reader.GetInt32Safe("ProductId"),
                            .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                            .QuantityOrdered = reader.GetInt32Safe("QuantityOrdered"),
                            .QuantityReceived = reader.GetInt32Safe("QuantityReceived"),
                            .UnitCost = reader.GetDecimalSafe("UnitCost"),
                            .ExpiryDate = reader.GetNullableUtcDateTime("ExpiryDate"),
                            .SupplierLotNumber = reader.GetNullableString("SupplierLotNumber"),
                            .HasDiscrepancy = reader.GetBooleanSafe("HasDiscrepancy"),
                            .DiscrepancyNotes = reader.GetNullableString("DiscrepancyNotes"),
                            .VatClassification = CType(reader.GetInt32Safe("VatClassification"), VatTreatment),
                            .VatableSales = reader.GetDecimalSafe("VatableSales"),
                            .VatAmount = reader.GetDecimalSafe("VatAmount"),
                            .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                            .CreatedAt = reader.GetUtcDateTime("CreatedAt")
                        })
                    End While
                End Using
            End Using
            Return gr
        End Function

        Public Async Function GetAccountsPayableForUpdateByPoAsync(
            tx As IPurchasingTransaction,
            poId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of AccountsPayableEntry) Implements IVendorReturnStore.GetAccountsPayableForUpdateByPoAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT Id, PurchaseOrderId, VendorId, InvoiceNumber, InvoiceDate, DueDate, " &
                    "TotalAmount, AmountPaid, CreditApplied, Balance, IsPaid, Notes, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                    "FROM Pur_AccountsPayable WHERE PurchaseOrderId = @poId LIMIT 1 FOR UPDATE;"
                cmd.Parameters.AddWithValue("@poId", poId)
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        Return New AccountsPayableEntry() With {
                            .Id = reader.GetInt32Safe("Id"),
                            .PurchaseOrderId = reader.GetInt32Safe("PurchaseOrderId"),
                            .VendorId = reader.GetInt32Safe("VendorId"),
                            .InvoiceNumber = reader.GetNullableString("InvoiceNumber"),
                            .InvoiceDate = reader.GetUtcDateTime("InvoiceDate"),
                            .DueDate = reader.GetUtcDateTime("DueDate"),
                            .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                            .AmountPaid = reader.GetDecimalSafe("AmountPaid"),
                            .CreditApplied = reader.GetDecimalSafe("CreditApplied"),
                            .Balance = reader.GetDecimalSafe("Balance"),
                            .IsPaid = reader.GetBooleanSafe("IsPaid"),
                            .Notes = reader.GetNullableString("Notes"),
                            .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                            .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                            .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                            .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                            .RowVersion = reader.GetUInt64Safe("RowVersion")
                        }
                    End If
                End Using
            End Using
            Return Nothing
        End Function

        Public Async Function GetStockBatchesForUpdateAsync(
            tx As IPurchasingTransaction,
            sortedBatchIds As IReadOnlyList(Of Integer),
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, (Id As Integer, ProductId As Integer, QuantityRemaining As Integer, RemainingGlCost As Decimal, RowVersion As ULong))) Implements IVendorReturnStore.GetStockBatchesForUpdateAsync

            Dim result As New Dictionary(Of Integer, (Id As Integer, ProductId As Integer, QuantityRemaining As Integer, RemainingGlCost As Decimal, RowVersion As ULong))()
            If sortedBatchIds Is Nothing OrElse sortedBatchIds.Count = 0 Then Return result

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                Dim pNames As New List(Of String)(sortedBatchIds.Count)
                For i As Integer = 0 To sortedBatchIds.Count - 1
                    Dim pn As String = $"@b{i}"
                    pNames.Add(pn)
                    cmd.Parameters.AddWithValue(pn, sortedBatchIds(i))
                Next
                cmd.CommandText =
                    "SELECT Id, ProductId, QuantityRemaining, RemainingGlCost, RowVersion " &
                    $"FROM Inv_StockBatches WHERE Id IN ({String.Join(", ", pNames)}) " &
                    "ORDER BY ProductId ASC, Id ASC FOR UPDATE;"
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        Dim id As Integer = reader.GetInt32Safe("Id")
                        result(id) = (
                            id,
                            reader.GetInt32Safe("ProductId"),
                            reader.GetInt32Safe("QuantityRemaining"),
                            reader.GetDecimalSafe("RemainingGlCost"),
                            reader.GetUInt64Safe("RowVersion")
                        )
                    End While
                End Using
            End Using
            Return result
        End Function

        Public Async Function GetPriorReturnedByReceiptLineIdsAsync(
            tx As IPurchasingTransaction,
            sortedReceiptLineIds As IReadOnlyList(Of Integer),
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IVendorReturnStore.GetPriorReturnedByReceiptLineIdsAsync

            Dim result As New Dictionary(Of Integer, Integer)()
            If sortedReceiptLineIds Is Nothing OrElse sortedReceiptLineIds.Count = 0 Then Return result

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                Dim pNames As New List(Of String)(sortedReceiptLineIds.Count)
                For i As Integer = 0 To sortedReceiptLineIds.Count - 1
                    Dim pn As String = $"@grl{i}"
                    pNames.Add(pn)
                    cmd.Parameters.AddWithValue(pn, sortedReceiptLineIds(i))
                Next
                cmd.CommandText =
                    "SELECT GoodsReceiptLineId, CAST(COALESCE(SUM(QuantityReturned), 0) AS SIGNED) AS PriorReturned " &
                    $"FROM Pur_VendorReturnLines WHERE GoodsReceiptLineId IN ({String.Join(", ", pNames)}) " &
                    "GROUP BY GoodsReceiptLineId LOCK IN SHARE MODE;"
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        result(reader.GetInt32Safe("GoodsReceiptLineId")) = reader.GetInt32Safe("PriorReturned")
                    End While
                End Using
            End Using
            Return result
        End Function

        Public Async Function DeductStockBatchAsync(
            tx As IPurchasingTransaction,
            batchId As Integer,
            newQuantityRemaining As Integer,
            newRemainingGlCost As Decimal,
            expectedRowVersion As ULong,
            modifiedBy As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorReturnStore.DeductStockBatchAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Inv_StockBatches " &
                    "SET QuantityRemaining = @newQty, RemainingGlCost = @newGl, " &
                    "ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv AND QuantityRemaining >= @newQty;"
                cmd.Parameters.AddWithValue("@newQty", newQuantityRemaining)
                cmd.Parameters.AddWithValue("@newGl", newRemainingGlCost)
                cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                cmd.Parameters.AddWithValue("@modAt", utcNow)
                cmd.Parameters.AddWithValue("@id", batchId)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function InsertVendorReturnWithLinesAsync(
            tx As IPurchasingTransaction,
            header As VendorReturn,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorReturnStore.InsertVendorReturnWithLinesAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Dim vrId As Integer
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Pur_VendorReturns " &
                    "(ReturnNumber, GoodsReceiptId, PurchaseOrderId, VendorId, ReturnDate, Reason, Notes, " &
                    "SettlementMode, SupplierCreditMemoRef, TotalGrossAmount, TotalExVatAmount, TotalVatAmount, " &
                    "AuthorizedBy, CreatedBy, CreatedAt, RowVersion) " &
                    "VALUES (@retNo, @grId, @poId, @vendorId, @retDate, @reason, @notes, " &
                    "@mode, @memoRef, @totGross, @totExVat, @totVat, @authBy, @createdBy, @createdAt, 1); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@retNo", header.ReturnNumber)
                cmd.Parameters.AddWithValue("@grId", header.GoodsReceiptId)
                cmd.Parameters.AddWithValue("@poId", header.PurchaseOrderId)
                cmd.Parameters.AddWithValue("@vendorId", header.VendorId)
                cmd.Parameters.AddWithValue("@retDate", header.ReturnDate)
                cmd.Parameters.AddWithValue("@reason", header.Reason)
                cmd.Parameters.AddWithValue("@notes", If(String.IsNullOrWhiteSpace(header.Notes), DirectCast(DBNull.Value, Object), header.Notes))
                cmd.Parameters.AddWithValue("@mode", header.SettlementMode)
                cmd.Parameters.AddWithValue("@memoRef", If(String.IsNullOrWhiteSpace(header.SupplierCreditMemoRef), DirectCast(DBNull.Value, Object), header.SupplierCreditMemoRef))
                cmd.Parameters.AddWithValue("@totGross", header.TotalGrossAmount)
                cmd.Parameters.AddWithValue("@totExVat", header.TotalExVatAmount)
                cmd.Parameters.AddWithValue("@totVat", header.TotalVatAmount)
                cmd.Parameters.AddWithValue("@authBy", header.AuthorizedBy)
                cmd.Parameters.AddWithValue("@createdBy", header.CreatedBy)
                cmd.Parameters.AddWithValue("@createdAt", header.CreatedAt)
                vrId = Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using

            For Each line As VendorReturnLine In header.Lines
                Using lineCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    lineCmd.Transaction = mysqlTx.Transaction
                    lineCmd.CommandText =
                        "INSERT INTO Pur_VendorReturnLines " &
                        "(VendorReturnId, GoodsReceiptLineId, StockBatchId, ProductId, ProductName, QuantityReturned, " &
                        "GrossUnitCost, ExVatUnitCost, VatClassification, GrossLineTotal, VatableSalesReversal, " &
                        "VatAmountReversal, GlInventoryCostReversal, CreatedBy, CreatedAt) " &
                        "VALUES (@vrId, @grlId, @batchId, @pid, @pname, @qty, @grossCost, @exCost, @vatClass, " &
                        "@grossTot, @vatSalesRev, @vatAmtRev, @glRev, @createdBy, @createdAt);"
                    lineCmd.Parameters.AddWithValue("@vrId", vrId)
                    lineCmd.Parameters.AddWithValue("@grlId", line.GoodsReceiptLineId)
                    lineCmd.Parameters.AddWithValue("@batchId", line.StockBatchId)
                    lineCmd.Parameters.AddWithValue("@pid", line.ProductId)
                    lineCmd.Parameters.AddWithValue("@pname", line.ProductName)
                    lineCmd.Parameters.AddWithValue("@qty", line.QuantityReturned)
                    lineCmd.Parameters.AddWithValue("@grossCost", line.GrossUnitCost)
                    lineCmd.Parameters.AddWithValue("@exCost", line.ExVatUnitCost)
                    lineCmd.Parameters.AddWithValue("@vatClass", CInt(line.VatClassification))
                    lineCmd.Parameters.AddWithValue("@grossTot", line.GrossLineTotal)
                    lineCmd.Parameters.AddWithValue("@vatSalesRev", line.VatableSalesReversal)
                    lineCmd.Parameters.AddWithValue("@vatAmtRev", line.VatAmountReversal)
                    lineCmd.Parameters.AddWithValue("@glRev", line.GlInventoryCostReversal)
                    lineCmd.Parameters.AddWithValue("@createdBy", line.CreatedBy)
                    lineCmd.Parameters.AddWithValue("@createdAt", line.CreatedAt)
                    Await lineCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Next

            Return vrId
        End Function

        Public Async Function ApplyApCreditAsync(
            tx As IPurchasingTransaction,
            apId As Integer,
            creditAmount As Decimal,
            expectedRowVersion As ULong,
            modifiedBy As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorReturnStore.ApplyApCreditAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_AccountsPayable " &
                    "SET CreditApplied = CreditApplied + @amt, " &
                    "Balance = Balance - @amt, " &
                    "IsPaid = CASE WHEN (Balance - @amt) <= 0.0000 THEN 1 ELSE 0 END, " &
                    "ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv AND Balance >= @amt;"
                cmd.Parameters.AddWithValue("@amt", creditAmount)
                cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                cmd.Parameters.AddWithValue("@modAt", utcNow)
                cmd.Parameters.AddWithValue("@id", apId)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function UpdateSupplierCreditMemoRefAsync(
            tx As IPurchasingTransaction,
            returnId As Integer,
            expectedRowVersion As ULong,
            creditMemoRef As String,
            notes As String,
            modifiedBy As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorReturnStore.UpdateSupplierCreditMemoRefAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_VendorReturns " &
                    "SET SupplierCreditMemoRef = @memoRef, Notes = @notes, " &
                    "ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv;"
                cmd.Parameters.AddWithValue("@memoRef", If(String.IsNullOrWhiteSpace(creditMemoRef), DirectCast(DBNull.Value, Object), creditMemoRef))
                cmd.Parameters.AddWithValue("@notes", If(String.IsNullOrWhiteSpace(notes), DirectCast(DBNull.Value, Object), notes))
                cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                cmd.Parameters.AddWithValue("@modAt", utcNow)
                cmd.Parameters.AddWithValue("@id", returnId)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Function MapHeader(reader As MySqlDataReader) As VendorReturn
            Return New VendorReturn() With {
                .Id = reader.GetInt32Safe("Id"),
                .ReturnNumber = If(reader.GetNullableString("ReturnNumber"), String.Empty),
                .GoodsReceiptId = reader.GetInt32Safe("GoodsReceiptId"),
                .PurchaseOrderId = reader.GetInt32Safe("PurchaseOrderId"),
                .OrderNumber = If(reader.GetNullableString("OrderNumber"), String.Empty),
                .ReceiptNumber = If(reader.GetNullableString("ReceiptNumber"), String.Empty),
                .VendorId = reader.GetInt32Safe("VendorId"),
                .VendorName = If(reader.GetNullableString("VendorName"), String.Empty),
                .ReturnDate = reader.GetUtcDateTime("ReturnDate"),
                .Reason = If(reader.GetNullableString("Reason"), String.Empty),
                .Notes = reader.GetNullableString("Notes"),
                .SettlementMode = If(reader.GetNullableString("SettlementMode"), String.Empty),
                .SupplierCreditMemoRef = reader.GetNullableString("SupplierCreditMemoRef"),
                .TotalGrossAmount = reader.GetDecimalSafe("TotalGrossAmount"),
                .TotalExVatAmount = reader.GetDecimalSafe("TotalExVatAmount"),
                .TotalVatAmount = reader.GetDecimalSafe("TotalVatAmount"),
                .AuthorizedBy = If(reader.GetNullableString("AuthorizedBy"), String.Empty),
                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                .RowVersion = reader.GetUInt64Safe("RowVersion")
            }
        End Function

        Private Shared Function UnwrapTransaction(tx As IPurchasingTransaction) As MySqlPurchasingTransaction
            Dim mysqlTx = TryCast(tx, MySqlPurchasingTransaction)
            If mysqlTx Is Nothing Then
                Throw New ArgumentException("Transaction must be a MySqlPurchasingTransaction.", NameOf(tx))
            End If
            Return mysqlTx
        End Function
    End Class
End Namespace
