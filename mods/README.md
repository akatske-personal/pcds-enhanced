# Mods for each player's game

BepInEx 5 mods for The Planet Crafter 2.210. The game shows some things correctly only to the host. These mods fix two of them for players who joined someone else's game or a server. They do nothing when you are the host, and they change nothing in the world.

| Mod | What it fixes |
| --- | --- |
| [Drones On Map](drones-on-map) | The map shows the drones once the drone visualization rocket is launched. |
| [Optimizer Count](optimizer-count) | "Machines affected" of an optimizer shows the real number instead of 0. |

Each mod works without the other.

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) in the game folder.
2. Unzip the mod into `BepInEx\plugins`, so that you have for example `BepInEx\plugins\DronesOnMap\DronesOnMap.dll`.
3. Restart the game.

Drones On Map 1.1 had both parts in one file. Version 1.2 has only the drones, so add Optimizer Count when you update.

A game update may need a new build of the mods.

## Build

On a Windows PC that has the game with BepInEx 5:

```
powershell -ExecutionPolicy Bypass -File build.ps1
```

This writes the mods and a zip of each to `out`. If the game is in another folder, add `-Game "D:\...\The Planet Crafter"`.
