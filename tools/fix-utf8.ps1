# Repairs .cs files that contain mixed valid-UTF8 + stray cp1252 bytes
# (from earlier Set-Content patches): valid UTF-8 sequences pass through;
# invalid bytes are mapped through cp1252 and re-encoded as UTF-8.
$ErrorActionPreference = 'Stop'
$cp1252 = [System.Text.Encoding]::GetEncoding(1252)
$utf8Strict = New-Object System.Text.UTF8Encoding($false, $true)

function Test-Utf8Seq([byte[]]$b, [int]$i, [int]$len) {
    # returns sequence length if a valid UTF-8 sequence starts at i, else 0
    $first = $b[$i]
    $need = if ($first -lt 0x80) { 1 }
            elseif ($first -ge 0xC2 -and $first -lt 0xE0) { 2 }
            elseif ($first -ge 0xE0 -and $first -lt 0xF0) { 3 }
            elseif ($first -ge 0xF0 -and $first -lt 0xF5) { 4 }
            else { 0 }
    if ($need -eq 0 -or $i + $need -gt $len) { return 0 }
    for ($k = 1; $k -lt $need; $k++) {
        if (($b[$i + $k] -band 0xC0) -ne 0x80) { return 0 }
    }
    return $need
}

$fixed = @()
Get-ChildItem 'D:\Workspace2\OpenLogix5000\src' -Recurse -Filter '*.cs' | ForEach-Object {
    $bytes = [System.IO.File]::ReadAllBytes($_.FullName)
    $valid = $true
    try { $null = $utf8Strict.GetString($bytes) } catch { $valid = $false }
    if ($valid) { return }  # already valid
    $out = New-Object System.Collections.Generic.List[byte]
    $i = 0
    while ($i -lt $bytes.Length) {
        $n = Test-Utf8Seq $bytes $i $bytes.Length
        if ($n -gt 0) {
            for ($k = 0; $k -lt $n; $k++) { $out.Add($bytes[$i + $k]) }
            $i += $n
        } else {
            $ch = $cp1252.GetString($bytes, $i, 1)
            $enc = [System.Text.Encoding]::UTF8.GetBytes($ch)
            $out.AddRange($enc)
            $i += 1
        }
    }
    [System.IO.File]::WriteAllBytes($_.FullName, $out.ToArray())
    $fixed += $_.FullName
}
if ($fixed.Count -eq 0) { "all .cs files already valid UTF-8" }
else { "fixed:"; $fixed | ForEach-Object { "  $_" } }