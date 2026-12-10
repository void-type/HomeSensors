<#
.SYNOPSIS
One-time import of a utilities spreadsheet into HomeSensors.

.DESCRIPTION
Reads every sheet that has "Cost by Month" and "Usage by Month (unit)" blocks (the loan and totals sheets are ignored),
creates any missing utilities, and saves the bills through the HomeSensors API so server validation applies.
Safe to re-run: bills are upserted by utility, year and month.

Cleaning rules:
  - A cost of 0 with no usage is treated as "not billed yet" and skipped.
  - A cell comment on a cost cell becomes the bill's notes.

After importing, the yearly totals from the API are compared with the totals computed from the spreadsheet.

.EXAMPLE
./build/import/importUtilities.ps1 -XlsxPath "./Utilities.xlsx" -DryRun
./build/import/importUtilities.ps1 -XlsxPath "./Utilities.xlsx" -BaseUrl https://localhost:5003 -ApiKey vk_...

.PARAMETER ApiKey
An API key created under API keys in the user menu. Required when the app has authentication turned on. Not needed when
Authentication:Disabled is true.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $XlsxPath,

    [string] $BaseUrl = 'https://localhost:5003',

    [string] $ApiKey,

    [switch] $DryRun
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$monthKeys = 'jan', 'feb', 'mar', 'apr', 'may', 'jun', 'jul', 'aug', 'sep', 'oct', 'nov', 'dec'
$palette = '#f28e2b', '#4e79a7', '#59a14f', '#e15759', '#b07aa1', '#76b7b2'

function Read-ZipXml($zip, [string] $name) {
    $entry = $zip.GetEntry($name)
    if (-not $entry) { return $null }

    $reader = [System.IO.StreamReader]::new($entry.Open())
    try {
        $doc = [xml]::new()
        $doc.LoadXml($reader.ReadToEnd())
        return $doc
    }
    finally {
        $reader.Dispose()
    }
}

function Get-ColumnLetters([string] $cellRef) {
    return ($cellRef -replace '\d', '')
}

function Read-Workbook([string] $path) {
    # Work from a copy so the import also works while Excel has the file open.
    $copy = Join-Path ([System.IO.Path]::GetTempPath()) "utilities-import-$([guid]::NewGuid()).xlsx"
    Copy-Item -LiteralPath $path -Destination $copy
    $zip = [System.IO.Compression.ZipFile]::OpenRead($copy)

    try {
        $shared = @()
        $sharedDoc = Read-ZipXml $zip 'xl/sharedStrings.xml'
        if ($sharedDoc) {
            $shared = @($sharedDoc.SelectNodes('//*[local-name()="si"]') | ForEach-Object { $_.InnerText })
        }

        $workbook = Read-ZipXml $zip 'xl/workbook.xml'
        $rels = Read-ZipXml $zip 'xl/_rels/workbook.xml.rels'
        $relTargets = @{}
        foreach ($rel in $rels.DocumentElement.ChildNodes) { $relTargets[$rel.Id] = $rel.Target }

        $sheets = foreach ($sheet in $workbook.SelectNodes('//*[local-name()="sheet"]')) {
            $relId = $sheet.GetAttribute('id', 'http://schemas.openxmlformats.org/officeDocument/2006/relationships')
            $sheetPath = "xl/$($relTargets[$relId])"
            $sheetDoc = Read-ZipXml $zip $sheetPath

            # Legacy comments (what older Excel shows for notes) live next to the sheet through its own rels file.
            $comments = @{}
            $relsDoc = Read-ZipXml $zip ($sheetPath -replace 'worksheets/', 'worksheets/_rels/' -replace '$', '.rels')
            if ($relsDoc) {
                $commentRel = $relsDoc.DocumentElement.ChildNodes | Where-Object { $_.Type -like '*/comments' } | Select-Object -First 1
                if ($commentRel) {
                    $commentDoc = Read-ZipXml $zip ($commentRel.Target -replace '^\.\./', 'xl/')
                    foreach ($comment in $commentDoc.SelectNodes('//*[local-name()="comment"]')) {
                        $text = $comment.InnerText
                        # Threaded comment placeholders wrap the real text after "Comment:".
                        if ($text -match '(?s)Comment:\s*(.+)$') { $text = $Matches[1] }
                        $comments[$comment.GetAttribute('ref')] = $text.Trim()
                    }
                }
            }

            [pscustomobject]@{ Name = $sheet.GetAttribute('name'); Doc = $sheetDoc; Comments = $comments }
        }

        return [pscustomobject]@{ Shared = $shared; Sheets = @($sheets) }
    }
    finally {
        $zip.Dispose()
        Remove-Item -LiteralPath $copy -ErrorAction SilentlyContinue
    }
}

function Read-UtilitySheet($sheet, $shared) {
    $entries = @{}
    $unit = $null
    $mode = $null
    $yearColumns = @{}
    $hasBlocks = $false

    foreach ($row in $sheet.Doc.SelectNodes('//*[local-name()="row"]')) {
        $cells = @{}
        foreach ($c in $row.SelectNodes('*[local-name()="c"]')) {
            $v = $c.SelectSingleNode('*[local-name()="v"]')
            if ($null -eq $v) { continue }

            $value = if ($c.GetAttribute('t') -eq 's') { $shared[[int] $v.InnerText] } else { $v.InnerText }
            $cells[(Get-ColumnLetters $c.GetAttribute('r'))] = @{ Value = $value; Ref = $c.GetAttribute('r') }
        }

        $label = if ($cells.ContainsKey('B')) { "$($cells['B'].Value)".Trim() } else { '' }

        if ($label -match '^Cost by Month') { $mode = 'cost'; $hasBlocks = $true; continue }
        if ($label -match '^Usage by Month\s*\((.+)\)') { $mode = 'usage'; $unit = $Matches[1].Trim(); continue }
        if ($label -match '^Total') { $mode = $null; continue }

        if ($label -eq 'Month' -and $mode) {
            $yearColumns = @{}
            foreach ($column in $cells.Keys) {
                if ($column -ne 'B') { $yearColumns[$column] = [int] $cells[$column].Value }
            }
            continue
        }

        $monthIndex = if ($label.Length -ge 3) { [array]::IndexOf($monthKeys, $label.Substring(0, 3).ToLowerInvariant()) } else { -1 }
        if (-not $mode -or $monthIndex -lt 0) { continue }

        foreach ($column in $yearColumns.Keys) {
            if (-not $cells.ContainsKey($column)) { continue }

            $key = "$($yearColumns[$column])-$($monthIndex + 1)"
            if (-not $entries.ContainsKey($key)) { $entries[$key] = @{ Year = $yearColumns[$column]; Month = $monthIndex + 1; Cost = $null; Usage = $null; Notes = $null } }

            $number = [math]::Round([decimal]::Parse($cells[$column].Value, [cultureinfo]::InvariantCulture), 2)
            $entries[$key][(Get-Culture).TextInfo.ToTitleCase($mode)] = $number

            if ($mode -eq 'cost' -and $sheet.Comments.ContainsKey($cells[$column].Ref)) {
                $entries[$key].Notes = $sheet.Comments[$cells[$column].Ref]
            }
        }
    }

    if (-not $hasBlocks) { return $null }

    # Zero cost with no usage means the month has not been billed yet.
    foreach ($entry in $entries.Values) {
        if ($entry.Cost -eq 0 -and (-not $entry.Usage)) { $entry.Cost = $null }
        if ($entry.Usage -eq 0 -and $null -eq $entry.Cost) { $entry.Usage = $null }
    }

    $bills = @($entries.Values | Where-Object { $null -ne $_.Cost -or $null -ne $_.Usage -or $_.Notes })

    return [pscustomobject]@{ Name = $sheet.Name; UsageUnit = $unit; Bills = $bills }
}

$workbook = Read-Workbook $XlsxPath
$utilities = @($workbook.Sheets | ForEach-Object { Read-UtilitySheet $_ $workbook.Shared } | Where-Object { $_ })

foreach ($utility in $utilities) {
    $total = ($utility.Bills | Where-Object { $null -ne $_.Cost } | Measure-Object -Property Cost -Sum).Sum
    Write-Host ("{0} [{1}]: {2} bills ({3} with notes), total cost {4:N2}" -f $utility.Name, $utility.UsageUnit, $utility.Bills.Count, @($utility.Bills | Where-Object Notes).Count, $total)
}

if ($DryRun) {
    Write-Host 'Dry run, nothing was sent.'
    return
}

$session = $null

if ($ApiKey) {
    # A request with an API key needs no antiforgery token or cookie session.
    $headers = @{ 'X-Api-Key' = $ApiKey }
}
else {
    $info = Invoke-RestMethod "$BaseUrl/api/app/info" -SessionVariable session -SkipCertificateCheck
    $headers = @{ ($info.antiforgeryTokenHeaderName ?? 'X-Csrf-Token') = $info.antiforgeryToken }
}

function Invoke-Api([string] $method, [string] $path, $body = $null) {
    $params = @{ Method = $method; Uri = "$BaseUrl$path"; Headers = $headers; SkipCertificateCheck = $true }
    if ($session) {
        $params.WebSession = $session
    }
    if ($null -ne $body) {
        $params.Body = ($body | ConvertTo-Json -Depth 6)
        $params.ContentType = 'application/json'
    }
    Invoke-RestMethod @params
}

# Invoke-RestMethod can return a JSON array as one object, so @(Invoke-Api ...) would wrap it. Assign first, then wrap.
$existingResponse = Invoke-Api GET '/api/utilities/all'
$existing = @($existingResponse)
$order = 10 * ($existing.Count + 1)
$colorIndex = $existing.Count

foreach ($utility in $utilities) {
    $match = $existing | Where-Object { $_.name -eq $utility.Name } | Select-Object -First 1

    if ($match) {
        $utility | Add-Member -NotePropertyName Id -NotePropertyValue $match.id
    }
    else {
        $saved = Invoke-Api POST '/api/utilities' @{
            id = 0; name = $utility.Name; usageUnit = $utility.UsageUnit
            color = $palette[$colorIndex++ % $palette.Count]; order = $order; isHidden = $false
        }
        $order += 10
        $utility | Add-Member -NotePropertyName Id -NotePropertyValue $saved.id
        Write-Host "Created utility $($utility.Name) (id $($saved.id))"
    }

    foreach ($yearGroup in ($utility.Bills | Group-Object Year)) {
        $items = @($yearGroup.Group | ForEach-Object {
                @{ utilityId = $utility.Id; month = $_.Month; cost = $_.Cost; usage = $_.Usage; notes = $_.Notes }
            })
        [void] (Invoke-Api POST '/api/utility-bills/year' @{ year = [int] $yearGroup.Name; bills = $items })
    }

    Write-Host "Imported $($utility.Bills.Count) bills for $($utility.Name)"
}

# Compare the stored yearly totals with the spreadsheet.
$report = Invoke-Api GET '/api/utility-bills/report/yearly'
$mismatches = 0

foreach ($utility in $utilities) {
    foreach ($yearGroup in ($utility.Bills | Group-Object Year)) {
        $expected = ($yearGroup.Group | Where-Object { $null -ne $_.Cost } | Measure-Object -Property Cost -Sum).Sum
        $yearReport = $report.years | Where-Object { $_.year -eq [int] $yearGroup.Name }
        $actual = ($yearReport.utilities | Where-Object { $_.utilityId -eq $utility.Id }).cost

        if ([math]::Abs([decimal] ($expected ?? 0) - [decimal] ($actual ?? 0)) -gt 0.005) {
            $mismatches++
            Write-Warning "$($utility.Name) $($yearGroup.Name): expected $expected but API has $actual"
        }
    }
}

if ($mismatches -eq 0) { Write-Host 'Verified: yearly totals match the spreadsheet.' -ForegroundColor Green }
else { Write-Error "$mismatches yearly totals do not match." }
