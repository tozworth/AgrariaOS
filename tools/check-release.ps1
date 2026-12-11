param([string]$GamePath = $env:GAME_PATH)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'AgrariaOS.csproj'
$manifest = Get-Content -LiteralPath (Join-Path $root 'manifest.json') -Raw | ConvertFrom-Json
$artifacts = [IO.Directory]::CreateDirectory((Join-Path $root '.artifacts')).FullName
$stage = Join-Path $artifacts ("release-check-" + [Guid]::NewGuid().ToString('N'))
$installed = [IO.Directory]::CreateDirectory((Join-Path $stage 'AgrariaOS')).FullName
$config = Join-Path $installed 'config.json'
Set-Content -LiteralPath $config -Value '{"PelicomOrder":{"42":["mining","mail"]}}'
$configHash = (Get-FileHash -LiteralPath $config).Hash

$properties = @('-p:EnableModDeploy=true', "-p:GameModsPath=$stage")
if ($GamePath) { $properties += "-p:GamePath=$GamePath" }
& dotnet build $project -c Release @properties
if ($LASTEXITCODE -ne 0) { throw "Staged build failed with exit code $LASTEXITCODE." }
if ((Get-FileHash -LiteralPath $config).Hash -ne $configHash) { throw 'Deployment changed the existing config.' }

$expected = @('AgrariaOS.dll', 'LICENSE', 'manifest.json')
$zipPath = Join-Path $root "dist/AgrariaOS $($manifest.Version).zip"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($zipPath)
try {
    $expectedEntries = $expected | ForEach-Object { "AgrariaOS/$_" }
    $difference = Compare-Object $expectedEntries $archive.Entries.FullName -CaseSensitive
    if ($difference) { throw "Unexpected ZIP contents in '$zipPath': $($difference | Out-String)" }
    foreach ($file in $expected) {
        $stream = $archive.GetEntry("AgrariaOS/$file").Open()
        try { $hash = (Get-FileHash -InputStream $stream).Hash }
        finally { $stream.Dispose() }
        if ($hash -ne (Get-FileHash -LiteralPath (Join-Path $installed $file)).Hash) {
            throw "ZIP and installed copies of '$file' differ."
        }
    }
} finally { $archive.Dispose() }

$installedManifest = Get-Content -LiteralPath (Join-Path $installed 'manifest.json') -Raw | ConvertFrom-Json
if ($installedManifest.Version -ne $manifest.Version -or $installedManifest.EntryDll -ne $manifest.EntryDll) {
    throw 'The release manifest differs from the source version or entry DLL.'
}

$resolvedGamePath = & dotnet msbuild $project @properties -getProperty:GamePath
if ($LASTEXITCODE -ne 0) { throw 'Could not resolve the game references for the checks.' }
$checks = Join-Path $PSScriptRoot 'checks/AgrariaOS.Checks.csproj'
& dotnet run --project $checks -c Release "-p:GamePath=$resolvedGamePath" "-p:StagedMod=$installed"
if ($LASTEXITCODE -ne 0) { throw "Behavior checks failed with exit code $LASTEXITCODE." }

# Leave failed fixtures for inspection. Remove only this run's staging directory.
$resolvedStage = (Resolve-Path -LiteralPath $stage).Path
if ((Split-Path -Parent $resolvedStage) -ne $artifacts) { throw "Unexpected staging path '$resolvedStage'." }
Remove-Item -LiteralPath $resolvedStage -Recurse -Force
Write-Host "Verified Agraria OS $($manifest.Version) ZIP, staged installation and config preservation."
