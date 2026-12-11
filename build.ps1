param(
    [switch]$Install,
    [string]$GamePath = $env:GAME_PATH,
    [switch]$Launch
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'AgrariaOS.csproj'
$properties = @('-p:Configuration=Release')
if ($GamePath) { $properties += "-p:GamePath=$GamePath" }
$buildArgs = @('build', $project) + $properties
if ($Install -or $Launch) { $buildArgs += '-p:EnableModDeploy=true' }
& dotnet @buildArgs
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE." }

if ($Launch) {
    # Ask MSBuild for the same game path used by the mod build package.
    $resolvedGamePath = & dotnet msbuild $project @properties -getProperty:GamePath
    if ($LASTEXITCODE -ne 0) { throw "Game path lookup failed with exit code $LASTEXITCODE." }
    $resolvedGamePath = ($resolvedGamePath -join [Environment]::NewLine).Trim()
    $launcher = if ($env:OS -eq 'Windows_NT') { 'StardewModdingAPI.exe' } else { 'StardewModdingAPI' }
    $smapiPath = Join-Path $resolvedGamePath $launcher
    if (!(Test-Path -LiteralPath $smapiPath -PathType Leaf)) {
        throw "SMAPI launcher not found at '$smapiPath'. Specify the game folder with -GamePath."
    }
    Start-Process -FilePath $smapiPath -WorkingDirectory $resolvedGamePath
}
