<#
.SYNOPSIS
  Kiem tra khong co emoji trong ma nguon va tai lieu giao dien (ban PowerShell cua check-no-emoji.sh).
.PARAMETER Paths
  Cac thu muc can quet. Mac dinh: frontend/src, backend/app, docs (tinh tu thu muc goc repo).
.NOTES
  Thoat 0 neu sach, 1 neu thay emoji. Ky tu nhu "->" (U+2192) KHONG bi coi la emoji.
  File nay chi chua ASCII: dung [char]0x... thay cho ky tu that hoac chuoi escape,
  vi PowerShell 5.1 doc file khong co BOM theo bang ma ANSI.
#>
param(
    [string[]]$Paths = @('frontend/src', 'backend/app', 'docs')
)

$ErrorActionPreference = 'Stop'
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot '..\..')

# Emoji ngoai BMP U+1F000-1FBFF: cap thay the (high D83C-D83E, low DC00-DFFF).
$astral = '[' + [char]0xD83C + '-' + [char]0xD83E + '][' + [char]0xDC00 + '-' + [char]0xDFFF + ']'
# Emoji trong BMP: U+2600-27BF, U+2B50, U+2B06, bo chon bieu tuong U+FE0F, noi ZWJ U+200D.
$bmp = '[' + [char]0x2600 + '-' + [char]0x27BF + [char]0x2B50 + [char]0x2B06 + [char]0xFE0F + [char]0x200D + ']'
$pattern = [regex]($astral + '|' + $bmp)

$textExtensions = @('.py', '.tsx', '.jsx', '.js', '.ts', '.css', '.scss', '.html', '.json', '.md',
    '.yml', '.yaml', '.xml', '.csproj', '.props', '.txt', '.sql', '.sh', '.ps1', '.svg')
$excludedDirs = '[\\/](__pycache__|node_modules|\.venv)[\\/]'

$found = $false
foreach ($path in $Paths) {
    $full = if ([System.IO.Path]::IsPathRooted($path)) { $path } else { Join-Path $repoRoot $path }
    if (-not (Test-Path $full -PathType Container)) {
        Write-Host "Bo qua (khong ton tai): $path"
        $found = $true
        continue
    }

    $files = Get-ChildItem -Path $full -Recurse -File |
        Where-Object { $textExtensions -contains $_.Extension.ToLowerInvariant() -and $_.FullName -notmatch $excludedDirs }

    foreach ($file in $files) {
        $lines = [System.IO.File]::ReadAllLines($file.FullName, [System.Text.Encoding]::UTF8)
        for ($i = 0; $i -lt $lines.Length; $i++) {
            if ($pattern.IsMatch($lines[$i])) {
                Write-Host ("{0}:{1}: {2}" -f $file.FullName, ($i + 1), $lines[$i].Trim())
                $found = $true
            }
        }
    }
}

if ($found) {
    Write-Host 'LOI: tim thay emoji o tren. Hay dung Lucide (xem docs/ux/icon-guidelines.md).'
    exit 1
}

Write-Host ("OK: khong co emoji trong: " + ($Paths -join ' '))
exit 0
