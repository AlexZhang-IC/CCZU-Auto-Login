param([string]$Platform="$env:ANDROID_HOME\platforms\android-36",[string]$Tools="$env:ANDROID_HOME\build-tools\36.0.0",[switch]$NewKey)
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
function RunTool { $file=$args[0]; $rest=$args[1..($args.Length-1)]; & $file @rest; if($LASTEXITCODE){throw "Failed: $file"} }
$j="$env:JAVA_HOME\bin"
$a="$Platform\android.jar"
$out=Join-Path $PSScriptRoot bin
$tmp=Join-Path $out ([guid]::NewGuid().ToString())
New-Item -Force -ItemType Directory "$tmp\classes" | Out-Null
RunTool "$Tools\aapt2.exe" compile --dir res -o "$tmp\resources.zip"
RunTool "$Tools\aapt2.exe" link -o "$tmp\app.apk" -I $a --manifest AndroidManifest.xml "$tmp\resources.zip"
RunTool "$j\javac.exe" --release 8 -encoding UTF-8 -classpath $a -d "$tmp\classes" "src\*.java"
RunTool "$j\jar.exe" cf "$tmp\code.jar" -C "$tmp\classes" .
RunTool "$j\java.exe" -cp "$Tools\lib\d8.jar" com.android.tools.r8.D8 --release --min-api 28 --lib $a --output $tmp "$tmp\code.jar"
RunTool "$j\jar.exe" uf "$tmp\app.apk" -C $tmp classes.dex
RunTool "$Tools\zipalign.exe" -f 4 "$tmp\app.apk" "$tmp\aligned.apk"
$dir="$env:LOCALAPPDATA\CCZUAutoLogin-Publisher"
$ks="$dir\release.p12"
$pw="$dir\password.dpapi"
if($NewKey -and !(Test-Path $ks) -and !(Test-Path $pw)){
    New-Item -Force -ItemType Directory $dir | Out-Null
    $bytes=New-Object byte[] 32
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    $p=[Convert]::ToBase64String($bytes)
    ConvertTo-SecureString $p -AsPlainText -Force | ConvertFrom-SecureString | Set-Content $pw -Encoding ASCII
    $env:CCZU_SIGN=$p
    try{RunTool "$j\keytool.exe" -genkeypair -keystore $ks -storetype PKCS12 -storepass:env CCZU_SIGN -keypass:env CCZU_SIGN -alias release -keyalg RSA -keysize 3072 -validity 10000 -dname "CN=CCZU Auto Login Community"}finally{$env:CCZU_SIGN=$null}
}
if(!(Test-Path $ks)){throw "First build: use -NewKey. For updates restore your existing signing key."}
$env:CCZU_SIGN=[Net.NetworkCredential]::new("",(Get-Content $pw | ConvertTo-SecureString)).Password
try{
    RunTool "$j\java.exe" -jar "$Tools\lib\apksigner.jar" sign --ks $ks --ks-pass env:CCZU_SIGN --out "$out\CCZU-Android.apk" "$tmp\aligned.apk"
}finally{$env:CCZU_SIGN=$null}
RunTool "$j\java.exe" -jar "$Tools\lib\apksigner.jar" verify --verbose "$out\CCZU-Android.apk"
