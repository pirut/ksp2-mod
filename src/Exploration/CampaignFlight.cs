using System;
using System.Linq;
using UnityEngine;

namespace Farbound
{
    public sealed partial class FarboundExpeditionScenario
    {
        private FlightReading lastReading;
        private bool pinHidden;
        private Rect pinRect;

        internal static bool CanOperate(Vessel v)
        {
            return v != null && v == FlightGlobals.ActiveVessel && v.loaded && !v.packed && v.IsControllable &&
                !FlightDriver.Pause && !FlightPanel.Planning && Time.timeScale > 0 &&
                TimeWarp.CurrentRateIndex == 0 && LunaRelay.CanControl(v);
        }

        private void OnDock(GameEvents.FromToAction<Part, Part> join)
        {
            if (Current != this || Log.Has("docked") || join.from == null || join.to == null) return;
            var v = VesselInFlight();
            if (v == null || (join.from.vessel != v && join.to.vessel != v) ||
                v.situation != Vessel.Situations.ORBITING || !LunaRelay.CanControl(v) ||
                join.from.FindModuleImplementing<ModuleDockingNode>() == null ||
                join.to.FindModuleImplementing<ModuleDockingNode>() == null) return;
            Log.Docked();
            Message = "Join the dots complete. Docking confirmed.";
            if (Notifications) ScreenMessages.PostScreenMessage(Message, 4f, ScreenMessageStyle.UPPER_LEFT);
        }

        private void ObserveOperations(Vessel v)
        {
            if (!Log.Has("close") && !v.packed && Log.Sky.Any(r => r.Paired))
                foreach (var other in FlightGlobals.VesselsLoaded)
                    if (other != null && other != v && other.vesselType == VesselType.SpaceObject && v.mainBody == other.mainBody)
                        Log.PassObject(other.id, (v.GetWorldPos3D() - other.GetWorldPos3D()).magnitude,
                            (v.obt_velocity - other.obt_velocity).magnitude);

            var game = SettlementScenario.Current;
            if (game == null || !game.Ready || LunaRelay.GuestMode) return;
            var data = game.Data;
            bool ground = data.Sites.Any(s => s.Online && !s.Orbital);
            bool station = data.Sites.Any(s => s.Online && s.Orbital);
            Log.Stations(ground, station, data.Sites.Any(s => s.Online && s.HasYard), data.Routes.Any(r => r.Delivered > 0));
            // Both ledgers persist. A KSC unlock stays pending until an online site
            // can receive recruits. RecordFirst also deduplicates across reloads.
            if (ground || station)
                foreach (var project in Expedition.Projects)
                    if (Log.Researched(project.Id)) data.RecordFirst("research-" + project.Id);
        }

        internal static Settlement GrantSite(Vessel v)
        {
            var game = SettlementScenario.Current;
            if (game == null || !game.Ready || LunaRelay.GuestMode || !CanOperate(v)) return null;
            return game.Nearby(v, false);
        }

        internal void DeliverGrant(FieldProject project, Vessel v, Settlement site)
        {
            if (site == null || site != GrantSite(v)) return;
            var kind = project.Id == "press" ? Freight.Kits : Freight.Propellant;
            if (Log.Claim(project.Id, site.Space(kind), n => site.Stocks[(int)kind] += n))
                Message = project.Grant + " " + kind + " delivered to " + site.Name + ".";
        }

        internal static bool TrackedObject(Vessel target)
        {
            return target != null && target.vesselType == VesselType.SpaceObject &&
                target.DiscoveryInfo != null && target.DiscoveryInfo.HaveKnowledgeAbout(DiscoveryLevels.StateVectors);
        }

        internal static Part Telescope(Vessel v)
        {
            return v == null ? null : v.parts.Find(p => p != null && p.partInfo != null &&
                (p.partInfo.name == "fbRuler" || p.partInfo.name == "InfraredTelescope"));
        }

        internal static string TelescopeCheck(Vessel v, Vessel target)
        {
            if (v == null || Telescope(v) == null) return "Bring a Ruler or SENTINEL telescope into orbit.";
            if (!CanOperate(v)) return "Take control and resume normal time.";
            var flight = Read(v);
            if (!flight.BoundOrbit) return "Establish a closed orbit clear of the atmosphere.";
            if (!flight.Linked) return "Restore the home link before exposing a plate.";
            if (!TrackedObject(target) || target == v) return "Select a tracked asteroid or comet.";
            var origin = v.GetWorldPos3D();
            var ray = target.GetWorldPos3D() - origin;
            var sight = ray.normalized;
            double range = ray.magnitude;
            foreach (var body in FlightGlobals.Bodies)
            {
                if (body == null) continue;
                var center = body.position - origin;
                double axial = Vector3d.Dot(center, sight);
                if (Expedition.Occluded(range, axial, (center - axial * sight).sqrMagnitude, body.Radius))
                    return body.bodyName + " blocks the view. Try again later in the orbit.";
            }
            return "";
        }

        internal void Photograph(Vessel v, Vessel target)
        {
            string issue = TelescopeCheck(v, target);
            if (issue.Length != 0) { Message = issue; return; }
            var lens = Telescope(v);
            bool paired = Log.Sky.Any(p => p.Id == target.id);
            if (!Log.Expose(target.id, target.vesselName, Planetarium.GetUniversalTime(),
                (target.GetWorldPos3D() - v.GetWorldPos3D()).magnitude, amount =>
                    lens.RequestResource("ElectricCharge", amount, true) >= amount - 1e-6 &&
                    lens.RequestResource("ElectricCharge", amount) >= amount - 1e-6))
                Message = "Exposure failed. Check charge, plate capacity and elapsed time.";
            else Message = paired ? "Paired readings archived. Try a close flyby." :
                "First range recorded. Observe the same object again after ten game minutes.";
        }

        private void HidePin() { pinHidden = true; }
        private void ShowPin() { pinHidden = false; }

        private void OnGUI()
        {
            if (Current != this || pinHidden || !HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready ||
                FlightPanel.Planning || Log.Pinned == null || HighLogic.Skin == null) return;
            const float width = 356, height = 78;
            if (pinRect.width == 0) pinRect = new Rect((Screen.width - width) / 2, 99, width, height);
            pinRect.x = Mathf.Clamp(pinRect.x, 0, Math.Max(0, Screen.width - width));
            pinRect.y = Mathf.Clamp(pinRect.y, 0, Math.Max(0, Screen.height - height));
            var previous = GUI.skin;
            try
            {
                GUI.skin = HighLogic.Skin;
                pinRect = GUI.Window(GetInstanceID(), pinRect, DrawPin, GUIContent.none, GUI.skin.box);
            }
            finally { GUI.skin = previous; }
        }

        private void DrawPin(int id)
        {
            var color = GUI.color;
            GUI.color = new Color(0.5f, 0.95f, 0.85f);
            GUI.Label(new Rect(12, 4, 330, 22), "MISSION    /    " + Log.Pinned.Title);
            GUI.color = color;
            GUI.Label(new Rect(12, 24, 332, 51), Log.PinText(lastReading));
            GUI.DragWindow();
        }
    }
}
