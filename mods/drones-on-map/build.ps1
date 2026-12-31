# Builds DronesOnMap.dll with the compiler that comes with Windows, and DronesOnMap.zip for friends.
# Needs the game with BepInEx 5 installed. Usage: powershell -ExecutionPolicy Bypass -File build.ps1
param([string]$Game = "${env:ProgramFiles(x86)}\Steam\steamapps\common\The Planet Crafter", [string]$Out = "$PSScriptRoot\out")
$ErrorActionPreference = 'Stop'
$managed = "$Game\Planet Crafter_Data\Managed"
$refs = 'mscorlib', 'netstandard', 'System', 'System.Core', 'Assembly-CSharp', 'UnityEngine', 'UnityEngine.CoreModule', 'Unity.Netcode.Runtime' |
    Where-Object { Test-Path "$managed\$_.dll" } | ForEach-Object { "/r:$managed\$_.dll" }
$refs += "/r:$Game\BepInEx\core\BepInEx.dll", "/r:$Game\BepInEx\core\0Harmony.dll"
$dir = New-Item -ItemType Directory -Force "$Out\DronesOnMap"
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /noconfig /nostdlib+ /target:library /optimize+ "/out:$dir\DronesOnMap.dll" $refs "$PSScriptRoot\DronesOnMap.cs"
if ($LASTEXITCODE -ne 0) { throw 'The build failed.' }
Compress-Archive -Path $dir -DestinationPath "$Out\DronesOnMap.zip" -Force
Get-ChildItem $Out -Recurse -File | Select-Object Name, Length
