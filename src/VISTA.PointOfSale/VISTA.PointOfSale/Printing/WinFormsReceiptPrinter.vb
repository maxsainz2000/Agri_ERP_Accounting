Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Drawing.Printing
Imports VISTA.PointOfSale.Domain

Namespace Printing
    ''' <summary>
    ''' Renders ReceiptPrintModel via WinForms PrintDocument (40-column thermal layout).
    ''' </summary>
    Public NotInheritable Class WinFormsReceiptPrinter
        Public Sub Print(model As ReceiptPrintModel, Optional printerName As String = Nothing)
            If model Is Nothing Then Throw New ArgumentNullException(NameOf(model))

            Dim allLines As New List(Of String)()
            allLines.AddRange(model.HeaderLines)
            allLines.AddRange(model.ItemLines)
            allLines.AddRange(model.TotalsBlock)
            allLines.AddRange(model.VatDisclosureBlock)
            allLines.AddRange(model.FooterLines)

            Dim lineIndex As Integer = 0
            Using doc As New PrintDocument()
                doc.DocumentName = $"VISTA Receipt {model.ReceiptNumber}"
                doc.DefaultPageSettings.Margins = New Margins(25, 25, 25, 25)
                If Not String.IsNullOrWhiteSpace(printerName) Then
                    doc.PrinterSettings.PrinterName = printerName.Trim()
                End If

                AddHandler doc.PrintPage,
                    Sub(sender As Object, e As PrintPageEventArgs)
                        Using font As Font = CreateReceiptFont()
                            Dim lineHeight As Single = font.GetHeight(e.Graphics) + 2.0F
                            Dim y As Single = CSng(e.MarginBounds.Top)
                            Dim maxBottom As Single = CSng(e.MarginBounds.Bottom)

                            While lineIndex < allLines.Count AndAlso (y + lineHeight) <= maxBottom
                                e.Graphics.DrawString(allLines(lineIndex), font, Brushes.Black, CSng(e.MarginBounds.Left), y)
                                y += lineHeight
                                lineIndex += 1
                            End While

                            e.HasMorePages = (lineIndex < allLines.Count)
                        End Using
                    End Sub

                doc.Print()
            End Using
        End Sub

        Private Shared Function CreateReceiptFont() As Font
            Dim f As New Font("Consolas", 8.5F, FontStyle.Regular, GraphicsUnit.Point)
            If Not String.Equals(f.Name, "Consolas", StringComparison.OrdinalIgnoreCase) Then
                f.Dispose()
                Return New Font("Courier New", 8.5F, FontStyle.Regular, GraphicsUnit.Point)
            End If

            Return f
        End Function
    End Class
End Namespace
