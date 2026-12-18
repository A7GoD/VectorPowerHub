# Run after building bin\VectorPowerHub.exe. Only an inactive, disposable plan is edited.
$ErrorActionPreference = 'Stop'
function Invoke-PowerCfg {
    $result = powercfg @args
    if ($LASTEXITCODE) { throw "powercfg $args failed" }
    $result
}
$exe = Join-Path $PSScriptRoot '..\bin\VectorPowerHub.exe'
$assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($exe))
$method = $assembly.GetType('PowerCoreEngine').GetMethod('ApplyHybridParking',
    [Reflection.BindingFlags]'NonPublic,Static')
$id = [guid]::NewGuid()
$path = [IO.Path]::Combine([IO.Path]::GetTempPath(), "$id.bin")
function Set-Eco([bool]$on) {
    if (!$method.Invoke($null, @($id, $on, $path))) { throw "Policy failed: Eco=$on" }
}
$active = Invoke-PowerCfg /getactivescheme
Invoke-PowerCfg /duplicatescheme SCHEME_CURRENT $id
try {
    $before = Invoke-PowerCfg /qh $id SUB_PROCESSOR
    Set-Eco $true
    Set-Eco $true
    $expected = @{
        HETEROPOLICY=4; HETEROINCREASETIME=6; HETERODECREASETIME=1
        HETEROINCREASETHRESHOLD=0; HETERODECREASETHRESHOLD=0; SOFTPARKLATENCY=5000
    }
    foreach ($alias in $expected.Keys) {
        $query = Invoke-PowerCfg /qh $id SUB_PROCESSOR $alias
        $values = @($query | Where-Object { $_ -match '0x\w+\s*$' } | Select-Object -Last 2)
        if ($values.Count -ne 2) { throw "Missing AC/DC values for $alias" }
        foreach ($line in $values) {
            if ([int]($line.Trim() -split '\s+')[-1] -ne $expected[$alias]) { throw "Mismatch: $alias" }
        }
    }
    Set-Eco $false
    $after = Invoke-PowerCfg /qh $id SUB_PROCESSOR
    if ((Test-Path $path) -or (Compare-Object $before $after -SyncWindow 0)) { throw 'Restore mismatch' }
    'Passed: repeated Eco application, AC/DC readback and full processor settings restoration.'
} finally {
    if ((Invoke-PowerCfg /getactivescheme) -match $id) { throw "Test plan $id unexpectedly active" }
    Invoke-PowerCfg /delete $id
    if ($active -ne (Invoke-PowerCfg /getactivescheme)) { throw 'Active plan changed' }
}
