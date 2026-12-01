param(
    [string]$Configuration = 'Release',
    [string]$GameDir = $env:DOW4_GAME_DIR
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($GameDir)) {
    throw 'Set -GameDir or the DOW4_GAME_DIR environment variable to the folder containing DawnOfWar4.exe.'
}

$GameDir = (Resolve-Path -LiteralPath $GameDir).Path
$exe = Join-Path $GameDir 'DawnOfWar4.exe'
if (-not (Test-Path -LiteralPath $exe)) {
    throw "DawnOfWar4.exe was not found in '$GameDir'. Point GameDir at the inner DawnOfWar4 folder."
}

$project = Join-Path $PSScriptRoot 'DOWDebugMenu.csproj'
$output = Join-Path $PSScriptRoot "bin\$Configuration\net6.0\DOWDebugMenu.dll"
$destination = Join-Path $GameDir 'BepInEx\plugins\DOWDebugMenu'

dotnet build $project -c $Configuration "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE."
}

if (-not (Test-Path -LiteralPath $output)) {
    throw "Build output not found: $output"
}

New-Item -ItemType Directory -Path $destination -Force | Out-Null
try {
    Copy-Item -LiteralPath $output -Destination $destination -Force
} catch {
    throw "Close Dawn of War IV first, then rerun deploy.ps1. The game currently has the plugin DLL locked. Details: $($_.Exception.Message)"
}
Write-Host "Deployed to $destination"
