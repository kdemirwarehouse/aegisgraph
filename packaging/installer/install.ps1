param([Parameter(Mandatory = $true)][string]$Dest)

# Başlat menüsü kısayollarını oluşturur.
$programs = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\AegisGraph"
New-Item -ItemType Directory -Force -Path $programs | Out-Null
$shell = New-Object -ComObject WScript.Shell

function New-Shortcut([string]$name, [string]$target, [string]$arguments, [string]$description) {
    $lnk = $shell.CreateShortcut((Join-Path $programs "$name.lnk"))
    $lnk.TargetPath = $target
    $lnk.Arguments = $arguments
    $lnk.WorkingDirectory = $Dest
    $lnk.Description = $description
    $lnk.Save()
}

New-Shortcut "AegisGraph" (Join-Path $Dest "AegisGraph.exe") "" "SOC panosunu başlatır"
New-Shortcut "AegisGraph (arka plan, tarayıcısız)" (Join-Path $Dest "AegisGraph.exe") "--no-browser" "C# istemcisi için sunucuyu başlatır"
New-Shortcut "AegisGraph'i Kaldır" (Join-Path $Dest "uninstall.cmd") "" "Uygulamayı kaldırır"
