$ErrorActionPreference = 'Stop'
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\DomService'
New-Item -ItemType Directory -Force -Path $installDir | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ZhilkomService.exe') -Destination (Join-Path $installDir 'ZhilkomService.exe') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'DomService-Uninstall.ps1') -Destination (Join-Path $installDir 'DomService-Uninstall.ps1') -Force
$ws = New-Object -ComObject WScript.Shell
$startMenu = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\ДомСервис'
New-Item -ItemType Directory -Force -Path $startMenu | Out-Null
$link = $ws.CreateShortcut((Join-Path $startMenu 'ДомСервис.lnk'))
$link.TargetPath = Join-Path $installDir 'ZhilkomService.exe'
$link.WorkingDirectory = $installDir
$link.Save()
$desktopLink = $ws.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Desktop')) 'ДомСервис.lnk'))
$desktopLink.TargetPath = Join-Path $installDir 'ZhilkomService.exe'
$desktopLink.WorkingDirectory = $installDir
$desktopLink.Save()
$uninstall = Join-Path $installDir 'DomService-Uninstall.ps1'
$key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\DomService'
New-Item -Path $key -Force | Out-Null
Set-ItemProperty -Path $key -Name DisplayName -Value 'ДомСервис'
Set-ItemProperty -Path $key -Name DisplayVersion -Value '1.0.0'
Set-ItemProperty -Path $key -Name Publisher -Value 'Учебный проект'
Set-ItemProperty -Path $key -Name InstallLocation -Value $installDir
Set-ItemProperty -Path $key -Name UninstallString -Value "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$uninstall`""
Start-Process (Join-Path $installDir 'ZhilkomService.exe')