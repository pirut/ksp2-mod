using System;
using System.Linq;
using UnityEngine;
using Scenario = Farbound.FarboundExpeditionScenario;

namespace Farbound
{
    public static partial class ExplorationPanel
    {
        private static readonly string[] Tiers = { "I    Survey", "II    Orbit", "III    Field", "IV    Frontier" };
        private static int tier;
        private static Guid selectedObject;

        private static void DrawResearch(Scenario state, Vessel vessel)
        {
            var log = state.Log;
            GUILayout.Label("FIELD RESEARCH   /   " + log.Credits + " available   /   " + log.Earned + " earned");
            GUILayout.Label("Each new mission, archived subject and paired telescope reading earns a point. Projects stay active for this save. Stock R&D is separate.");
            tier = GUILayout.Toolbar(tier, Tiers);
            var barrier = log.TierBarrier(tier + 1);
            if (barrier != "") GUILayout.Label("To unlock this tier   /   " + barrier);
            foreach (var project in Expedition.Projects.Where(p => p.Tier == tier + 1))
            {
                GUILayout.BeginVertical(GUI.skin.box);
                bool active = log.Researched(project.Id);
                GUILayout.Label((active ? "ACTIVE   /   " : "") + project.Name);
                GUILayout.Label(project.Description);
                if (!active)
                {
                    if (barrier.Length > 0) GUILayout.Label("Requires " + project.Cost + " field points");
                    else if (log.Credits < project.Cost)
                        GUILayout.Label("Earn " + (project.Cost - log.Credits) + " more of " + project.Cost + " field points.");
                    else if (GUILayout.Button("Spend " + project.Cost + (project.Cost == 1 ? " point" : " points") + "   /   Research " + project.Name))
                    {
                        if (log.Research(project.Id)) state.Message = project.Name + " active. Rewards apply to future work.";
                    }
                }
                else if (project.Grant > 0)
                {
                    var site = Scenario.GrantSite(vessel);
                    var kind = project.Id == "press" ? Freight.Kits : Freight.Propellant;
                    if (log.Claimed(project.Id)) GUILayout.Label("Shipment delivered.");
                    else if (LunaRelay.GuestMode) GUILayout.Label("Only the room manager can claim a shipment.");
                    else if (site == null) GUILayout.Label("Fly a controlled vessel within settlement service range at normal time.");
                    else if (site.Space(kind) < project.Grant)
                        GUILayout.Label("Make space for the full shipment of " + project.Grant + " " + kind + " at " + site.Name + ".");
                    else if (GUILayout.Button("Deliver once   /   " + project.Grant + " " + kind + " to " + site.Name + " on " + site.Body))
                        state.DeliverGrant(project, vessel, site);
                }
                GUILayout.EndVertical();
            }
            GUILayout.Label("Each project adds a recruitment event once a settlement is online in flight.");
            if (GUILayout.Button("Find another mission")) { page = 0; list = 0; missionPage = 0; }
        }

        private static void DrawTelescope(Scenario state, Vessel vessel)
        {
            var log = state.Log;
            GUILayout.Label("MOVING OBJECTS   /   " + log.Sky.Count() + " of " + Expedition.MaxPlates + " records");
            GUILayout.Label("Track an asteroid or comet at the Tracking Station. Take two readings from orbit at least ten game minutes apart with a home link and a clear view.");
            var objects = FlightGlobals.Vessels?.Where(Scenario.TrackedObject).OrderBy(o => o.id).ToList();
            if (vessel == null || objects == null || objects.Count == 0)
                GUILayout.Label(vessel == null ? "Fly a Ruler or SENTINEL telescope to take readings." :
                    "No tracked objects found. Select an unknown object and start tracking it.");
            else
            {
                int index = Math.Max(0, objects.FindIndex(o => o.id == selectedObject));
                index = Select(index, objects.Count, objects[index].vesselName + "   /   " + (index + 1) + " of " + objects.Count);
                var targetObject = objects[index];
                selectedObject = targetObject.id;
                var record = log.Sky.FirstOrDefault(r => r.Id == selectedObject);
                var range = (targetObject.GetWorldPos3D() - vessel.GetWorldPos3D()).magnitude;
                string speed = vessel.mainBody == targetObject.mainBody ? "   /   " +
                    (vessel.obt_velocity - targetObject.obt_velocity).magnitude.ToString("N1") + " m/s relative" : "";
                GUILayout.Label("Range " + (range / 1000).ToString("N2") + " km" + speed);
                if (LunaRelay.CanControl(vessel) && GUILayout.Button("Target " + targetObject.vesselName))
                    FlightGlobals.fetch.SetVesselTarget(targetObject, true);
                if (record != null && record.Paired)
                    GUILayout.Label("Pair archived. Approach within 2 km at less than 20 m/s relative speed.");
                else if (record == null && log.Sky.Count() >= Expedition.MaxPlates)
                    GUILayout.Label("No free plates. An unfinished observation can be discarded below.");
                else
                {
                    double wait = record == null ? 0 : record.Start + Expedition.ExposureInterval - Planetarium.GetUniversalTime();
                    string issue = Scenario.TelescopeCheck(vessel, targetObject);
                    if (wait > 0) GUILayout.Label("Next reading in " + Math.Ceiling(wait).ToString("N0") + " game seconds.");
                    else if (issue.Length > 0) GUILayout.Label(issue);
                    else if (GUILayout.Button((record == null ? "Take first reading" : "Complete pair") + "   /   " + log.ExposureCost + " EC"))
                        state.Photograph(vessel, targetObject);
                }
            }
            if (!log.Sky.Any()) return;
            GUILayout.Label("PLATES   /   Ranges include your ship's own motion. A negative change means you got closer.");
            foreach (var item in log.Sky.ToArray())
            {
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label(item.Name + "   /   Initial range " + (item.Range / 1000).ToString("N1") + " km");
                if (item.Paired)
                    GUILayout.Label((item.FinalRange / 1000).ToString("N1") + " km after " + (item.End - item.Start).ToString("N0") +
                        " s   /   " + item.RangeRate.ToString("+0.0;-0.0;0.0") + " m/s mean change");
                else
                {
                    GUILayout.BeginHorizontal();
                    if (objects != null && objects.Any(o => o.id == item.Id) && GUILayout.Button("Select for next reading"))
                        selectedObject = item.Id;
                    if (GUILayout.Button("Discard first reading")) log.Discard(item.Id);
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndVertical();
            }
        }
    }
}
