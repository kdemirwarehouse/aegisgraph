<#
  AegisGraph Windows kurulum paketi üretici.

  1) PyInstaller ile sunucu uygulamasını derler (dist\AegisGraph\AegisGraph.exe)
  2) Çıktıyı payload.zip yapar
  3) Windows'ta yerleşik IExpress ile tek dosyalı AegisGraph-Setup.exe üretir

  Kullanım (proje kökünden):   powershell -ExecutionPolicy Bypass -File packaging\build_setup.ps1
  Gereksinim: .venv içinde `pip install pyinstaller` ve eğitilmiş artifacts\ + data\aegisgraph.db
#>
param(
    [string]$Work = (Join-Path $PSScriptRoot "..\build"),
    [string]$Out  = (Join-Path $PSScriptRoot "..\dist")
)
$ErrorActionPreference = "Stop"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$py = Join-Path $root ".venv\Scripts\python.exe"
New-Item -ItemType Directory -Force -Path $Work, $Out | Out-Null
$Work = (Resolve-Path $Work).Path; $Out = (Resolve-Path $Out).Path

& $py -m PyInstaller --noconfirm --clean --name AegisGraph --onedir --console `
    --distpath $Work --workpath (Join-Path $Work "pybuild") --specpath (Join-Path $Work "spec") --paths $root `
    --add-data "$root\artifacts;artifacts" --add-data "$root\data\aegisgraph.db;data" `
    --add-data "$root\src\dashboard\static;src\dashboard\static" --add-data "$root\src\reports\fonts;src\reports\fonts" `
    --collect-all lightgbm --collect-all shap --collect-submodules uvicorn --collect-submodules sse_starlette `
    --hidden-import sqlalchemy.dialects.sqlite --hidden-import src.api.main `
    --exclude-module gradio --exclude-module matplotlib --exclude-module playwright --exclude-module tkinter --exclude-module pytest `
    (Join-Path $root "packaging\launcher.py")
if ($LASTEXITCODE -ne 0) { throw "PyInstaller başarısız" }

$stage = Join-Path $Work "iexpress"
Remove-Item -Recurse -Force $stage -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $stage | Out-Null
Copy-Item (Join-Path $root "packaging\installer\*") $stage
& tar.exe -a -cf (Join-Path $stage "payload.zip") -C (Join-Path $Work "AegisGraph") .
if ($LASTEXITCODE -ne 0) { throw "payload.zip oluşturulamadı" }

$target = Join-Path $Out "AegisGraph-Setup.exe"
$sed = @"
[Version]
Class=IEXPRESS
SEDVersion=3
[Options]
PackagePurpose=InstallApp
ShowInstallProgramWindow=1
HideExtractAnimation=0
UseLongFileName=1
InsertPrompt=0
CAB_FixedSize=0
CAB_ResvCodeSigning=0
RebootMode=N
InstallPrompt=%InstallPrompt%
DisplayLicense=%DisplayLicense%
FinishMessage=%FinishMessage%
TargetName=%TargetName%
FriendlyName=%FriendlyName%
AppLaunched=%AppLaunched%
PostInstallCmd=%PostInstallCmd%
AdminQuietInstCmd=%AdminQuietInstCmd%
UserQuietInstCmd=%UserQuietInstCmd%
SourceFiles=SourceFiles
[Strings]
InstallPrompt=AegisGraph kurulsun mu?
DisplayLicense=
FinishMessage=Kurulum tamamlandi. Baslat menusunden AegisGraph'i acabilirsiniz.
TargetName=$target
FriendlyName=AegisGraph Kurulum
AppLaunched=cmd /c install.cmd
PostInstallCmd=<None>
AdminQuietInstCmd=
UserQuietInstCmd=
FILE0="install.cmd"
FILE1="install.ps1"
FILE2="uninstall.cmd"
FILE3="payload.zip"
[SourceFiles]
SourceFiles0=$stage\
[SourceFiles0]
%FILE0%=
%FILE1%=
%FILE2%=
%FILE3%=
"@
$sedPath = Join-Path $Work "AegisGraph.sed"
Set-Content -Path $sedPath -Value $sed -Encoding ASCII
& "$env:WINDIR\System32\iexpress.exe" /N /Q $sedPath | Out-Null
if (-not (Test-Path $target)) { throw "IExpress Setup.exe üretemedi" }
Write-Host "Kurulum paketi: $target ($([math]::Round((Get-Item $target).Length / 1MB)) MB)"
