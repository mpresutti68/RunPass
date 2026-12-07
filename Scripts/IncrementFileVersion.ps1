param(
    [Parameter(Mandatory = $true)]
    [string]$AssemblyInfoPath
)

if (-not (Test-Path -Path $AssemblyInfoPath)) {
    Write-Error "File non trovato: $AssemblyInfoPath"
    exit 1
}

$content = Get-Content -Path $AssemblyInfoPath -Raw -Encoding UTF8
$pattern = '\[assembly:\s*AssemblyFileVersion\("(\d+)\.(\d+)\.(\d+)\.(\d+)"\)\]'

if ($content -match $pattern) {
    $major = $matches[1]
    $minor = $matches[2]
    $build = $matches[3]
    $rev = [int]$matches[4] + 1
    $newAttr = "[assembly: AssemblyFileVersion(`"$major.$minor.$build.$rev`")]"
    $updated = [regex]::Replace($content, $pattern, $newAttr)
    Set-Content -Path $AssemblyInfoPath -Value $updated -NoNewline -Encoding UTF8
    Write-Host "AssemblyFileVersion aggiornata a $major.$minor.$build.$rev"
}
else {
    Write-Error "Attributo AssemblyFileVersion non trovato in $AssemblyInfoPath"
    exit 1
}
