// Optimizer Count: a BepInEx 5 mod for The Planet Crafter 2.210.
//
// "Machines affected" of an optimizer reads 0 for a player who joined, because only the host fills
// the list that is counted (MachineOptimizer._modifiedWorldObjects). This mod counts the machines
// that the player's own game found for the arrows and the highlight, and has the game look for them
// again when the player looks at the optimizer.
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

[assembly: AssemblyVersion("1.0.0.0")]

namespace OptimizerCount
{
    [BepInPlugin("local.planetcrafter.optimizercount", "Optimizer Count", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        const float RefreshEvery = 5f;

        static ManualLogSource log;
        static FieldInfo pointAt;
        static FieldInfo pointAtList;
        /// Optimizer (instance id) -> when it last looked for its machines.
        static readonly Dictionary<int, float> refreshed = new Dictionary<int, float>();
        static bool failed;

        void Awake()
        {
            log = Logger;
            try
            {
                Patch(new Harmony("local.planetcrafter.optimizercount"));
                log.LogInfo("Ready.");
            }
            catch (Exception e)
            {
                log.LogError("Off, this version of the game is not the one the mod was made for. " + e);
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

        static void Patch(Harmony harmony)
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
            if (failed) return;
            failed = true;
            log.LogError("The machines of an optimizer could not be counted: " + e);
        }
    }
}
