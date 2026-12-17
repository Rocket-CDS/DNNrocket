$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Add-Type -Path (Join-Path $root 'RocketTools\API\PrebuildExportStatus.cs')
$cases = @(
    @{ State=0; Error=''; Archive=$false; Expected='queued' },
    @{ State=1; Error=''; Archive=$false; Expected='running' },
    @{ State=2; Error=''; Archive=$false; Expected='running' },
    @{ State=3; Error=''; Archive=$false; Expected='running' },
    @{ State=4; Error=''; Archive=$true; Expected='true' },
    @{ State=4; Error=''; Archive=$false; Expected='false: Export archive not found.' },
    @{ State=5; Error='DNN failed'; Archive=$false; Expected='false: DNN failed' },
    @{ State=-1; Error='Interrupted'; Archive=$false; Expected='false: Interrupted' },
    @{ State=99; Error=''; Archive=$false; Expected='false: Unknown export status.' }
)
foreach ($case in $cases) {
    $actual = [RocketTools.API.PrebuildExportStatus]::Format($case.State, $case.Error, $case.Archive)
    if ($actual -cne $case.Expected) { throw "State $($case.State): expected '$($case.Expected)', got '$actual'" }
}
foreach ($state in @(-1, 5)) {
    if (-not [RocketTools.API.PrebuildExportStatus]::RediscoverLatest($state)) { throw "Failure state $state not rediscovered" }
}
foreach ($state in @(0, 1, 2, 3, 4)) {
    if ([RocketTools.API.PrebuildExportStatus]::RediscoverLatest($state)) { throw "Nonfailure state $state rediscovered as failure" }
}
if ([RocketTools.API.PrebuildExportStatus]::SchedulerError($true, $true, $true)) { throw 'Healthy scheduler reported disabled' }
if ([RocketTools.API.PrebuildExportStatus]::SchedulerError($false, $true, $true) -notlike '*DNN scheduling is disabled*') { throw 'Global scheduler disabled not detected' }
if ([RocketTools.API.PrebuildExportStatus]::SchedulerError($true, $false, $false) -notlike '*missing or disabled*') { throw 'Missing schedule not detected' }
if ([RocketTools.API.PrebuildExportStatus]::SchedulerError($true, $true, $false) -notlike '*missing or disabled*') { throw 'Disabled schedule not detected' }
$packages = @('RocketCDS','RocketCDSupgrade','RocketCDSrazor','RocketCDSrazorupgrade')
foreach ($name in $packages) {
    [xml]$manifest = Get-Content -Raw (Join-Path $root "$name.dnn")
    [xml]$pack = Get-Content -Raw (Join-Path $root "$name.dnnpack")
    $scripts = @($manifest.dotnetnuke.packages.package[0].components.component | Where-Object { $_.type -eq 'Script' } | ForEach-Object { $_.scripts.script.name })
    if ($scripts -notcontains '01.09.01.SqlDataProvider') { throw "$name manifest missing existing upgrade script" }
    if (@($pack.root.file | Where-Object { $_.include -eq 'true' } | ForEach-Object { $_.value }) -notcontains '\API\Installation\01.09.01.SqlDataProvider') { throw "$name pack missing existing upgrade script" }
    if ($scripts -contains '01.09.04.SqlDataProvider') { throw "$name manifest includes removed prebuild table script" }
    if (@($pack.root.file | Where-Object { $_.include -eq 'true' } | ForEach-Object { $_.value }) -contains '\API\Installation\01.09.04.SqlDataProvider') { throw "$name pack includes removed prebuild table script" }
}
[xml]$manifest = Get-Content -Raw (Join-Path $root 'DNNrocketAPI.dnn')
[xml]$pack = Get-Content -Raw (Join-Path $root 'DNNrocket.dnnpack')
$scripts = @($manifest.dotnetnuke.packages.package[0].components.component | Where-Object { $_.type -eq 'Script' } | ForEach-Object { $_.scripts.script.name })
if ($scripts -contains '01.09.04.SqlDataProvider') { throw 'DNNrocketAPI manifest includes removed prebuild table script' }
if (@($pack.root.file | Where-Object { $_.include -eq 'true' } | ForEach-Object { $_.value }) -contains '\API\Installation\01.09.04.SqlDataProvider') { throw 'DNNrocket pack includes removed prebuild table script' }
if (Test-Path (Join-Path $root 'API\Installation\01.09.04.SqlDataProvider')) { throw 'Removed prebuild table script still exists' }
Write-Output 'PASS: status, failure rediscovery, scheduler availability and five package configurations'
