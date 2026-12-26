param([ValidateSet("install","uninstall","build","test","live","setup")][string]$Action="build")
$ErrorActionPreference="Stop"
Set-Location -LiteralPath $PSScriptRoot
$dir=Join-Path $env:LOCALAPPDATA CCZUAutoLogin
$app=Join-Path $dir CCZUAutoLogin.exe
$link=Join-Path ([Environment]::GetFolderPath("Startup")) "CCZU Auto Login.lnk"
$csc=Join-Path $env:windir Microsoft.NET\Framework64\v4.0.30319\csc.exe
function Stop-CampusTray {
    Get-Process -Name CCZUAutoLogin -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq $app} | ForEach-Object {
        Stop-Process -Id $_.Id -Force
        $_.WaitForExit(4000) | Out-Null
    }
}
if($Action -eq "uninstall"){
    Stop-CampusTray
    foreach($path in @($link,$app,"$dir\account.dpapi","$dir\account.dpapi.tmp","$dir\campus.dpapi","$dir\campus.dpapi.tmp","$dir\campus-v3.dpapi","$dir\campus-v3.dpapi.tmp")){
        if(Test-Path -LiteralPath $path){Remove-Item -LiteralPath $path -Force}
    }
    if((Test-Path -LiteralPath $dir) -and !(Get-ChildItem -Force -LiteralPath $dir)){[IO.Directory]::Delete($dir)}
    Write-Host "Uninstalled. Current network session unchanged."
    exit 0
}
if($Action -eq "setup"){
    Start-Process -FilePath $app -ArgumentList setup -WindowStyle Normal
    exit 0
}
New-Item -ItemType Directory -Force bin | Out-Null
$flags=@("/nologo","/optimize+","/r:System.Web.Extensions.dll","/r:System.Security.dll","/r:System.Windows.Forms.dll","/r:System.Drawing.dll")
& $csc @flags /target:winexe /out:bin\CCZUAutoLogin.exe src\Portal.cs src\Tray.cs src\Settings.cs src\ConnectionNotice.cs src\Campus.cs
if($LASTEXITCODE){throw "Build failed"}
if($Action -in "test","live"){
    & $csc @flags /define:TEST /main:CCZU.Check /out:bin\Check.exe src\Tray.cs src\Settings.cs src\ConnectionNotice.cs src\Campus.cs src\Portal.cs tests\Check.cs
    if($LASTEXITCODE){throw "Test build failed"}
    if($Action -eq "live"){& .\bin\Check.exe live}else{& .\bin\Check.exe}
    exit $LASTEXITCODE
}
if($Action -eq "install"){
    New-Item -ItemType Directory -Force $dir | Out-Null
    Stop-CampusTray
    Copy-Item -LiteralPath bin\CCZUAutoLogin.exe -Destination $app -Force
    $shortcut=(New-Object -ComObject WScript.Shell).CreateShortcut($link)
    $shortcut.TargetPath=$app
    $shortcut.WorkingDirectory=$dir
    $shortcut.Save()
    if((Test-Path -LiteralPath "$dir\account.dpapi") -or (Test-Path -LiteralPath "$dir\campus-v3.dpapi")){
        Start-Process -FilePath $app -WindowStyle Normal
    } else {
        Start-Process -FilePath $app -ArgumentList setup -WindowStyle Normal
    }
    Write-Host "Installed for current user. Use Setup.cmd to change profiles."
}

