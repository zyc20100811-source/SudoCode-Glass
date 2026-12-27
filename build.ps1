$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$wpfDir="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\WPF"
$version='1.0.2903.40'
$hash='EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74'
New-Item -ItemType Directory -Force .build | Out-Null
$package='.build/webview.zip'
if(!(Test-Path $package) -or (Get-FileHash $package).Hash -ne $hash){
    Invoke-WebRequest -UseBasicParsing -Uri "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg" -OutFile $package
}
if((Get-FileHash $package).Hash -ne $hash){throw 'WebView2 checksum mismatch'}
Expand-Archive $package .build/wv -Force
$dest='./dist/SudoCode'
New-Item -ItemType Directory -Force -Path $dest | Out-Null
Copy-Item '.build/wv/lib/net462/Microsoft.Web.WebView2.Core.dll','.build/wv/lib/net462/Microsoft.Web.WebView2.Wpf.dll','.build/wv/runtimes/win-x64/native/WebView2Loader.dll','.build/wv/LICENSE.txt','.build/wv/NOTICE.txt','README.md' -Destination $dest
$refs=@('WindowsBase','PresentationCore','PresentationFramework') | ForEach-Object {"/r:$wpfDir\$_.dll"}
& "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 /optimize+ /platform:x64 /out:./dist/SudoCode/SudoCode.exe $refs /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:System.Net.Http.dll /r:System.Security.dll /r:./dist/SudoCode/Microsoft.Web.WebView2.Core.dll /r:./dist/SudoCode/Microsoft.Web.WebView2.Wpf.dll /resource:Orb.xaml /resource:Panel.xaml /resource:read.js /r:System.Web.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll Widget.cs Chart.cs Glass.cs Link.cs Motion.cs Optics.cs Fluid.cs Water.cs Orb.cs Demo.cs
if($LASTEXITCODE -ne 0){throw 'Compile failed'}
& "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 /optimize+ /platform:x64 /define:WATCHER /r:Microsoft.CSharp.dll /out:./dist/SudoCode/SudoCodeLink.exe Link.cs
if($LASTEXITCODE -ne 0){throw 'Link compile failed'}
$check=Start-Process "$dest/SudoCode.exe" -ArgumentList '--test' -WorkingDirectory (Resolve-Path .build).Path -WindowStyle Hidden -PassThru -Wait
if($check.ExitCode -ne 0){Get-Content .build/check.txt -TotalCount 10;throw 'Check failed'}
Write-Output "Build + render + state checks passed"

Compress-Archive -Path $dest -DestinationPath ./dist/SudoCode-Glass-win-x64.zip -Force
