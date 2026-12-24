param(
    [Alias('SPTPath')]
    [string] $TarkovDir = (Join-Path $PSScriptRoot '..\..\SPT 5'),
    [switch] $NoInstall
)

$ErrorActionPreference = 'Stop'
$client = Join-Path $PSScriptRoot 'Client\HideoutInteriors.csproj'

# One version in the project and the plugin.
$version = ([xml](Get-Content $client)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$pluginVersion = (Select-String -Path (Join-Path $PSScriptRoot 'Client\Plugin.cs') -Pattern 'Version = "([^"]+)"').Matches[0].Groups[1].Value
if ($version -ne $pluginVersion) { throw "Versions differ: csproj $version, Plugin.cs $pluginVersion." }

# A browser still running (from a game that's open) holds its files: closed so they can be replaced.
if (-not $NoInstall) { Get-Process HideoutBrowser -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue }

$userDotnet = Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet\dotnet.exe'
$dotnet = if (Test-Path $userDotnet) { $userDotnet } else { 'dotnet' }
$deploy = (-not $NoInstall).ToString().ToLower()
& $dotnet build $client -c Release "-p:TarkovDir=$([IO.Path]::GetFullPath($TarkovDir))" "-p:DeployToGame=$deploy" --nologo
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
