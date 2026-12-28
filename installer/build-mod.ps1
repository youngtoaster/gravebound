param([string]$TmlDir = $env:TML_DIR)
$ErrorActionPreference = "Stop"
$repo = Split-Path -Parent $PSScriptRoot
if ((Split-Path $repo -Leaf) -cne 'Gravebound') {
    throw 'Rename the extracted source directory to Gravebound first. Its name is the internal mod ID.'
}
if (-not $TmlDir) {
    $steam = (Get-ItemProperty -Path 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    $libraries = @($steam, "${env:ProgramFiles(x86)}\Steam") | Where-Object { $_ }
    if ($steam -and (Test-Path "$steam\steamapps\libraryfolders.vdf")) {
        $libraries = @($libraries) + @(Get-Content "$steam\steamapps\libraryfolders.vdf" | ForEach-Object {
            if ($_ -match '"path"\s+"([^"]+)"') { $Matches[1].Replace('\\','\') }
        })
    }
    foreach ($library in $libraries) {
        $candidate = Join-Path $library 'steamapps\common\tModLoader'
        if (Test-Path "$candidate\tModLoader.dll") { $TmlDir = $candidate; break }
    }
}
if (-not $TmlDir -or -not (Test-Path "$TmlDir\tModLoader.dll")) {
    throw 'Install and launch tModLoader first, or set TML_DIR to its installation directory.'
}
$dotnet = Get-ChildItem "$TmlDir\dotnet" -Recurse -Filter dotnet.exe -File -ErrorAction SilentlyContinue |
    Where-Object { Test-Path (Join-Path $_.DirectoryName 'shared\Microsoft.NETCore.App\8.*') } |
    Select-Object -First 1 -ExpandProperty FullName
if (-not $dotnet) { $dotnet = (Get-Command dotnet.exe -ErrorAction Stop).Source }
$dist = Join-Path $repo 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$temp = Join-Path ([System.IO.Path]::GetTempPath()) ("GraveboundBuild-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null
$originalPath = $env:Path
Push-Location $TmlDir
try {
    # Direct builds skip the launcher's setup for native image processing.
    $env:Path = "$(Join-Path $TmlDir 'Libraries\Native\Windows');$originalPath"
    & $dotnet tModLoader.dll -server -build $repo -tmlsavedirectory $temp
    if ($LASTEXITCODE -ne 0) { throw "tModLoader returned $LASTEXITCODE." }
    $file = Join-Path $temp 'Mods\Gravebound.tmod'
    if (-not (Test-Path $file)) { throw 'Build finished without creating a mod package.' }
    Copy-Item -LiteralPath $file -Destination $dist -Force
    Write-Host "Saved $dist\Gravebound.tmod" -ForegroundColor Green
}
finally {
    $env:Path = $originalPath
    Pop-Location
    Remove-Item -LiteralPath $temp -Recurse -Force
}
