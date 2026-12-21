<#
.SYNOPSIS
  Removes camera snapshots that repeat the snapshot before them, along with their thumbnails.

.DESCRIPTION
  For each camera folder, snapshots are ordered by the timestamp in their file name. When a snapshot is byte for byte the
  same as the one before it, it is removed. The first of each run is kept. The same image appearing again later, after a
  different one, is kept too.

  Run with -WhatIf first to see the counts without changing anything. Running it again is safe.

.PARAMETER OriginalsPath
  The folder that holds one folder of snapshots for each camera.

.PARAMETER ThumbnailsPath
  The thumbnail cache (CameraSnapshots:ThumbnailCachePath in the app settings).

.PARAMETER MoveTo
  Move the files here instead of deleting them, into "originals" and "thumbnails" folders.

.EXAMPLE
  ./removeDuplicateSnapshots.ps1 -OriginalsPath D:\CameraSnapshots -ThumbnailsPath D:\cache\snapshot-thumbnails -WhatIf -Verbose
#>
[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
  [Parameter(Mandatory = $true)]
  [string] $OriginalsPath,

  [Parameter(Mandatory = $true)]
  [string] $ThumbnailsPath,

  [ValidateNotNullOrEmpty()]
  [string] $MoveTo
)

$ErrorActionPreference = 'Stop'

# The extensions and timestamp format that the app reads. See CameraHelpers.cs.
$extensions = '.jpg', '.jpeg', '.png', '.webp'
$timestampPattern = '\d{8}_\d{6}'

# Ends with a separator, so one path starting with another means the folder is inside it.
function Get-FullFolderPath([string] $path) {
  $fullPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($path)
  return $fullPath.TrimEnd('\', '/') + [System.IO.Path]::DirectorySeparatorChar
}

function Test-FolderOverlap([string] $first, [string] $second) {
  $ignoreCase = [System.StringComparison]::OrdinalIgnoreCase
  return $first.StartsWith($second, $ignoreCase) -or $second.StartsWith($first, $ignoreCase)
}

function Get-SnapshotTimestamp([System.IO.FileInfo] $file) {
  return [regex]::Match($file.Name, $timestampPattern).Value
}

# Not Get-FileHash: in Windows PowerShell it prints a "What if" line for every file when the script runs with -WhatIf.
function Get-ContentHash([System.IO.FileInfo] $file) {
  $stream = $file.OpenRead()
  $sha = [System.Security.Cryptography.SHA256]::Create()

  try {
    return [System.BitConverter]::ToString($sha.ComputeHash($stream))
  } finally {
    $sha.Dispose()
    $stream.Dispose()
  }
}

function Get-DuplicateSnapshot([System.IO.DirectoryInfo] $cameraFolder) {
  $files = @(Get-ChildItem -LiteralPath $cameraFolder.FullName -File |
      Where-Object { $extensions -contains $_.Extension.ToLowerInvariant() -and (Get-SnapshotTimestamp $_) } |
      Sort-Object -Property @{ Expression = { Get-SnapshotTimestamp $_ } }, Name)

  if (@($files | Where-Object { $_.Name -like '*_thumb-*' }).Count -gt 0) {
    throw "$($cameraFolder.FullName) holds thumbnails. Check that the two paths aren't swapped."
  }

  $kept = $null
  $keptHash = $null
  $duplicateCount = 0

  foreach ($file in $files) {
    # Only files of the same size can match, so most are never read.
    if ($kept -and $file.Length -eq $kept.Length) {
      if (-not $keptHash) {
        $keptHash = Get-ContentHash $kept
      }

      $hash = Get-ContentHash $file

      if ($hash -eq $keptHash) {
        $duplicateCount++
        [pscustomobject]@{ Camera = $cameraFolder.Name; File = $file; Kept = $kept }
        continue
      }

      $kept = $file
      $keptHash = $hash
      continue
    }

    $kept = $file
    $keptHash = $null
  }

  Write-Host "$($cameraFolder.Name): $($files.Count) snapshots, $duplicateCount duplicates"
}

function Remove-SnapshotFile([System.IO.FileInfo] $file, [string] $kind) {
  if (-not $MoveTo) {
    Remove-Item -LiteralPath $file.FullName
    return
  }

  $destination = Join-Path (Join-Path $MoveTo $kind) $file.Directory.Name
  New-Item -ItemType Directory -Path $destination -Force | Out-Null
  # A thumbnail can be made again after a run that stopped partway, so it may replace the one already moved. An original
  # never replaces another.
  Move-Item -LiteralPath $file.FullName -Destination $destination -Force:($kind -eq 'thumbnails')
}

$OriginalsPath = Get-FullFolderPath $OriginalsPath
$ThumbnailsPath = Get-FullFolderPath $ThumbnailsPath

foreach ($path in $OriginalsPath, $ThumbnailsPath) {
  if (-not (Test-Path -LiteralPath $path -PathType Container)) {
    throw "Folder not found: $path"
  }
}

if ($MoveTo) {
  $MoveTo = Get-FullFolderPath $MoveTo

  # Moving into a source folder would leave files where they are while reporting them as moved.
  foreach ($kind in 'originals', 'thumbnails') {
    $target = Get-FullFolderPath (Join-Path $MoveTo $kind)

    if ((Test-FolderOverlap $target $OriginalsPath) -or (Test-FolderOverlap $target $ThumbnailsPath)) {
      throw "MoveTo can't overlap the originals or thumbnails: $target"
    }
  }
}

$cameraFolders = @(Get-ChildItem -LiteralPath $OriginalsPath -Directory)

if ($cameraFolders.Count -eq 0) {
  throw "No camera folders in $OriginalsPath"
}

$duplicates = @($cameraFolders | ForEach-Object { Get-DuplicateSnapshot $_ })

if ($duplicates.Count -eq 0) {
  Write-Host 'No duplicates to remove.'
  return
}

# Thumbnail names start with the original's name without its extension.
$thumbnails = @{}
Get-ChildItem -LiteralPath $ThumbnailsPath -File -Recurse -Filter '*_thumb-*' | ForEach-Object {
  $baseName = $_.Name -replace '_thumb-.*$'

  if (-not $thumbnails.ContainsKey($baseName)) {
    $thumbnails[$baseName] = New-Object System.Collections.Generic.List[System.IO.FileInfo]
  }

  $thumbnails[$baseName].Add($_)
}

$thumbnailCount = 0

foreach ($duplicate in $duplicates) {
  Write-Verbose "$($duplicate.Camera): $($duplicate.File.Name) repeats $($duplicate.Kept.Name)"
  $thumbnailCount += @($thumbnails[$duplicate.File.BaseName] | Where-Object { $_ }).Count
}

$summary = "$($duplicates.Count) originals and $thumbnailCount thumbnails"
$action = if ($MoveTo) { "Move to $MoveTo" } else { 'Delete' }

if (-not $PSCmdlet.ShouldProcess($summary, $action)) {
  return
}

foreach ($duplicate in $duplicates) {
  # Thumbnails first. If the run stops partway, the original is still there, so the next run finds the pair again.
  foreach ($thumbnail in $thumbnails[$duplicate.File.BaseName]) {
    if ($thumbnail) {
      Remove-SnapshotFile $thumbnail 'thumbnails'
    }
  }

  Remove-SnapshotFile $duplicate.File 'originals'
}

$result = if ($MoveTo) { "moved $summary to $MoveTo" } else { "deleted $summary" }
Write-Host "Done: $result."
