$ErrorActionPreference = "Stop"
$repo = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $repo "dist"
New-Item -ItemType Directory -Path $dist -Force | Out-Null

$tmod = Join-Path $dist "Gravebound.tmod"
if (-not (Test-Path $tmod)) {
    throw "Missing $tmod — run 'dotnet build Gravebound.csproj -c Release' first."
}

python (Join-Path $PSScriptRoot "make_ico.py")
if ($LASTEXITCODE -ne 0) { throw "Icon generation failed." }

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "Could not find .NET Framework 4.x csc.exe at $csc" }

$outExe = Join-Path $dist "Gravebound-Setup.exe"
& $csc /nologo /target:winexe /optimize+ /platform:anycpu `
    "/out:$outExe" `
    "/win32icon:$(Join-Path $PSScriptRoot 'Gravebound.ico')" `
    "/resource:$tmod,Gravebound.tmod" `
    "/resource:$(Join-Path $PSScriptRoot 'banner.png'),banner.png" `
    /reference:System.Windows.Forms.dll `
    /reference:System.Drawing.dll `
    /reference:System.Web.Extensions.dll `
    "$(Join-Path $PSScriptRoot 'GraveboundInstaller.cs')"

if ($LASTEXITCODE -ne 0) { throw "Installer compilation failed with exit code $LASTEXITCODE" }
Write-Host "Built standalone one-click installer: $outExe" -ForegroundColor Green
