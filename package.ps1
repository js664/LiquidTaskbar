$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
& .\build.ps1
$compiler = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
) | Where-Object {Test-Path -LiteralPath $_} | Select-Object -First 1
if (!$compiler) {throw 'Install Inno Setup 6 to package the installer.'}
& $compiler /Qp setup.iss
if ($LASTEXITCODE) {throw 'Installer compilation failed'}
Compress-Archive -LiteralPath 'LiquidTaskbar.exe','Frost.dll','GlassHost.dll','INSTALL.txt','Glisse-LICENSE.txt','LICENSE' -DestinationPath out/LiquidTaskbar-Portable-x64.zip -Force
Get-FileHash out/LiquidTaskbar-Setup-x64.exe,out/LiquidTaskbar-Portable-x64.zip | ForEach-Object {
    $_.Hash.ToLowerInvariant()+'  '+[IO.Path]::GetFileName($_.Path)
} | Set-Content out/SHA256SUMS.txt -Encoding ascii
