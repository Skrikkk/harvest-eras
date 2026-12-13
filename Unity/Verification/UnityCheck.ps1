# 261213 AMD#1
param([Parameter(Mandatory=$true)][string]$UnityExe,[switch]$Build)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$editor = (Resolve-Path -LiteralPath $UnityExe).Path
$log = Join-Path $env:TEMP ('HarvestUnity-' + [guid]::NewGuid() + '.log')
$method = if ($Build) { 'HarvestEras.EditorTools.RiceBuild.Windows' } else { 'HarvestEras.EditorTools.RiceBuild.CheckProject' }
$arguments = @('-batchmode','-quit','-projectPath',('"' + $root + '"'),'-buildTarget','Win64','-executeMethod',$method,'-logFile',('"' + $log + '"'))
$p = Start-Process -FilePath $editor -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
Write-Output "Unity log: $log"
if ($p.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch '16 baseline plans passed.' -Quiet)) {
    throw "Unity check did not finish. Check the log for license, import, scene or compile errors."
}
if ($Build -and !(Test-Path -LiteralPath (Join-Path $root 'Builds/Win64/HarvestEras.exe'))) {throw 'No player executable'}
Write-Output 'Unity verification passed.'
