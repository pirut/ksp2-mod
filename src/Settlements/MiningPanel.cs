using System;
using UnityEngine;

namespace Farbound
{
    internal static class MiningPanel
    {
        private static MiningLoop pending;

        private static double Distance(CelestialBody body, double lat, double lon, Vessel v)
        {
            return (body.GetWorldSurfacePosition(lat,lon,0)-body.GetWorldSurfacePosition(v.latitude,v.longitude,0)).magnitude;
        }

        internal static void Draw(SettlementScenario game, Settlement s, Vessel v, bool here)
        {
            if (s.Orbital) return;
            GUILayout.Label("MINING CIRCUIT     /     " + s.Name);
            var run = s.Mining;
            if (run != null)
            {
                GUILayout.BeginHorizontal();
                if (run.Stage == RunStage.Service && GUILayout.Button(run.Enabled ? "Pause circuit" : "Resume circuit"))
                    run.Enabled = !run.Enabled;
                if (GUILayout.Button(pending == run ? "Confirm removal" : "Forget circuit"))
                {
                    if (pending == run) { pending = null; s.Mining = null; GUILayout.EndHorizontal(); return; }
                    pending = run;
                }
                GUILayout.EndHorizontal();
                if (run.Stage == RunStage.Service)
                {
                    string state = !run.Enabled ? "Paused" : !run.Available(s) ? "Waiting for room or fuel" :
                        "Due in " + Math.Max(0, run.Due - game.Data.Days) + " shifts";
                    GUILayout.Label(state + "    /    " + run.Trips + " deliveries. 100 ore every " + run.Interval +
                        " shifts at 5 fuel per load. Crews repeat the trip off-screen.");
                    return;
                }
            }
            GUILayout.Label("Take an empty ore tank and a drill at least 2.5 km from HQ, extract 100 ore and bring it back.");
            if (v == null || !v.loaded || v.packed || v.isEVA || v.mainBody == null || v.mainBody.bodyName != s.Body ||
                !v.Landed || !s.Online || Time.timeScale <= 0 || TimeWarp.CurrentRateIndex != 0 ||
                v.srfSpeed > .5 || !v.IsControllable || !LunaRelay.CanControl(v)) return;
            double ore = 0, room = 0;
            ModuleResourceHarvester drill = null;
            foreach (var part in v.parts)
            {
                if (part == null) continue;
                if (part.Resources.Contains("Ore"))
                {
                    var tank = part.Resources["Ore"];
                    ore += tank.amount;
                    if (tank.flowState) room += tank.maxAmount-tank.amount;
                }
                if (part.persistentId == 0 || (run != null && part.persistentId != run.Drill)) continue;
                foreach (PartModule module in part.Modules)
                    if (module is ModuleResourceHarvester h && h.ResourceName == "Ore") drill = h;
            }
            if (drill == null) { GUILayout.Label("Bring the surface drill used for this trip."); return; }
            uint id = drill.part.persistentId;
            double now = Planetarium.GetUniversalTime();
            if (run == null)
            {
                if (!here || ore >= .001 || room < MiningLoop.Load || SettlementServices.CoreId(v) != null)
                {
                    GUILayout.Label("Park a separate mining craft here with at least 100 free units and no ore.");
                    return;
                }
                foreach (var other in game.Data.Sites)
                    if (other.Mining != null && other.Mining.Drill == id && other.Mining.Stage != RunStage.Service)
                    {
                        GUILayout.Label("Finish the active run for " + other.Name + " first.");
                        return;
                    }
                if (GUILayout.Button("Record mining trip")) s.Mining = MiningLoop.Begin(id, now, ore);
            }
            else if (run.Stage == RunStage.Outbound)
            {
                double distance = Distance(v.mainBody,s.Latitude,s.Longitude,v);
                GUILayout.Label("HQ distance   " + distance.ToString("N0") + " m. Mark the seam before mining.");
                if (!here && distance >= 2500 && room >= MiningLoop.Load && GUILayout.Button("Mark seam"))
                    run.Mark(id, now, v.latitude, v.longitude, distance, ore);
            }
            else if (run.Stage == RunStage.Extracting)
            {
                double distance = Distance(v.mainBody,run.Latitude,run.Longitude,v);
                GUILayout.Label("Seam   " + distance.ToString("N0") + " m away. Keep the drill on within 75 m. New ore   " +
                    (ore-run.Baseline).ToString("N1") + " / 100");
                if (distance <= 75 && ore >= run.Baseline + MiningLoop.Load && drill.IsActivated &&
                    GUILayout.Button("Confirm extraction and return")) run.FinishMining(id,now,distance,ore,true);
            }
            else
            {
                GUILayout.Label("Return to " + s.Name + ". Still owed   " + (MiningLoop.Load-run.DeliveredTrial).ToString("N1") +
                    " ore. Check tank locks and storage.");
                if (here && v.rootPart != null && GUILayout.Button("Unload ore and start service"))
                    run.Deliver(id,now,game.Data.Days,s,q=>v.rootPart.RequestResource("Ore",q,ResourceFlowMode.ALL_VESSEL));
            }
        }
    }
}
