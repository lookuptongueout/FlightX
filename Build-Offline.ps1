param(
    [string]$UnityData="C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Data",
    [string]$KslApi="$env:USERPROFILE\Downloads\FULLYFUNCTIONALF35\dev files\ksl_sdk-master\ksl_sdk_1.0.5\ksl_sdk_1.0.5\API\KSL.API.dll",
    [string]$GameManaged="C:\Program Files (x86)\Steam\steamapps\common\CarX Drift Racing Online\Drift Racing Online_Data\Managed"
)
$ErrorActionPreference="Stop"
$sdk="$UnityData\DotNetSdk"
Push-Location $PSScriptRoot
$oldApp=$env:APPDATA
$oldHome=$env:DOTNET_CLI_HOME
$oldRoot=$env:DOTNET_ROOT
try{
$env:APPDATA="$pwd\.build"
$ErrorActionPreference="Stop"
$env:DOTNET_CLI_HOME="$pwd\.build"
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE="1"
$env:DOTNET_CLI_TELEMETRY_OPTOUT="1"
$env:DOTNET_NOLOGO="1"
$env:DOTNET_ROOT=$sdk
$api=$KslApi
$managed=$GameManaged
$mono="$sdk\..\MonoBleedingEdge\lib\mono\4.7.2-api"
foreach($p in 'Source\DriftFlight.CarX.csproj','Tests\EngineTest.csproj'){
& "$sdk\dotnet.exe" build $p -c Release --configfile Tools\offline.config "-p:KslApi=$api" "-p:GameManaged=$managed" "-p:CustomAfterMicrosoftCommonTargets=$pwd\Tools\offline.targets" -p:AutomaticallyUseReferenceAssemblyPackages=false -p:UseSharedCompilation=false "-p:MonoRef=$mono" -v:q
if($LASTEXITCODE){throw "Build failure"}}
& "$sdk\dotnet.exe" Tests\bin\Release\net8.0\EngineTest.dll --packed "$pwd\Source\bin\Release\net472\FlightX.CarX.dll" | Set-Content EngineResults.log -Encoding UTF8
Get-Content EngineResults.log -Tail 4
(Select-String -Path EngineResults.log -Pattern '^PASS').Count
if($LASTEXITCODE){throw "Test failed"}
& "$sdk\dotnet.exe" build InputTests\InputTests.csproj -c Release --configfile Tools\offline.config -p:UseSharedCompilation=false -v:q
if($LASTEXITCODE){throw 'Input tests did not build'}
& "$sdk\dotnet.exe" InputTests\bin\Release\net8.0\InputTests.dll | Tee-Object -FilePath InputResults.log
if($LASTEXITCODE){throw 'Input test failed'}
& "$sdk\dotnet.exe" build AudioTests\AudioTests.csproj -c Release --configfile Tools\offline.config -p:UseSharedCompilation=false -v:q
if($LASTEXITCODE){throw 'Audio tests did not build'}
& "$sdk\dotnet.exe" AudioTests\bin\Release\net8.0\AudioTests.dll | Tee-Object -FilePath AudioResults.log
if($LASTEXITCODE){throw 'Audio test failed'}
}finally{
    Pop-Location
    $env:APPDATA=$oldApp
    $env:DOTNET_CLI_HOME=$oldHome
    $env:DOTNET_ROOT=$oldRoot
}
