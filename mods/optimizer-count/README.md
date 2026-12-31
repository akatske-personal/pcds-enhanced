# Optimizer Count

Shows the real number of "machines affected" on an optimizer for players who joined a game or a server. The game itself always shows them 0. The boosts work either way.

A BepInEx 5 mod for The Planet Crafter 2.210. It is for your own game, not for the server. It does nothing when you are the host, and it changes nothing in the world. Players without it can still join and play.

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) in the game folder.
2. Download [OptimizerCount-1.0.zip](https://github.com/akatske-personal/pcds-enhanced/raw/planetcrafter-server/mods/optimizer-count/OptimizerCount-1.0.zip).
3. Unzip it into `BepInEx\plugins`, so that you have `BepInEx\plugins\OptimizerCount\OptimizerCount.dll`.
4. Restart the game.

A game update may need a new build of the mod.

## Build

On a Windows PC that has the game with BepInEx 5, run this in the `mods` folder:

```
powershell -ExecutionPolicy Bypass -File build.ps1
```

This writes `out\OptimizerCount\OptimizerCount.dll` and `out\OptimizerCount-1.0.zip`. If the game is in another folder, add `-Game "D:\...\The Planet Crafter"`.
