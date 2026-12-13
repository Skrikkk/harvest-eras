# 261213 AMD#1
param([switch]$Export)
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
    $file = Join-Path $env:TEMP ('HarvestVerify-' + [guid]::NewGuid() + '.exe')
    & $compiler /nologo /codepage:65001 /r:System.Web.Extensions.dll "/out:$file" Assets\Scripts\RiceRules.cs Assets\Scripts\FarmState.cs Assets\Scripts\RiceTable.cs Verification\Verify.cs
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    if ($Export) { & $file --export } else { & $file }
    if ($LASTEXITCODE) { throw 'Regression failed' }
    Remove-Item -LiteralPath $file
} finally { Pop-Location }
