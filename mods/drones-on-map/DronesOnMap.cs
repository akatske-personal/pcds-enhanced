// Drones On Map: a BepInEx 5 mod for The Planet Crafter 2.210.
//
// Two things that the game shows correctly only to the host, not to a player who joined:
//
// 1. Drones on the map. The map draws a marker for each drone once the drone visualization rocket
//    is launched, but takes the drones from a list that only the host fills
//    (LogisticManager._droneFleet). This mod switches the markers of the drones that the player's
//    own game has. A server hides far drones from a player; PCDS Enhanced with the rule
//    drones.showOnMap sends all.
// 2. "Machines affected" of an optimizer. Only the host fills the list that is counted
//    (MachineOptimizer._modifiedWorldObjects), so a joined player always reads 0. This mod counts
//    the machines that the player's own game found for the arrows and the highlight, and has the
//    game look for them again when the player looks at the optimizer.
//
// It does nothing when the player is the host, and changes nothing in the world. The only thing it
// sends is the game's own question for the optimizer's fuses, at most every 5 s per optimizer.
// C# 5 only, so that the compiler that comes with Windows can build it.
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

[assembly: AssemblyVersion("1.1.0.0")]

namespace DronesOnMap
{
    [BepInPlugin("local.planetcrafter.dronesonmap", "Drones On Map", "1.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        const float RefreshEvery = 5f;

        static ManualLogSource log;
        /// What the map last asked for: open, with the rocket launched.
        static bool shown;
        static MethodInfo setMarker;
        static FieldInfo pointAt;
        static FieldInfo pointAtList;
        /// Optimizer (instance id) -> when it last looked for its machines.
        static readonly Dictionary<int, float> refreshed = new Dictionary<int, float>();
        static bool countFailed;

        void Awake()
        {
            log = Logger;
            var harmony = new Harmony("local.planetcrafter.dronesonmap");
            Part("Drones on the map", delegate { PatchDrones(harmony); });
            Part("Optimizer count", delegate { PatchOptimizers(harmony); });
        }

        /// One part that does not fit this version of the game leaves the other one working.
        static void Part(string name, Action patch)
        {
            try
            {
                patch();
                log.LogInfo(name + ": ready.");
            }
            catch (Exception e)
            {
                log.LogError(name + ": off, this version of the game is not the one the mod was made for. " + e);
            }
        }

        static T Need<T>(T member, string name) where T : class
        {
            if (member == null) throw new MissingMemberException(name);
            return member;
        }

        /// A player who joined someone else's game or a server, not the host.
        static bool Joined()
        {
            NetworkManager network = NetworkManager.Singleton;
            return network != null && network.IsClient && !network.IsServer;
        }

        // ---- drones on the map ----------------------------------------------------------------

        static void PatchDrones(Harmony harmony)
        {
            setMarker = Need(AccessTools.Method(typeof(Drone), "SetMapMarkerVisibility", new[] { typeof(bool) }), "Drone.SetMapMarkerVisibility");
            MethodInfo map = Need(AccessTools.Method(typeof(LogisticManager), "SetDronesMapVisibility", new[] { typeof(bool) }), "LogisticManager.SetDronesMapVisibility");
            MethodInfo awake = Need(AccessTools.Method(typeof(Drone), "Awake"), "Drone.Awake");
            harmony.Patch(map, null, new HarmonyMethod(typeof(Plugin), "AfterMapVisibility"));
            harmony.Patch(awake, null, new HarmonyMethod(typeof(Plugin), "AfterDroneAwake"));
        }

        /// The map opened (true once the rocket is launched) or closed.
        static void AfterMapVisibility(bool __0)
        {
            shown = __0;
            if (!Joined()) return;
            foreach (Drone drone in UnityEngine.Object.FindObjectsOfType<Drone>())
                SetMarker(drone, shown);
        }

        /// A drone came while the map is open (or shut: then its marker stays off).
        static void AfterDroneAwake(Drone __instance)
        {
            if (Joined()) SetMarker(__instance, shown);
        }

        static void SetMarker(Drone drone, bool visible)
        {
            try
            {
                setMarker.Invoke(drone, new object[] { visible });
            }
            catch (Exception e)
            {
                log.LogError("A drone's map marker could not be switched: " + e);
            }
        }

        // ---- the machines an optimizer boosts ---------------------------------------------------

        static void PatchOptimizers(Harmony harmony)
        {
            pointAt = Need(AccessTools.Field(typeof(MachineOptimizer), "_actionnablePointWorldObjects"), "MachineOptimizer._actionnablePointWorldObjects");
            pointAtList = Need(AccessTools.Field(typeof(ActionnablePointWorldObjects), "_gameObjectsToPointAt"), "ActionnablePointWorldObjects._gameObjectsToPointAt");
            MethodInfo count = Need(AccessTools.Method(typeof(MachineOptimizer), "GetNumberOfUniquesMachinesCurrentlyAffected", new Type[0]), "MachineOptimizer.GetNumberOfUniquesMachinesCurrentlyAffected");
            MethodInfo hover = Need(AccessTools.Method(typeof(ActionnableShowInfos), "OnHover", new Type[0]), "ActionnableShowInfos.OnHover");
            harmony.Patch(count, null, new HarmonyMethod(typeof(Plugin), "AfterCount"));
            harmony.Patch(hover, new HarmonyMethod(typeof(Plugin), "BeforeHover"));
        }

        /// The game counted the host's list, which is empty here: count what the arrows point at.
        static void AfterCount(MachineOptimizer __instance, ref int __result)
        {
            try
            {
                if (!Joined()) return;
                object pointer = pointAt.GetValue(__instance);
                if (pointer == null) return;
                var machines = pointAtList.GetValue(pointer) as List<GameObject>;
                if (machines == null) return;
                var unique = new HashSet<GameObject>();
                foreach (GameObject machine in machines)
                    if (machine != null) unique.Add(machine);
                __result = unique.Count;
            }
            catch (Exception e)
            {
                Failed(e);
            }
        }

        /// The optimizer looked for its machines when it appeared, maybe before they did: again.
        static void BeforeHover(ActionnableShowInfos __instance)
        {
            try
            {
                if (!Joined()) return;
                MachineOptimizer optimizer = __instance.GetComponentInParent<MachineOptimizer>();
                if (optimizer == null) return;
                InventoryAssociatedProxy inventory = optimizer.GetComponent<InventoryAssociatedProxy>();
                if (inventory == null || !inventory.IsSpawned) return;
                float now = Time.realtimeSinceStartup;
                float last;
                int id = optimizer.GetInstanceID();
                if (refreshed.TryGetValue(id, out last) && now - last < RefreshEvery) return;
                refreshed[id] = now;
                optimizer.ChangeMultiplierDependingOnFuses(false);
            }
            catch (Exception e)
            {
                Failed(e);
            }
        }

        /// Once: the count is asked for several times a second.
        static void Failed(Exception e)
        {
            if (countFailed) return;
            countFailed = true;
            log.LogError("The machines of an optimizer could not be counted: " + e);
        }
    }
}
