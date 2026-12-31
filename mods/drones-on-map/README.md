# Drones On Map

Shows the drones on the map for players who joined a game or a server. The game itself shows them only to the host.

The drones appear once the drone visualization rocket is launched.

A BepInEx 5 mod for The Planet Crafter 2.210. It is for your own game, not for the server. It does nothing when you are the host, and it changes nothing in the world. Players without it can still join and play.

A PCDS Enhanced server normally sends a player only the drones near them. To see all drones of the planet, turn on the rule on the server: `pcds rules set drones.showOnMap=true`.

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) in the game folder.
2. Download [DronesOnMap-1.2.zip](https://github.com/akatske-personal/pcds-enhanced/raw/planetcrafter-server/mods/drones-on-map/DronesOnMap-1.2.zip).
3. Unzip it into `BepInEx\plugins`, so that you have `BepInEx\plugins\DronesOnMap\DronesOnMap.dll`.
4. Restart the game.

A game update may need a new build of the mod.

## Build

On a Windows PC that has the game with BepInEx 5, run this in the `mods` folder:

```
powershell -ExecutionPolicy Bypass -File build.ps1
```

This writes `out\DronesOnMap\DronesOnMap.dll` and `out\DronesOnMap-1.2.zip`. If the game is in another folder, add `-Game "D:\...\The Planet Crafter"`.
