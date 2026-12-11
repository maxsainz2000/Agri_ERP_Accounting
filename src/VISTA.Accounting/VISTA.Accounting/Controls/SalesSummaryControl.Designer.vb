<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class SalesSummaryControl
    Inherits System.Windows.Forms.UserControl

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing Then
                CancelPendingRefresh()
            End If
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    Private components As System.ComponentModel.IContainer
    Friend WithEvents tlpRoot As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents pnlFilters As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpFilters As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpFilters As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblMode As System.Windows.Forms.Label
    Friend WithEvents cmbMode As System.Windows.Forms.ComboBox
    Friend WithEvents lblRefDate As System.Windows.Forms.Label
    Friend WithEvents dtpRefDate As System.Windows.Forms.DateTimePicker
    Friend WithEvents lblCustomFrom As System.Windows.Forms.Label
    Friend WithEvents dtpCustomStart As System.Windows.Forms.DateTimePicker
    Friend WithEvents lblCustomTo As System.Windows.Forms.Label
    Friend WithEvents dtpCustomEnd As System.Windows.Forms.DateTimePicker
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents insightBanner As VISTA.Accounting.InsightBannerControl
    Friend WithEvents tlpKpis As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlKpi1 As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpi1 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpi1Title As System.Windows.Forms.Label
    Friend WithEvents lblKpi1Val As System.Windows.Forms.Label
    Friend WithEvents pnlKpi2 As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpi2 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpi2Title As System.Windows.Forms.Label
    Friend WithEvents lblKpi2Val As System.Windows.Forms.Label
    Friend WithEvents pnlKpi3 As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpi3 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpi3Title As System.Windows.Forms.Label
    Friend WithEvents lblKpi3Val As System.Windows.Forms.Label
    Friend WithEvents pnlKpi4 As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpi4 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpi4Title As System.Windows.Forms.Label
    Friend WithEvents lblKpi4Val As System.Windows.Forms.Label
    Friend WithEvents pnlContentArea As System.Windows.Forms.Panel
    Friend WithEvents tlpGrids As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlPayCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpPayCard As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblPayTitle As System.Windows.Forms.Label
    Friend WithEvents dgvPaymentBreakdown As System.Windows.Forms.DataGridView
    Friend WithEvents pnlTopCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpTopCard As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTopTitle As System.Windows.Forms.Label
    Friend WithEvents dgvTopProducts As System.Windows.Forms.DataGridView
    Friend WithEvents stateOverlay As Global.VISTA.Shared.UI.VistaStateOverlay

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.pnlFilters = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpFilters = New System.Windows.Forms.TableLayoutPanel()
        Me.flpFilters = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblMode = New System.Windows.Forms.Label()
        Me.cmbMode = New System.Windows.Forms.ComboBox()
        Me.lblRefDate = New System.Windows.Forms.Label()
        Me.dtpRefDate = New System.Windows.Forms.DateTimePicker()
        Me.lblCustomFrom = New System.Windows.Forms.Label()
        Me.dtpCustomStart = New System.Windows.Forms.DateTimePicker()
        Me.lblCustomTo = New System.Windows.Forms.Label()
        Me.dtpCustomEnd = New System.Windows.Forms.DateTimePicker()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.insightBanner = New VISTA.Accounting.InsightBannerControl()
        Me.tlpKpis = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlKpi1 = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpi1 = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpi1Title = New System.Windows.Forms.Label()
        Me.lblKpi1Val = New System.Windows.Forms.Label()
        Me.pnlKpi2 = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpi2 = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpi2Title = New System.Windows.Forms.Label()
        Me.lblKpi2Val = New System.Windows.Forms.Label()
        Me.pnlKpi3 = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpi3 = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpi3Title = New System.Windows.Forms.Label()
        Me.lblKpi3Val = New System.Windows.Forms.Label()
        Me.pnlKpi4 = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpi4 = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpi4Title = New System.Windows.Forms.Label()
        Me.lblKpi4Val = New System.Windows.Forms.Label()
        Me.pnlContentArea = New System.Windows.Forms.Panel()
        Me.tlpGrids = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlPayCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpPayCard = New System.Windows.Forms.TableLayoutPanel()
        Me.lblPayTitle = New System.Windows.Forms.Label()
        Me.dgvPaymentBreakdown = New System.Windows.Forms.DataGridView()
        Me.pnlTopCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpTopCard = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTopTitle = New System.Windows.Forms.Label()
        Me.dgvTopProducts = New System.Windows.Forms.DataGridView()
        Me.stateOverlay = New Global.VISTA.Shared.UI.VistaStateOverlay()
        Me.tlpRoot.SuspendLayout()
        Me.pnlFilters.SuspendLayout()
        Me.tlpFilters.SuspendLayout()
        Me.flpFilters.SuspendLayout()
        Me.tlpKpis.SuspendLayout()
        Me.pnlKpi1.SuspendLayout()
        Me.tlpKpi1.SuspendLayout()
        Me.pnlKpi2.SuspendLayout()
        Me.tlpKpi2.SuspendLayout()
        Me.pnlKpi3.SuspendLayout()
        Me.tlpKpi3.SuspendLayout()
        Me.pnlKpi4.SuspendLayout()
        Me.tlpKpi4.SuspendLayout()
        Me.pnlContentArea.SuspendLayout()
        Me.tlpGrids.SuspendLayout()
        Me.pnlPayCard.SuspendLayout()
        Me.tlpPayCard.SuspendLayout()
        CType(Me.dgvPaymentBreakdown, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pnlTopCard.SuspendLayout()
        Me.tlpTopCard.SuspendLayout()
        CType(Me.dgvTopProducts, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 5
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlFilters, 0, 1)
        Me.tlpRoot.Controls.Add(Me.insightBanner, 0, 2)
        Me.tlpRoot.Controls.Add(Me.tlpKpis, 0, 3)
        Me.tlpRoot.Controls.Add(Me.pnlContentArea, 0, 4)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.UseMnemonic = False
        Me.lblTitle.Text = "Sales & Payment Summary"

        Me.pnlFilters.AutoSize = True
        Me.pnlFilters.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlFilters.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlFilters.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.pnlFilters.Name = "pnlFilters"
        Me.pnlFilters.Controls.Add(Me.tlpFilters)

        Me.tlpFilters.AutoSize = True
        Me.tlpFilters.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpFilters.ColumnCount = 2
        Me.tlpFilters.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpFilters.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFilters.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpFilters.Name = "tlpFilters"
        Me.tlpFilters.RowCount = 1
        Me.tlpFilters.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFilters.Controls.Add(Me.flpFilters, 0, 0)
        Me.tlpFilters.Controls.Add(Me.btnRefresh, 1, 0)

        Me.flpFilters.AutoSize = True
        Me.flpFilters.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpFilters.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpFilters.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpFilters.Margin = New System.Windows.Forms.Padding(0)
        Me.flpFilters.Name = "flpFilters"
        Me.flpFilters.WrapContents = False
        Me.flpFilters.Controls.Add(Me.lblMode)
        Me.flpFilters.Controls.Add(Me.cmbMode)
        Me.flpFilters.Controls.Add(Me.lblRefDate)
        Me.flpFilters.Controls.Add(Me.dtpRefDate)
        Me.flpFilters.Controls.Add(Me.lblCustomFrom)
        Me.flpFilters.Controls.Add(Me.dtpCustomStart)
        Me.flpFilters.Controls.Add(Me.lblCustomTo)
        Me.flpFilters.Controls.Add(Me.dtpCustomEnd)

        Me.lblMode.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblMode.AutoSize = True
        Me.lblMode.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblMode.Name = "lblMode"
        Me.lblMode.Text = "Range:"

        Me.cmbMode.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cmbMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbMode.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.cmbMode.Name = "cmbMode"
        Me.cmbMode.Size = New System.Drawing.Size(112, 24)

        Me.lblRefDate.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblRefDate.AutoSize = True
        Me.lblRefDate.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblRefDate.Name = "lblRefDate"
        Me.lblRefDate.Text = "Date (PHT):"

        Me.dtpRefDate.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.dtpRefDate.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpRefDate.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.dtpRefDate.Name = "dtpRefDate"
        Me.dtpRefDate.Size = New System.Drawing.Size(124, 24)

        Me.lblCustomFrom.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblCustomFrom.AutoSize = True
        Me.lblCustomFrom.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblCustomFrom.Name = "lblCustomFrom"
        Me.lblCustomFrom.Text = "From:"
        Me.lblCustomFrom.Visible = False

        Me.dtpCustomStart.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.dtpCustomStart.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpCustomStart.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.dtpCustomStart.Name = "dtpCustomStart"
        Me.dtpCustomStart.Size = New System.Drawing.Size(120, 24)
        Me.dtpCustomStart.Visible = False

        Me.lblCustomTo.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblCustomTo.AutoSize = True
        Me.lblCustomTo.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblCustomTo.Name = "lblCustomTo"
        Me.lblCustomTo.Text = "To:"
        Me.lblCustomTo.Visible = False

        Me.dtpCustomEnd.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.dtpCustomEnd.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpCustomEnd.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.dtpCustomEnd.Name = "dtpCustomEnd"
        Me.dtpCustomEnd.Size = New System.Drawing.Size(120, 24)
        Me.dtpCustomEnd.Visible = False

        Me.btnRefresh.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.btnRefresh.AutoSize = True
        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.Text = "Refresh"

        Me.insightBanner.Dock = System.Windows.Forms.DockStyle.Top
        Me.insightBanner.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.insightBanner.Name = "insightBanner"

        Me.tlpKpis.AutoSize = True
        Me.tlpKpis.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpKpis.ColumnCount = 4
        Me.tlpKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25.0!))
        Me.tlpKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25.0!))
        Me.tlpKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25.0!))
        Me.tlpKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25.0!))
        Me.tlpKpis.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpKpis.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpKpis.Name = "tlpKpis"
        Me.tlpKpis.RowCount = 1
        Me.tlpKpis.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpKpis.Controls.Add(Me.pnlKpi1, 0, 0)
        Me.tlpKpis.Controls.Add(Me.pnlKpi2, 1, 0)
        Me.tlpKpis.Controls.Add(Me.pnlKpi3, 2, 0)
        Me.tlpKpis.Controls.Add(Me.pnlKpi4, 3, 0)

        ConfigureKpiCard(Me.pnlKpi1, "pnlKpi1", New System.Windows.Forms.Padding(0, 0, 6, 0), Me.tlpKpi1, "tlpKpi1", Me.lblKpi1Title, "lblKpi1Title", "Total Sales", Me.lblKpi1Val, "lblKpi1Val", "₱0.00")
        ConfigureKpiCard(Me.pnlKpi2, "pnlKpi2", New System.Windows.Forms.Padding(3, 0, 3, 0), Me.tlpKpi2, "tlpKpi2", Me.lblKpi2Title, "lblKpi2Title", "Transactions", Me.lblKpi2Val, "lblKpi2Val", "0")
        ConfigureKpiCard(Me.pnlKpi3, "pnlKpi3", New System.Windows.Forms.Padding(3, 0, 3, 0), Me.tlpKpi3, "tlpKpi3", Me.lblKpi3Title, "lblKpi3Title", "Net Sales (Ex-VAT)", Me.lblKpi3Val, "lblKpi3Val", "₱0.00")
        ConfigureKpiCard(Me.pnlKpi4, "pnlKpi4", New System.Windows.Forms.Padding(6, 0, 0, 0), Me.tlpKpi4, "tlpKpi4", Me.lblKpi4Title, "lblKpi4Title", "Average Ticket", Me.lblKpi4Val, "lblKpi4Val", "₱0.00")

        Me.pnlContentArea.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlContentArea.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlContentArea.Name = "pnlContentArea"
        Me.pnlContentArea.Controls.Add(Me.tlpGrids)
        Me.pnlContentArea.Controls.Add(Me.stateOverlay)

        Me.tlpGrids.ColumnCount = 2
        Me.tlpGrids.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tlpGrids.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tlpGrids.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpGrids.Name = "tlpGrids"
        Me.tlpGrids.RowCount = 1
        Me.tlpGrids.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpGrids.Controls.Add(Me.pnlPayCard, 0, 0)
        Me.tlpGrids.Controls.Add(Me.pnlTopCard, 1, 0)

        Me.pnlPayCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlPayCard.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.pnlPayCard.Name = "pnlPayCard"
        Me.pnlPayCard.Controls.Add(Me.tlpPayCard)

        Me.tlpPayCard.ColumnCount = 1
        Me.tlpPayCard.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpPayCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpPayCard.Name = "tlpPayCard"
        Me.tlpPayCard.RowCount = 2
        Me.tlpPayCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpPayCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpPayCard.Controls.Add(Me.lblPayTitle, 0, 0)
        Me.tlpPayCard.Controls.Add(Me.dgvPaymentBreakdown, 0, 1)

        Me.lblPayTitle.AutoSize = True
        Me.lblPayTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblPayTitle.Name = "lblPayTitle"
        Me.lblPayTitle.Text = "Payment Method Breakdown"

        Me.dgvPaymentBreakdown.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvPaymentBreakdown.Name = "dgvPaymentBreakdown"

        Me.pnlTopCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlTopCard.Margin = New System.Windows.Forms.Padding(6, 0, 0, 0)
        Me.pnlTopCard.Name = "pnlTopCard"
        Me.pnlTopCard.Controls.Add(Me.tlpTopCard)

        Me.tlpTopCard.ColumnCount = 1
        Me.tlpTopCard.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTopCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpTopCard.Name = "tlpTopCard"
        Me.tlpTopCard.RowCount = 2
        Me.tlpTopCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTopCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTopCard.Controls.Add(Me.lblTopTitle, 0, 0)
        Me.tlpTopCard.Controls.Add(Me.dgvTopProducts, 0, 1)

        Me.lblTopTitle.AutoSize = True
        Me.lblTopTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblTopTitle.Name = "lblTopTitle"
        Me.lblTopTitle.Text = "Top-5 Products"

        Me.dgvTopProducts.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvTopProducts.Name = "dgvTopProducts"

        Me.stateOverlay.Dock = System.Windows.Forms.DockStyle.Fill
        Me.stateOverlay.Name = "stateOverlay"
        Me.stateOverlay.Visible = False

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "SalesSummaryControl"
        Me.Size = New System.Drawing.Size(1015, 574)
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlFilters.ResumeLayout(False)
        Me.tlpFilters.ResumeLayout(False)
        Me.tlpFilters.PerformLayout()
        Me.flpFilters.ResumeLayout(False)
        Me.flpFilters.PerformLayout()
        Me.tlpKpis.ResumeLayout(False)
        Me.tlpKpis.PerformLayout()
        Me.pnlKpi1.ResumeLayout(False)
        Me.tlpKpi1.ResumeLayout(False)
        Me.tlpKpi1.PerformLayout()
        Me.pnlKpi2.ResumeLayout(False)
        Me.tlpKpi2.ResumeLayout(False)
        Me.tlpKpi2.PerformLayout()
        Me.pnlKpi3.ResumeLayout(False)
        Me.tlpKpi3.ResumeLayout(False)
        Me.tlpKpi3.PerformLayout()
        Me.pnlKpi4.ResumeLayout(False)
        Me.tlpKpi4.ResumeLayout(False)
        Me.tlpKpi4.PerformLayout()
        Me.pnlContentArea.ResumeLayout(False)
        Me.tlpGrids.ResumeLayout(False)
        Me.pnlPayCard.ResumeLayout(False)
        Me.tlpPayCard.ResumeLayout(False)
        Me.tlpPayCard.PerformLayout()
        CType(Me.dgvPaymentBreakdown, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pnlTopCard.ResumeLayout(False)
        Me.tlpTopCard.ResumeLayout(False)
        Me.tlpTopCard.PerformLayout()
        CType(Me.dgvTopProducts, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
    End Sub

    Private Shared Sub ConfigureKpiCard(
        card As Global.VISTA.Shared.UI.VistaCardPanel,
        cardName As String,
        cardMargin As System.Windows.Forms.Padding,
        tlp As System.Windows.Forms.TableLayoutPanel,
        tlpName As String,
        lblTitle As System.Windows.Forms.Label,
        titleName As String,
        titleText As String,
        lblVal As System.Windows.Forms.Label,
        valName As String,
        valText As String)

        card.AutoSize = True
        card.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        card.Dock = System.Windows.Forms.DockStyle.Fill
        card.Margin = cardMargin
        card.Name = cardName
        card.Controls.Add(tlp)

        tlp.AutoSize = True
        tlp.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        tlp.ColumnCount = 1
        tlp.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        tlp.Dock = System.Windows.Forms.DockStyle.Fill
        tlp.Name = tlpName
        tlp.RowCount = 2
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        tlp.Controls.Add(lblTitle, 0, 0)
        tlp.Controls.Add(lblVal, 0, 1)

        lblTitle.AutoSize = True
        lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 2)
        lblTitle.Name = titleName
        lblTitle.Text = titleText

        lblVal.AutoSize = True
        lblVal.Margin = New System.Windows.Forms.Padding(0)
        lblVal.Name = valName
        lblVal.Text = valText
    End Sub
End Class
