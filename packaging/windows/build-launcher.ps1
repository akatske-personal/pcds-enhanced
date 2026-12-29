
param([string]$OutDirectory=(Join-Path $PSScriptRoot 'out'))
$ErrorActionPreference='Stop'
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $compiler)){throw 'Windows .NET Framework 4.8 x64 compiler not found.'}
New-Item -ItemType Directory -Force -Path $OutDirectory | Out-Null
$out=[IO.Path]::GetFullPath((Join-Path $OutDirectory 'PCDS-Launcher.exe'))
$resources=Get-ChildItem -LiteralPath "$PSScriptRoot/Languages" -Filter '*.json' -File | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
$sources='Launcher.cs','Languages.cs','WorldFiles.cs','WorldManager.cs' | ForEach-Object { Join-Path $PSScriptRoot $_ }
& $compiler /nologo /codepage:65001 "/win32icon:$PSScriptRoot\Launcher.ico" @resources /target:winexe /platform:x64 /optimize+ /r:System.Web.Extensions.dll "/out:$out" @sources
if($LASTEXITCODE){throw 'Launcher build failed.'}
Get-FileHash -LiteralPath $out -Algorithm SHA256
