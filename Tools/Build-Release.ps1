param(
    [string]$Version,
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$root = Split-Path $PSScriptRoot -Parent
$storeVersion = (Get-Content -LiteralPath (Join-Path $root 'version.txt') -Raw).Trim()
if (!$Version) {
    $Version = $storeVersion
}
if ($Version -ne $storeVersion) {
    throw "Release version $Version does not match version.txt ($storeVersion)"
}
if (-not $env:NUGET_PACKAGES -and (Test-Path 'H:\DevTools\nuget')) {
    $env:NUGET_PACKAGES = 'H:\DevTools\nuget'
}
$outDir = Join-Path $root 'Release'
$stageRoot = Join-Path $outDir 'staging'

function Invoke-Build([string]$project) {
    Write-Output "build $project"
    dotnet build $project -c Release -v q -nologo | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "build failed: $project"
    }
}

function Copy-Folder([string]$from, [string]$to, [string[]]$skipFolders, [string[]]$skipFiles) {
    $arguments = @($from, $to, '/MIR', '/NJH', '/NJS', '/NFL', '/NDL', '/NP')
    if ($skipFolders.Count -gt 0) {
        $arguments += '/XD'
        $arguments += $skipFolders
    }
    if ($skipFiles.Count -gt 0) {
        $arguments += '/XF'
        $arguments += $skipFiles
    }
    robocopy @arguments | Out-Null
    if ($LASTEXITCODE -ge 8) {
        throw "robocopy failed: $from (exit $LASTEXITCODE)"
    }
    $global:LASTEXITCODE = 0
}

function New-Folder([string]$path) {
    if (-not (Test-Path $path)) {
        New-Item -ItemType Directory -Path $path | Out-Null
    }
    return $path
}

function New-Zip([string]$stage, [string]$zipName) {
    $zip = Join-Path $outDir $zipName
    if (Test-Path $zip) {
        $old = Join-Path $outDir 'old'
        New-Folder $old | Out-Null
        Move-Item $zip (Join-Path $old ((Get-Date -Format 'yyyy-MM-dd_HHmmss') + '_' + $zipName)) -Force
    }
    $archive = [System.IO.Compression.ZipFile]::Open($zip, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        $start = (Get-Item $stage).FullName.TrimEnd('\').Length + 1
        foreach ($file in Get-ChildItem $stage -Recurse -File) {
            $name = $file.FullName.Substring($start).Replace('\', '/')
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $name, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    } finally {
        $archive.Dispose()
    }
    $hash = (Get-FileHash $zip -Algorithm SHA256).Hash
    $size = [math]::Round((Get-Item $zip).Length / 1MB, 1)
    Write-Output ("{0}  {1} MB  SHA256 {2}" -f $zipName, $size, $hash)
}

if (Test-Path $stageRoot) {
    $oldStage = Join-Path $outDir ('old\staging_' + (Get-Date -Format 'yyyy-MM-dd_HHmmss'))
    New-Folder (Split-Path $oldStage -Parent) | Out-Null
    Move-Item $stageRoot $oldStage
}
New-Folder $stageRoot | Out-Null

if (-not $SkipBuild) {
    Invoke-Build (Join-Path $root 'Server\ExpansionStore\ExpansionStore.Server.csproj')
    Invoke-Build (Join-Path $root 'Server\ExpansionStoreCompatibility\ExpansionStore.Compatibility.csproj')
    Invoke-Build (Join-Path $root 'Client\ExpansionStore\ExpansionStore.csproj')
    Invoke-Build (Join-Path $root 'Client\ExpansionStore.Browser\ExpansionStore.Browser.csproj')
}

$store = New-Folder (Join-Path $stageRoot 'ExpansionStore')
$plugin = New-Folder (Join-Path $store 'BepInEx\plugins\ExpansionStore')
Copy-Item (Join-Path $root 'Client\ExpansionStore\bin\Release\ExpansionStore.dll') $plugin
Copy-Folder (Join-Path $root 'Client\ExpansionStore\Assets\Expansions5\stream') (Join-Path $plugin 'audio') @() @()

$browser = New-Folder (Join-Path $plugin 'Browser')
Copy-Item (Join-Path $root 'Client\ExpansionStore.Browser\bin\Release\ExpansionStore.Browser.dll') $browser
Copy-Item (Join-Path $root 'Client\ExpansionStore\Assets\Animation_Karuseli.webm') $browser

$server = New-Folder (Join-Path $store 'SPT_Runtime\user\mods\ExpansionStore')
$serverBuild = Join-Path $root 'Server\ExpansionStore\bin\Release'
Copy-Item (Join-Path $serverBuild 'ExpansionStore.Server.dll') $server
Copy-Item (Join-Path $serverBuild 'ExpansionStore.Api.dll') $server
Copy-Item (Join-Path $root 'Server\ExpansionStore\config.json') $server
$storeSource = Join-Path $root 'Server\ExpansionStore\store'
$ownContent = @('extensions\kits', 'extensions\hideout', 'extensions\_example', 'weapons')
$skippedStoreFolders = @('data', 'exports')
foreach ($folder in $ownContent) {
    $skippedStoreFolders += Join-Path $storeSource $folder
}
Copy-Folder $storeSource (Join-Path $server 'store') $skippedStoreFolders @('import-report.md')
foreach ($folder in $ownContent) {
    if (Test-Path (Join-Path $server "store\$folder")) {
        throw "store\$folder is in the release, local content and the example are excluded"
    }
}
Copy-Folder (Join-Path $root 'Server\ExpansionStore\wwwroot') (Join-Path $server 'wwwroot') @() @()
Copy-Folder (Join-Path $root 'Server\ExpansionStore\tarcoin') (Join-Path $server 'tarcoin') @() @()
Copy-Folder (Join-Path $root 'Server\ExpansionStore\bundles') (Join-Path $server 'bundles') @() @()

$compatibility = New-Folder (Join-Path $store 'SPT_Runtime\user\mods\ExpansionStoreCompatibility')
Copy-Item (Join-Path $root 'Server\ExpansionStoreCompatibility\bin\Release\ExpansionStore.Compatibility.dll') $compatibility

$config = Get-Content (Join-Path $server 'config.json') -Raw | ConvertFrom-Json
if ($config.debugGrantEnabled -ne $false) {
    throw 'config.json has debugGrantEnabled on - switch it off before a release'
}
if ($config.loadExampleExtension -ne $false) {
    throw 'config.json has loadExampleExtension on - switch it off before a release'
}

New-Zip $store "ExpansionStore-$Version.zip"
Write-Output 'VirusTotal takes files up to 650 MB.'
