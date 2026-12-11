Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.UI

Public Class AlertConfigDialog
    Private ReadOnly _catalogService As ProductCatalogService
    Private ReadOnly _productId As Integer
    Private _config As StockAlertConfig

    Public Sub New(catalogService As ProductCatalogService, config As StockAlertConfig)
        InitializeComponent()
        If config Is Nothing Then Throw New ArgumentNullException(NameOf(config))
        _catalogService = catalogService
        _productId = config.ProductId
        _config = config

        BackColor = UiThemePalette.Surface
        Font = UiThemePalette.BodyFont
        tlpRoot.BackColor = UiThemePalette.Surface
        flpButtons.BackColor = UiThemePalette.Surface

        lblHeading.Font = UiThemePalette.SectionHeaderFont
        lblHeading.ForeColor = UiThemePalette.Primary
        lblProduct.Font = UiThemePalette.BodyFont
        lblProduct.ForeColor = UiThemePalette.Muted
        lblMinThresholdVal.Font = UiThemePalette.BodyFont
        lblMinThresholdVal.ForeColor = UiThemePalette.Text
        lblError.Font = UiThemePalette.BodyFont
        lblError.ForeColor = UiThemePalette.DangerText

        VistaControlStyling.StylePrimaryButton(btnSave, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)

        BindConfig(config)
    End Sub

    Private Sub BindConfig(cfg As StockAlertConfig)
        _config = cfg
        lblProduct.Text = cfg.ProductName
        lblMinThresholdVal.Text = $"{cfg.ProductMinimumThreshold} (edited in Product Editor)"
        nudExpiryDays.Value = Math.Max(1, Math.Min(365, cfg.ExpiryAlertDays))
        chkAlertEnabled.Checked = cfg.IsAlertEnabled
    End Sub

    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        lblError.Visible = False
        If _catalogService Is Nothing Then
            DialogResult = DialogResult.Cancel
            Close()
            Return
        End If

        btnSave.Enabled = False
        Dim conflictEx As ConcurrencyConflictException = Nothing
        Try
            Dim expectedRv As ULong? = If(_config.RowVersion > 0UL, CType(_config.RowVersion, ULong?), CType(Nothing, ULong?))
            Await _catalogService.SaveAlertConfigAsync(New SaveAlertConfigRequest() With {
                .ProductId = _productId,
                .ExpiryAlertDays = CInt(nudExpiryDays.Value),
                .IsAlertEnabled = chkAlertEnabled.Checked,
                .ExpectedConfigRowVersion = expectedRv
            })

            DialogResult = DialogResult.OK
            Close()
        Catch ex As ConcurrencyConflictException
            conflictEx = ex
        Catch ex As Exception
            lblError.Text = ex.Message
            lblError.Visible = True
        Finally
            btnSave.Enabled = True
        End Try

        If conflictEx IsNot Nothing Then
            If InventoryShellHelper.ShowConcurrencyConflict(Me, conflictEx.Message) Then
                Dim fresh = Await _catalogService.GetAlertConfigAsync(_productId)
                BindConfig(fresh)
            Else
                DialogResult = DialogResult.Cancel
                Close()
            End If
        End If
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
End Class
