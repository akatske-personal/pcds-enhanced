param([Parameter(Mandatory)][string]$Work,[string[]]$Samples=@())
$ErrorActionPreference='Stop'
$root=Join-Path $Work ("qa-"+[Guid]::NewGuid().ToString('N'))
$dir=Join-Path $root 'Languages'
[void][IO.Directory]::CreateDirectory($dir)
'{"name":"Svenska","start":"Starta"}' | Set-Content "$dir/sv.json" -Encoding UTF8
'{' | Set-Content "$dir/broken.json" -Encoding UTF8
$resources=Get-ChildItem "$PSScriptRoot/Languages/*.json" | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
$sources='Launcher.cs','Languages.cs','WorldFiles.cs','WorldManager.cs','LauncherTests.cs' | ForEach-Object {Join-Path $PSScriptRoot $_}
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 "/win32icon:$PSScriptRoot\Launcher.ico" @resources /target:exe /define:LAUNCHER_TEST /main:Launcher /platform:x64 /r:System.Web.Extensions.dll "/out:$root/qa.exe" @sources
if($LASTEXITCODE){throw 'compile'}
& "$root/qa.exe" @Samples
if($LASTEXITCODE){throw "failed $root"}
Write-Host $root
