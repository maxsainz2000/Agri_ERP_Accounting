param(
    [switch]$StrictDirs
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$failures = [System.Collections.Generic.List[string]]::new()

# 1. Root workspace hygiene: only GEMINI.md (required) and AGENTS.md (optional) allowed in repo root, each <= 24,000 bytes
$allowedRootMd = @('GEMINI.md', 'AGENTS.md')
$rootMdFiles = @(Get-ChildItem -Path $repoRoot -Filter '*.md' -File | Sort-Object Name)
$disallowedRootMd = @($rootMdFiles | Where-Object { $allowedRootMd -notcontains $_.Name })
$hasGemini = @($rootMdFiles | Where-Object { $_.Name -eq 'GEMINI.md' }).Count -eq 1
if (-not $hasGemini -or $disallowedRootMd.Count -gt 0) {
    $names = ($rootMdFiles | ForEach-Object { $_.Name }) -join ', '
    $failures.Add("Root workspace may contain only GEMINI.md and AGENTS.md (found: [$names]).")
} else {
    foreach ($rootDoc in $rootMdFiles) {
        if ($rootDoc.Length -gt 24000) {
            $failures.Add("$($rootDoc.Name) exceeds 24,000-byte limit ($($rootDoc.Length) bytes).")
        }
    }
}

# 2. SITEMAP registration: every docs/designs/vista_*.md must be linked in docs/designs/SITEMAP.md
$sitemapPath = Join-Path $repoRoot 'docs\designs\SITEMAP.md'
$designDocs = @(Get-ChildItem -Path (Join-Path $repoRoot 'docs\designs') -Filter 'vista_*.md' -File | Sort-Object Name)
if (-not (Test-Path $sitemapPath)) {
    $failures.Add('Missing docs/designs/SITEMAP.md')
} else {
    $sitemapContent = Get-Content -Path $sitemapPath -Raw
    foreach ($doc in $designDocs) {
        if ($sitemapContent -notmatch [regex]::Escape("($($doc.Name))")) {
            $failures.Add("docs/designs/SITEMAP.md: missing link to $($doc.Name)")
        }
    }
}

# Helper: compute GitHub-Flavored Markdown heading slugs for a markdown file (cached)
$slugCache = @{}
function Get-GfmHeadingSlugs([string]$filePath) {
    $full = (Resolve-Path $filePath).Path
    if ($slugCache.ContainsKey($full)) { return $slugCache[$full] }

    $set = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    $counts = @{}
    $lines = Get-Content -Path $full
    $inFence = $false

    foreach ($rawLine in $lines) {
        if ($rawLine -match '^\s*```') {
            $inFence = -not $inFence
            continue
        }
        if ($inFence) { continue }
        if ($rawLine -match '^\s{0,3}#{1,6}\s+(.+?)\s*#*\s*$') {
            $heading = $Matches[1]
            # Strip markdown links [text](url) -> text, inline code backticks, bold/italic markers
            $heading = [regex]::Replace($heading, '\[([^\[\]]+)\]\([^)]+\)', '$1')
            $heading = $heading.Replace('`', '').Replace('*', '')
            $slug = $heading.ToLowerInvariant()
            # GFM removes characters other than ASCII letters, digits, spaces, hyphens, underscores
            $slug = [regex]::Replace($slug, '[^a-z0-9 _-]', '')
            $slug = $slug.Replace(' ', '-')

            if ($counts.ContainsKey($slug)) {
                $counts[$slug] = $counts[$slug] + 1
                $uniqueSlug = "$slug-$($counts[$slug])"
            } else {
                $counts[$slug] = 0
                $uniqueSlug = $slug
            }
            [void]$set.Add($uniqueSlug)
        }
    }

    $slugCache[$full] = $set
    return $set
}

# 3. Link & anchor validation across GEMINI.md, AGENTS.md (if present), docs/README.md, docs/designs/SITEMAP.md, docs/designs/vista_*.md, and .agents/skills/
$docsToCheck = [System.Collections.Generic.List[System.IO.FileInfo]]::new()
$docsToCheck.Add((Get-Item (Join-Path $repoRoot 'GEMINI.md')))
$agentsMdPath = Join-Path $repoRoot 'AGENTS.md'
if (Test-Path $agentsMdPath) { $docsToCheck.Add((Get-Item $agentsMdPath)) }
$docsToCheck.Add((Get-Item (Join-Path $repoRoot 'docs\README.md')))
if (Test-Path $sitemapPath) { $docsToCheck.Add((Get-Item $sitemapPath)) }
foreach ($d in $designDocs) { $docsToCheck.Add($d) }
$skillsRoot = Join-Path $repoRoot '.agents\skills'
if (Test-Path $skillsRoot) {
    foreach ($sd in @(Get-ChildItem -Path $skillsRoot -Filter '*.md' -Recurse -File | Sort-Object FullName)) {
        $docsToCheck.Add($sd)
    }
}

$totalLinksChecked = 0
$regexTimeout = [TimeSpan]::FromSeconds(2)
$linkRegex = [regex]::new('(?<!!)\[[^\[\]]+\]\(([^)\s]+)\)', [System.Text.RegularExpressions.RegexOptions]::None, $regexTimeout)
$barePathRegex = [regex]::new('`((?:src|db|scripts|shared-primitives|docs)/[^`*\<\>\s]+|GEMINI\.md)`', [System.Text.RegularExpressions.RegexOptions]::None, $regexTimeout)
$stripLinksRegex = [regex]::new('(?<!!)\[[^\[\]]+\]\([^)]+\)', [System.Text.RegularExpressions.RegexOptions]::None, $regexTimeout)

foreach ($doc in $docsToCheck) {
    $relDoc = $doc.FullName.Substring($repoRoot.Length + 1).Replace('\', '/')
    $lines = Get-Content -Path $doc.FullName
    $inFence = $false
    $isDesignSpec = ($relDoc -like 'docs/designs/vista_*.md')

    for ($i = 0; $i -lt $lines.Count; $i++) {
        $line = $lines[$i]
        $lineNum = $i + 1
        if ($line -match '^\s*```') {
            $inFence = -not $inFence
            continue
        }
        if ($inFence) { continue }

        $matches = $linkRegex.Matches($line)
        foreach ($m in $matches) {
            $target = $m.Groups[1].Value
            if ($target -match '^(https?:|mailto:|file:)') { continue }
            $totalLinksChecked++

            # Prohibit links into docs/archive/
            if ($target -match '(^|/)archive/') {
                $failures.Add("${relDoc}:L${lineNum}: prohibited link into docs/archive/ ('$target')")
                continue
            }

            $parts = $target.Split('#', 2)
            $pathPart = $parts[0]
            $anchorPart = if ($parts.Count -eq 2) { $parts[1] } else { $null }

            $targetFilePath = if ([string]::IsNullOrEmpty($pathPart)) {
                $doc.FullName
            } else {
                Join-Path $doc.DirectoryName $pathPart.Replace('/', '\')
            }

            if (-not (Test-Path $targetFilePath)) {
                $failures.Add("${relDoc}:L${lineNum}: broken relative link '$target'")
                continue
            }

            if (-not [string]::IsNullOrEmpty($anchorPart)) {
                $resolvedTarget = (Resolve-Path $targetFilePath).Path
                if ($resolvedTarget -like '*.md') {
                    $slugs = Get-GfmHeadingSlugs $resolvedTarget
                    if (-not $slugs.Contains($anchorPart)) {
                        $failures.Add("${relDoc}:L${lineNum}: broken heading anchor '#$anchorPart' in '$target'")
                    }
                }
            }
        }

        # 4. Enforce clickable relative links for bare concrete repo file paths in docs/designs/vista_*.md
        if ($isDesignSpec) {
            $stripped = $stripLinksRegex.Replace($line, '')
            $bareMatches = $barePathRegex.Matches($stripped)
            foreach ($bm in $bareMatches) {
                $candidate = $bm.Groups[1].Value
                $trimmed = $candidate.TrimEnd('/')
                $fullCandidate = Join-Path $repoRoot ($trimmed.Replace('/', '\'))

                if ($candidate.EndsWith('/')) {
                    if ($StrictDirs -and (Test-Path $fullCandidate -PathType Container)) {
                        $failures.Add("${relDoc}:L${lineNum}: bare directory path '$candidate' must be a clickable relative markdown link")
                    }
                    continue
                }

                if (Test-Path $fullCandidate -PathType Leaf) {
                    $failures.Add("${relDoc}:L${lineNum}: bare file path '$candidate' must be a clickable relative markdown link")
                }
            }
        }
    }
}

if ($failures.Count -gt 0) {
    Write-Host 'FAILED verify_docs_links.ps1:' -ForegroundColor Red
    $failures | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
    exit 1
}

$rootSummary = ($rootMdFiles | ForEach-Object { "$($_.Name) ($($_.Length) bytes)" }) -join ', '
Write-Output "PASS: verify_docs_links.ps1 — $totalLinksChecked links verified across $($docsToCheck.Count) docs, 0 broken links/anchors, 0 bare file paths, SITEMAP complete, root markdowns: $rootSummary."
exit 0
