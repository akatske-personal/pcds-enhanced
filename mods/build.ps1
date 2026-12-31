# Builds the mods with the compiler that comes with Windows: OUT\NAME\NAME.dll, and OUT\NAME-VERSION.zip for friends.
# Needs the game with BepInEx 5 installed. Usage: powershell -ExecutionPolicy Bypass -File build.ps1
param([string]$Game = "${env:ProgramFiles(x86)}\Steam\steamapps\common\The Planet Crafter", [string]$Out = "$PSScriptRoot\out")
$ErrorActionPreference = 'Stop'
$managed = "$Game\Planet Crafter_Data\Managed"
$refs = 'mscorlib', 'netstandard', 'System', 'System.Core', 'Assembly-CSharp', 'UnityEngine', 'UnityEngine.CoreModule', 'Unity.Netcode.Runtime' |
    Where-Object { Test-Path "$managed\$_.dll" } | ForEach-Object { "/r:$managed\$_.dll" }
$refs += "/r:$Game\BepInEx\core\BepInEx.dll", "/r:$Game\BepInEx\core\0Harmony.dll"
foreach ($source in Get-ChildItem "$PSScriptRoot\*\*.cs") {
    $name = $source.BaseName
    $version = [regex]::Match((Get-Content -Raw $source), 'AssemblyVersion\("(\d+\.\d+)').Groups[1].Value
    $dir = New-Item -ItemType Directory -Force "$Out\$name"
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /noconfig /nostdlib+ /target:library /optimize+ "/out:$dir\$name.dll" $refs $source.FullName
    if ($LASTEXITCODE -ne 0) { throw "$name could not be built." }
    Compress-Archive -Path $dir -DestinationPath "$Out\$name-$version.zip" -Force
}
Get-ChildItem $Out -Recurse -File | Select-Object Name, Length
