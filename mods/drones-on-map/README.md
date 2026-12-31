# Drones On Map

A BepInEx 5 mod for The Planet Crafter 2.210. Each player installs it in their own game. It fixes two things that the game shows correctly only to the host, not to a player who joined:

- **Drones on the map.** Once the drone visualization rocket is launched, the map shows the drones for joined players too.
- **"Machines affected" of an optimizer.** It shows the real number instead of 0.

It does nothing when you are the host, and it changes nothing in the world.

A server normally sends a player only the drones near them. To see all drones of the planet, turn on the rule `drones.showOnMap` on the server from this branch.

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) in the game folder.
2. Unzip [DronesOnMap-1.1.zip](DronesOnMap-1.1.zip) into `BepInEx\plugins`, so that you have `BepInEx\plugins\DronesOnMap\DronesOnMap.dll`. It replaces an older version.
3. Restart the game.

A game update may need a new build of the mod.

## Build

On a Windows PC that has the game with BepInEx 5:

```
powershell -ExecutionPolicy Bypass -File build.ps1
```

This writes `out\DronesOnMap\DronesOnMap.dll` and `out\DronesOnMap.zip`. If the game is in another folder, add `-Game "D:\...\The Planet Crafter"`.
