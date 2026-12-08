$ErrorActionPreference = "Stop"
$fwDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$csc = Join-Path $fwDir "csc.exe"
$wpfDir = Join-Path $fwDir "WPF"
if (!(Test-Path $csc)) { throw "csc.exe not found at $csc" }

$root = Split-Path -Parent $PSScriptRoot
$outExe = Join-Path $PSScriptRoot "HeiMao-UV32-Tool.exe"
$fwBin = Join-Path $root "firmware\HeiMao-UV32.bin"
$hzBin = Join-Path $root "firmware\wavex-hz-font.bin"
$picBin = Join-Path $root "firmware\heimao-boot.bin"
$icoFile = Join-Path $PSScriptRoot "assets\heimao.ico"

foreach ($f in @($fwBin, $hzBin, $picBin, $icoFile)) {
    if (!(Test-Path $f)) { throw "Missing embedded resource: $f" }
}

& $csc /nologo /target:winexe /optimize+ /platform:anycpu `
    /win32icon:"$icoFile" `
    /out:$outExe `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Xaml.dll `
    /r:"$(Join-Path $wpfDir 'WindowsBase.dll')" `
    /r:"$(Join-Path $wpfDir 'PresentationCore.dll')" `
    /r:"$(Join-Path $wpfDir 'PresentationFramework.dll')" `
    /resource:"$fwBin,HeiMao-UV32.bin" `
    /resource:"$hzBin,wavex-hz-font.bin" `
    /resource:"$picBin,heimao-boot.bin" `
    /resource:"$icoFile,heimao.ico" `
    (Join-Path $PSScriptRoot "src\RadioProtocol.cs") `
    (Join-Path $PSScriptRoot "src\AudioAndImage.cs") `
    (Join-Path $PSScriptRoot "src\WpfThemeAndControls.cs") `
    (Join-Path $PSScriptRoot "src\ChannelPage.cs") `
    (Join-Path $PSScriptRoot "src\MainWindow.cs")

if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE" }
$info = Get-Item $outExe
Write-Host "Built single-file Native WPF EXE: $($info.FullName) ($([Math]::Round($info.Length / 1024.0, 1)) KB)"
