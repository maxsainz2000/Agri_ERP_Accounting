param(
    [string]$Module = '',
    [string]$Screen = '',
    [string]$State = '',
    [switch]$SkipModals
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$previewRoot = Join-Path $repoRoot 'artifacts\ui-previews'

if (-not (Test-Path $previewRoot)) {
    New-Item -ItemType Directory -Path $previewRoot -Force | Out-Null
}

Add-Type -AssemblyName System.Drawing

function New-ScreenTarget([string]$key, [string]$density, [string]$userJob) {
    return @{ Key = $key; DensityProfile = $density; UserJob = $userJob }
}

$targets = @(
    @{
        Module = 'VISTA.Procurement'
        Prefix = 'pur'
        AuditProfile = 'Strict'
        Screens = @(
            (New-ScreenTarget 'ProcurementMainForm' 'ErpOperational' 'Procurement clerk shell and navigation'),
            (New-ScreenTarget 'ProcurementManagerShellForm' 'ErpOperational' 'Procurement manager shell and navigation'),
            (New-ScreenTarget 'ProcurementOwnerShellForm' 'ErpOperational' 'Read-only owner procurement shell'),
            (New-ScreenTarget 'PurchasingDashboardControl' 'ErpOperational' 'Review PO KPIs, spend chart, and pending deliveries'),
            (New-ScreenTarget 'PurchaseOrderListControl' 'ErpOperational' 'Browse, filter, and manage purchase orders'),
            (New-ScreenTarget 'GoodsReceivingControl' 'ErpOperational' 'Receive supplier deliveries and inspect intake pricing'),
            (New-ScreenTarget 'VendorDirectoryControl' 'ErpOperational' 'Manage agricultural suppliers and payment terms'),
            (New-ScreenTarget 'VendorCatalogControl' 'ErpOperational' 'Inspect supplier product costs and catalog links'),
            (New-ScreenTarget 'AccountsPayableControl' 'ErpOperational' 'Track Net-30 supplier payables and overdue bills'),
            (New-ScreenTarget 'ReorderSuggestionsControl' 'ErpOperational' 'Review low-stock reorder alerts and draft POs'),
            (New-ScreenTarget 'SuppliersAndReorderCompositeControl' 'ErpOperational' 'Composite supplier directory, catalog, and reorder view')
        )
        Dialogs = @(
            @{ Key = 'LoginForm'; States = @('idle', 'rotation', 'error'); DensityProfile = 'ErpOperational'; UserJob = 'Authenticate procurement user' },
            @{ Key = 'PurchaseOrderEditorDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Create or edit draft purchase order lines and delivery date' },
            @{ Key = 'VendorEditorDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Create or edit agricultural supplier profile and lead time' },
            @{ Key = 'AddCatalogProductDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Link active product to supplier catalog with initial cost' },
            @{ Key = 'RecordPaymentDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Record partial or full Net-30 accounts payable settlement' },
            @{ Key = 'ReorderConfigEditDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Configure product reorder threshold and seasonal multiplier' },
            @{ Key = 'ReorderToPoDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Consolidate reorder suggestions and inventory requests into a Draft PO' },
            @{ Key = 'CancelPurchaseOrderDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Cancel a submitted purchase order with mandatory audit reason' },
            @{ Key = 'VendorReturnDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Post a supplier return debit memo against received stock batches' },
            @{ Key = 'VendorReturnHistoryDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Review supplier returns, record credit memo references, and print debit memos' },
            @{ Key = 'PriceChangeAlertsDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Review and acknowledge supplier unit cost variance alerts' },
            @{ Key = 'ConcurrencyConflictForm'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Resolve concurrent edit conflict by refreshing record' },
            @{ Key = 'SessionTimeoutWarningForm'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Warn operator before inactivity session lock' }
        )
        States = @(
            @{ Key = 'PurchaseOrderListControl'; States = @('empty', 'error'); DensityProfile = 'ErpOperational'; UserJob = 'Handle empty or failed purchase order queries' },
            @{ Key = 'AccountsPayableControl'; States = @('empty', 'error'); DensityProfile = 'ErpOperational'; UserJob = 'Handle empty or failed accounts payable queries' }
        )
    },
    @{
        Module = 'VISTA.Inventory'
        Prefix = 'inv'
        AuditProfile = 'Strict'
        Screens = @(
            (New-ScreenTarget 'InventoryMainForm' 'ErpOperational' 'Inventory clerk shell and navigation'),
            (New-ScreenTarget 'InventoryManagerShellForm' 'ErpOperational' 'Inventory manager shell and navigation'),
            (New-ScreenTarget 'InventoryOwnerShellForm' 'ErpOperational' 'Read-only owner inventory shell'),
            (New-ScreenTarget 'StockDashboardControl' 'ErpOperational' 'Monitor FIFO stock valuation, velocity, and runway'),
            (New-ScreenTarget 'ProductManagementControl' 'ErpOperational' 'Manage SKU catalog, categories, and retail pricing'),
            (New-ScreenTarget 'StockAuditControl' 'ErpOperational' 'Record physical cycle counts and variance notes'),
            (New-ScreenTarget 'ExpiryMonitorControl' 'ErpOperational' 'Track near-expiry and expired FIFO stock batches'),
            (New-ScreenTarget 'ShrinkageControl' 'ErpOperational' 'Record and review inventory shrinkage write-offs'),
            (New-ScreenTarget 'ExpiryAndShrinkageCompositeControl' 'ErpOperational' 'Composite expiry monitor and shrinkage log view')
        )
        Dialogs = @(
            @{ Key = 'LoginForm'; States = @('idle', 'rotation', 'error'); DensityProfile = 'ErpOperational'; UserJob = 'Authenticate inventory user' },
            @{ Key = 'ProductDetailDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Inspect FIFO batches, shrinkage history, and 30-day stock movements' },
            @{ Key = 'PriceHistoryDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Review audited retail price change history' },
            @{ Key = 'ProductEditorDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Create or edit SKU profile, threshold, and ex-VAT margin' },
            @{ Key = 'CategoryEditorDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Create, edit, archive, or restore product categories' },
            @{ Key = 'AlertConfigDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Configure expiry lead days and low-stock alert suppression' },
            @{ Key = 'AuditPriorityDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Review smart cycle-count priority queue and pick a SKU to audit' },
            @{ Key = 'RequestRestockDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Submit or review closed-loop restock requests from Inventory' },
            @{ Key = 'ManagerOverrideDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Elevate clerk write-off or price change with Manager credentials' },
            @{ Key = 'ConcurrencyConflictForm'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Resolve concurrent edit conflict by refreshing record' },
            @{ Key = 'SessionTimeoutWarningForm'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Warn operator before inactivity session lock' }
        )
        States = @(
            @{ Key = 'StockDashboardControl'; States = @('empty', 'error'); DensityProfile = 'ErpOperational'; UserJob = 'Handle empty or failed stock dashboard queries' },
            @{ Key = 'ExpiryMonitorControl'; States = @('empty', 'error'); DensityProfile = 'ErpOperational'; UserJob = 'Handle empty or failed expiry monitor queries' }
        )
    },
    @{
        Module = 'VISTA.PointOfSale'
        Prefix = 'pos'
        AuditProfile = 'Strict'
        Screens = @(
            (New-ScreenTarget 'PosMainForm' 'PosCounter' 'Cashier POS terminal shell'),
            (New-ScreenTarget 'PosManagerShellForm' 'ErpOperational' 'POS manager shell and navigation'),
            (New-ScreenTarget 'PosOwnerShellForm' 'ErpOperational' 'Read-only owner POS shell'),
            (New-ScreenTarget 'SalesCartControl' 'PosCounter' 'High-speed counter barcode checkout and tender'),
            (New-ScreenTarget 'TransactionHistoryControl' 'ErpOperational' 'Search POS receipts, returns, and voided sales'),
            (New-ScreenTarget 'CreditManagementControl' 'ErpOperational' 'Manage customer utang balances and payments'),
            (New-ScreenTarget 'DailySummaryControl' 'ErpOperational' 'Review shift payment breakdown and top products'),
            (New-ScreenTarget 'ShiftManagementControl' 'ErpOperational' 'Manage cashier shifts, X/Z readings, and daily summary'),
            (New-ScreenTarget 'VatSettingsControl' 'ErpOperational' 'Configure VAT registration, TIN, and receipt header')
        )
        Dialogs = @(
            @{ Key = 'LoginForm'; States = @('idle', 'rotation', 'error'); DensityProfile = 'ErpOperational'; UserJob = 'Authenticate POS terminal user' },
            @{ Key = 'CartDiscountDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Apply proportional cart discount during checkout' },
            @{ Key = 'CartQuantityPromptDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Edit cart line quantity via double-click prompt' },
            @{ Key = 'CreditCustomerPickerDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Select customer utang account during checkout' },
            @{ Key = 'ReceiptPreviewDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Verify Official Receipt SHA-256 integrity and reprint' },
            @{ Key = 'SalesReturnDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Process partial or full sales return with restock option' },
            @{ Key = 'VoidTransactionDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Void an unreturned sales transaction with audit reason' },
            @{ Key = 'CreditAccountEditorDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Create or edit customer utang account details' },
            @{ Key = 'RecordCreditPaymentDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Record Cash, GCash, or Bank Transfer utang settlement' },
            @{ Key = 'CreditAccountHistoryDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Inspect customer utang payment and credit sale history' },
            @{ Key = 'ShiftCloseDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Blind cash count and Z-reading shift closeout' },
            @{ Key = 'EWalletPaymentDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Poll Xendit GCash/BankTransfer payment intent status' },
            @{ Key = 'ManagerOverrideDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Elevate cashier action with Manager/SuperAdmin credentials' },
            @{ Key = 'ConcurrencyConflictForm'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Resolve concurrent edit conflict by refreshing record' },
            @{ Key = 'SessionTimeoutWarningForm'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Warn operator before inactivity session lock' }
        )
        States = @(
            @{ Key = 'TransactionHistoryControl'; States = @('empty', 'error'); DensityProfile = 'ErpOperational'; UserJob = 'Handle empty or failed transaction history queries' },
            @{ Key = 'CreditManagementControl'; States = @('empty', 'error'); DensityProfile = 'ErpOperational'; UserJob = 'Handle empty or failed utang account queries' },
            @{ Key = 'DailySummaryControl'; States = @('references'); DensityProfile = 'ErpOperational'; UserJob = 'Inspect period transaction, receipt, and gateway reference numbers' }
        )
    },
    @{
        Module = 'VISTA.Accounting'
        Prefix = 'acc'
        AuditProfile = 'Strict'
        Screens = @(
            (New-ScreenTarget 'AccountingMainForm' 'ErpOperational' 'Accountant shell and navigation'),
            (New-ScreenTarget 'AccountingManagerShellForm' 'ErpOperational' 'Accounting manager shell and navigation'),
            (New-ScreenTarget 'AccountingOwnerShellForm' 'ErpOperational' 'Read-only owner executive shell'),
            (New-ScreenTarget 'AccountingSuperAdminShellForm' 'ErpOperational' 'SuperAdmin accounting and RBAC shell'),
            (New-ScreenTarget 'OwnerDashboardControl' 'ErpOperational' 'Executive store health KPIs and cash/AR/AP overview'),
            (New-ScreenTarget 'FinancialOverviewControl' 'ErpOperational' '6-month revenue/COGS/profit trend and alerts'),
            (New-ScreenTarget 'IncomeStatementControl' 'ErpOperational' 'Above-the-fold P&L statement, margins, and expenses'),
            (New-ScreenTarget 'SalesSummaryControl' 'ErpOperational' 'Period sales breakdown by payment method and SKU'),
            (New-ScreenTarget 'VatReturnControl' 'ErpOperational' 'Generate, preview, and file BIR 2550M/2550Q/2551Q'),
            (New-ScreenTarget 'VatReliefControl' 'ErpOperational' 'Inspect BIR VAT RELIEF sales and purchase schedules'),
            (New-ScreenTarget 'TamperAuditControl' 'ErpOperational' 'Verify SHA-256 Official Receipt hash-chain integrity'),
            (New-ScreenTarget 'UserPermissionManagementControl' 'ErpOperational' 'Administer VISTA user accounts and role permissions'),
            (New-ScreenTarget 'GeneralLedgerControl' 'ErpOperational' 'Browse Chart of Accounts, Trial Balance, and Journal Entries'),
            (New-ScreenTarget 'FinancialStatementsControl' 'ErpOperational' 'Inspect Income Statement, Balance Sheet, Cash Flow, and Aging'),
            (New-ScreenTarget 'OwnerOverviewCompositeControl' 'ErpOperational' 'Composite Owner Dashboard and 6-month trend view'),
            (New-ScreenTarget 'BirTaxAndReliefCompositeControl' 'ErpOperational' 'Composite BIR VAT returns and RELIEF schedules'),
            (New-ScreenTarget 'TaxSettingsControl' 'ErpOperational' 'Configure VAT registration, TIN, and tax rates from Accounting'),
            (New-ScreenTarget 'AuditAndAdminCompositeControl' 'ErpOperational' 'Composite OR tamper audit and RBAC administration'),
            (New-ScreenTarget 'ActivityLogsControl' 'ErpOperational' 'Audit immutable cross-app authentication and operational activity logs'),
            (New-ScreenTarget 'DatabaseBackupControl' 'ErpOperational' 'Export isolated database backup snapshot and review restore runbook')
        )
        Dialogs = @(
            @{ Key = 'LoginForm'; States = @('idle', 'rotation', 'error'); DensityProfile = 'ErpOperational'; UserJob = 'Authenticate accounting user' },
            @{ Key = 'FinancialPeriodsDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Create and close monthly financial periods' },
            @{ Key = 'OperatingExpenseDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Record store operating expense into an open period' },
            @{ Key = 'ReportPreviewDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Preview, print, and save exported A4 PDF financial reports' },
            @{ Key = 'TamperDetailDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Inspect SHA-256 tamper audit expected/actual hashes and JSON context' },
            @{ Key = 'UserAccountEditorDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Create or edit VISTA user accounts and reset passwords' },
            @{ Key = 'AdjustingEntryDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Post balanced manual General Ledger adjusting entry' },
            @{ Key = 'ChartOfAccountsDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Add, edit, or deactivate General Ledger accounts' },
            @{ Key = 'OpeningBalancesDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Post balanced opening balance sheet entry' },
            @{ Key = 'SubLedgerReconciliationDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Inspect GL vs AR/AP/Inventory sub-ledger reconciliation' },
            @{ Key = 'TaxRemittanceDialog'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Record BIR 2550M/2550Q/2551Q tax remittance to GL' },
            @{ Key = 'ConcurrencyConflictForm'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Resolve concurrent edit conflict by refreshing record' },
            @{ Key = 'SessionTimeoutWarningForm'; States = @('default'); DensityProfile = 'ErpOperational'; UserJob = 'Warn operator before inactivity session lock' }
        )
        States = @(
            @{ Key = 'SalesSummaryControl'; States = @('empty', 'error'); DensityProfile = 'ErpOperational'; UserJob = 'Handle empty or failed sales summary queries' },
            @{ Key = 'VatReturnControl'; States = @('empty', 'error'); DensityProfile = 'ErpOperational'; UserJob = 'Handle empty or failed BIR VAT return queries' }
        )
    }
)

$resolutions = @(
    @{ Width = 1280; Height = 720 },
    @{ Width = 1920; Height = 1080 }
)

$reportPath = Join-Path $previewRoot 'audit-report.json'
$isScoped = (-not [string]::IsNullOrWhiteSpace($Module)) -or (-not [string]::IsNullOrWhiteSpace($Screen)) -or (-not [string]::IsNullOrWhiteSpace($State)) -or $SkipModals

$mergedResults = [System.Collections.Generic.List[object]]::new()
if ($isScoped -and (Test-Path $reportPath)) {
    try {
        $existingReport = Get-Content -Path $reportPath -Raw | ConvertFrom-Json
        if ($null -ne $existingReport -and $null -ne $existingReport.results) {
            foreach ($r in $existingReport.results) {
                [void]$mergedResults.Add($r)
            }
        }
    } catch {
        # Start fresh if existing report cannot be parsed
        $mergedResults.Clear()
    }
}

function Matches-Filter([string]$candidate, [string]$filter) {
    if ([string]::IsNullOrWhiteSpace($filter)) { return $true }
    return [string]::Equals($candidate, $filter.Trim(), [System.StringComparison]::OrdinalIgnoreCase)
}

$executedTargets = 0
$launchCount = 0

foreach ($t in $targets) {
    $mod = $t.Module
    if (-not (Matches-Filter $mod $Module)) { continue }

    $entries = [System.Collections.Generic.List[hashtable]]::new()

    if ([string]::IsNullOrWhiteSpace($State) -or (Matches-Filter 'populated' $State)) {
        foreach ($scr in $t.Screens) {
            if (-not (Matches-Filter $scr.Key $Screen)) { continue }
            foreach ($res in $resolutions) {
                $w = $res.Width
                $h = $res.Height
                $outFile = Join-Path $previewRoot "$($t.Prefix)_$($scr.Key)_${w}x${h}.png"
                if (Test-Path $outFile) { Remove-Item -Path $outFile -Force }
                [void]$entries.Add(@{
                    key = $scr.Key
                    kind = 'Screen'
                    state = 'populated'
                    width = $w
                    height = $h
                    outputPath = $outFile
                    densityProfile = $scr.DensityProfile
                    userJob = $scr.UserJob
                })
            }
        }
    }

    if (-not $SkipModals) {
        foreach ($dlg in $t.Dialogs) {
            if (-not (Matches-Filter $dlg.Key $Screen)) { continue }
            foreach ($st in $dlg.States) {
                if (-not (Matches-Filter $st $State)) { continue }
                $suffix = if ($dlg.Key -eq 'LoginForm') { "_${st}_natural" } else { '_natural' }
                $outFile = Join-Path $previewRoot "$($t.Prefix)_$($dlg.Key)${suffix}.png"
                if (Test-Path $outFile) { Remove-Item -Path $outFile -Force }
                [void]$entries.Add(@{
                    key = $dlg.Key
                    kind = 'Dialog'
                    state = $st
                    width = 0
                    height = 0
                    outputPath = $outFile
                    densityProfile = $dlg.DensityProfile
                    userJob = $dlg.UserJob
                })
            }
        }
    }

    foreach ($stTarget in $t.States) {
        if (-not (Matches-Filter $stTarget.Key $Screen)) { continue }
        foreach ($st in $stTarget.States) {
            if (-not (Matches-Filter $st $State)) { continue }
            $outFile = Join-Path $previewRoot "$($t.Prefix)_$($stTarget.Key)_${st}_1280x720.png"
            if (Test-Path $outFile) { Remove-Item -Path $outFile -Force }
            [void]$entries.Add(@{
                key = $stTarget.Key
                kind = 'State'
                state = $st
                width = 1280
                height = 720
                outputPath = $outFile
                densityProfile = $stTarget.DensityProfile
                userJob = $stTarget.UserJob
            })
        }
    }

    if ($entries.Count -eq 0) { continue }
    $executedTargets += $entries.Count

    $slnxPath = Join-Path $repoRoot "src\$mod\$mod.slnx"
    Write-Output "=== Building $mod (Debug) for Batch UI Preview ($($entries.Count) targets, Profile=$($t.AuditProfile)) ==="
    dotnet build $slnxPath -c Debug --nologo
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Debug build failed for $mod"
        exit 1
    }

    $exePath = Join-Path $repoRoot "src\$mod\$mod\bin\Debug\net10.0-windows\$mod.exe"
    if (-not (Test-Path $exePath)) {
        Write-Error "Missing Debug executable: $exePath"
        exit 1
    }

    $manifestPath = Join-Path $previewRoot "$($t.Prefix)_batch_manifest.json"
    $modReportPath = Join-Path $previewRoot "$($t.Prefix)_batch_report.json"
    if (Test-Path $modReportPath) { Remove-Item -Path $modReportPath -Force }

    $manifestObj = @{
        moduleName = $mod
        auditProfile = $t.AuditProfile
        reportOutputPath = $modReportPath
        entries = $entries
    }
    $manifestObj | ConvertTo-Json -Depth 6 | Set-Content -Path $manifestPath -Encoding UTF8

    try {
        $psi = New-Object System.Diagnostics.ProcessStartInfo
        $psi.FileName = $exePath
        $psi.Arguments = "--preview-batch=`"$manifestPath`""
        $psi.UseShellExecute = $false
        $psi.CreateNoWindow = $true
        $proc = [System.Diagnostics.Process]::Start($psi)
        $launchCount++
        if (-not $proc.WaitForExit(60000)) {
            try { $proc.Kill() } catch {}
            Write-Error "Batch preview timed out for $mod"
            exit 1
        }
        if ($proc.ExitCode -ne 0) {
            Write-Error "Batch preview failed for $mod (exit $($proc.ExitCode))"
            exit 1
        }

        foreach ($entry in $entries) {
            $outFile = $entry.outputPath
            if (-not (Test-Path $outFile)) {
                Write-Error "Preview PNG was not created: $outFile"
                exit 1
            }

            $img = [System.Drawing.Image]::FromFile($outFile)
            try {
                if ($entry.kind -eq 'Dialog') {
                    if ($img.Width -le 0 -or $img.Height -le 0 -or $img.Width -gt 960 -or $img.Height -gt 640) {
                        Write-Error "Dialog size budget exceeded for ${outFile}: got $($img.Width)x$($img.Height), expected <= 960x640"
                        exit 1
                    }
                } else {
                    if ($img.Width -ne $entry.width -or $img.Height -ne $entry.height) {
                        Write-Error "Preview dimension mismatch for ${outFile}: expected $($entry.width)x$($entry.height), got $($img.Width)x$($img.Height)"
                        exit 1
                    }
                }
            } finally {
                $img.Dispose()
            }
        }

        if (Test-Path $modReportPath) {
            $modReport = Get-Content -Path $modReportPath -Raw | ConvertFrom-Json
            if ($null -ne $modReport -and $null -ne $modReport.results) {
                $replacedKeys = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
                foreach ($newRes in $modReport.results) {
                    $k = "$($newRes.module)|$($newRes.screen)|$($newRes.kind)|$($newRes.state)|$($newRes.resolution)"
                    [void]$replacedKeys.Add($k)
                }

                $filtered = [System.Collections.Generic.List[object]]::new()
                foreach ($oldRes in $mergedResults) {
                    $ok = "$($oldRes.module)|$($oldRes.screen)|$($oldRes.kind)|$($oldRes.state)|$($oldRes.resolution)"
                    if (-not $replacedKeys.Contains($ok)) {
                        [void]$filtered.Add($oldRes)
                    }
                }
                foreach ($newRes in $modReport.results) {
                    [void]$filtered.Add($newRes)
                }
                $mergedResults = $filtered
            }
        }
    } finally {
        if (Test-Path $manifestPath) { Remove-Item -Path $manifestPath -Force -ErrorAction SilentlyContinue }
        if (Test-Path $modReportPath) { Remove-Item -Path $modReportPath -Force -ErrorAction SilentlyContinue }
    }
}

if ($executedTargets -eq 0) {
    Write-Error "No preview targets matched the specified filters (Module='$Module', Screen='$Screen', State='$State')."
    exit 1
}

$finalReport = @{
    generatedAtUtc = '2026-12-02T06:00:00Z'
    results = $mergedResults
}
$finalReport | ConvertTo-Json -Depth 8 | Set-Content -Path $reportPath -Encoding UTF8

Write-Output "PASS: Batch UI preview completed ($launchCount process launch(es), $executedTargets capture(s)). Audit report: $reportPath"
exit 0
