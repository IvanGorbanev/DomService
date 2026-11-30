$ErrorActionPreference = 'SilentlyContinue'
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\DomService'
$startMenu = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\ДомСервис'
Remove-Item -LiteralPath (Join-Path ([Environment]::GetFolderPath('Desktop')) 'ДомСервис.lnk') -Force
Remove-Item -LiteralPath $startMenu -Recurse -Force
Remove-Item -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\DomService' -Recurse -Force
Remove-Item -LiteralPath $installDir -Recurse -Force