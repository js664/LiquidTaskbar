$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
if (!(Test-Path .\GlassHost.dll) -or (Get-Item .\Backdrop.cpp).LastWriteTimeUtc -gt (Get-Item .\GlassHost.dll).LastWriteTimeUtc) {
    & .\backdrop.cmd
    if ($LASTEXITCODE) {throw "Backdrop build failed"}
}
if (!(Test-Path .\Frost.dll) -or (Get-Item .\Frost.cpp).LastWriteTimeUtc -gt (Get-Item .\Frost.dll).LastWriteTimeUtc) {
    & .\native.cmd
    if ($LASTEXITCODE) {throw 'Native compositor build failed'}
}
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$metadata = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\UnionMetadata\10.*\Windows.winmd" | Sort-Object {[version]$_.Directory.Name} -Descending | Select-Object -First 1
if (!$metadata) { throw 'Windows SDK metadata is required for the native XAML flyout.' }
$xaml=@('/win32manifest:Quick.manifest',"/r:$($metadata.FullName)","/r:$fx\System.Runtime.WindowsRuntime.dll","/r:$fx\System.Runtime.WindowsRuntime.UI.Xaml.dll","/r:$fx\System.Runtime.dll","/r:$fx\System.Runtime.InteropServices.WindowsRuntime.dll")
& "$fx\csc.exe" /nologo @xaml /target:winexe /platform:x64 /optimize+ /unsafe "/r:$fx\WPF\UIAutomationClient.dll" "/r:$fx\WPF\UIAutomationTypes.dll" "/r:$fx\WPF\WindowsBase.dll" /out:LiquidTaskbar.exe /win32icon:app.ico /codepage:65001 /r:System.Web.Extensions.dll Glass.cs Quick.cs Menu.cs Profiles.cs Conflicts.cs Refraction.cs
if ($LASTEXITCODE) {throw 'Build failed'}


& "$fx\csc.exe" /nologo @xaml /target:exe /main:Tests /platform:x64 /unsafe "/r:$fx\WPF\UIAutomationClient.dll" "/r:$fx\WPF\UIAutomationTypes.dll" "/r:$fx\WPF\WindowsBase.dll" /out:Tests.exe /codepage:65001 /r:System.Web.Extensions.dll Glass.cs Quick.cs Menu.cs Profiles.cs Conflicts.cs Refraction.cs Tests.cs
if ($LASTEXITCODE) {throw 'Test compilation failed'}
& .\Tests.exe
if ($LASTEXITCODE) {throw 'Tests failed'}
