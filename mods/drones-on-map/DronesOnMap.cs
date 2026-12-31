// Drones On Map: a BepInEx 5 mod for The Planet Crafter 2.210.
//
// The map draws a marker for each drone once the drone visualization rocket is launched, but takes
// the drones from a list that only the host fills (LogisticManager._droneFleet), so a player who
// joined sees none. This mod switches the markers of the drones that the player's own game has. A
// server hides far drones from a player; PCDS Enhanced with the rule drones.showOnMap sends all.
//
// It does nothing when the player is the host, changes nothing in the world and sends nothing.
// C# 5 only, so that the compiler that comes with Windows can build it.
using System;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using SpaceCraft;
using Unity.Netcode;

[assembly: AssemblyVersion("1.2.0.0")]

namespace DronesOnMap
{
    [BepInPlugin("local.planetcrafter.dronesonmap", "Drones On Map", "1.2.0")]
    public class Plugin : BaseUnityPlugin
    {
        static ManualLogSource log;
        /// What the map last asked for: open, with the rocket launched.
        static bool shown;
        static MethodInfo setMarker;

        void Awake()
        {
            log = Logger;
            try
            {
                Patch(new Harmony("local.planetcrafter.dronesonmap"));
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
    }
}
