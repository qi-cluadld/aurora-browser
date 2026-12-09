param(
    [string]$Wix = "wix"
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$publish = Join-Path $root "publish"

if (-not (Test-Path $publish)) {
    throw "找不到发布目录：$publish。请先执行 dotnet publish。"
}

Push-Location $PSScriptRoot
try {
    & $Wix build Product.wxs -o (Join-Path $root "AuroraCef-2.0.0-x64.msi")
    if ($LASTEXITCODE -ne 0) {
        throw "WiX build failed: $LASTEXITCODE"
    }
    Write-Host "MSI: $(Join-Path $root 'AuroraCef-2.0.0-x64.msi')"
}
finally {
    Pop-Location
}
