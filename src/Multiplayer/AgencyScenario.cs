using System;
using System.Collections.Generic;
using FinePrint;
using UnityEngine;

namespace Farbound
{
    [KSPScenario(ScenarioCreationOptions.AddToAllGames, GameScenes.FLIGHT, GameScenes.EDITOR,
        GameScenes.SPACECENTER, GameScenes.TRACKSTATION)]
    public sealed class FarboundAgencyScenario : ScenarioModule
    {
        internal static FarboundAgencyScenario Current { get; private set; }
        internal AgencyBook Book = new AgencyBook();
        private float nextObservation;
        private readonly List<Waypoint> markers = new List<Waypoint>();
        internal bool Showing { get { return markers.Count > 0; } }

        public override void OnAwake()
        {
            base.OnAwake();
            Current = this;
        }

        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            Current = this;
            Book = AgencyBook.Load(node.GetValues("agency"));
            // A manager keeps a single book across editor and flight scene changes.
            var link = LunaRelay.Current;
            if (link != null && link.Room != null && link.Room.Manager && link.Room.Self.Publishing)
                Book = link.Room.Self.Book;
        }

        public override void OnSave(ConfigNode node)
        {
            base.OnSave(node);
            foreach (var row in Book.Save()) node.AddValue("agency", row);
        }

        private void OnDestroy()
        {
            Clear();
            if (Current == this) Current = null;
        }

        private void Clear()
        {
            if (markers.Count > 0 && WaypointManager.Instance() != null)
                foreach (var pin in markers)
                {
                    if (NavWaypoint.fetch != null) NavWaypoint.DeactivateIfWaypoint(pin);
                    WaypointManager.RemoveWaypoint(pin);
                }
            markers.Clear();
        }

        internal static bool StockHome
        {
            get
            {
                var body = FlightGlobals.GetHomeBody();
                return body != null && body.bodyName == "Kerbin" && Math.Abs(body.Radius - 600000) < 1;
            }
        }

        internal static byte HomePad(Settlement site)
        {
            if (!site.Orbital && site.Body == "Kerbin" && StockHome)
                for (byte i = 0; i < AgencyBook.Count; i++)
                    if (AgencyCenter.All[i].Distance(site.Latitude, site.Longitude, 600000) <= 5000)
                        return i;
            return AgencyBook.Public;
        }

        internal static LaunchSite Pad(byte team)
        {
            var setup = PSystemSetup.Instance;
            if (!StockHome || !AgencyBook.Valid(team) || setup == null || setup.StockLaunchSites == null) return null;
            var center = AgencyCenter.All[team];
            foreach (var site in setup.StockLaunchSites)
            {
                if (site == null || site.Body != FlightGlobals.GetHomeBody()) continue;
                if (center.Matches(site.name) || center.Matches(site.launchSiteName) || center.Matches(site.poiName)) return site;
                if (site.spawnPoints == null) continue;
                foreach (var spawn in site.spawnPoints)
                    if (spawn != null && spawn.latlonaltSet &&
                        center.Distance(spawn.latitude, spawn.longitude, site.Body.Radius) < 5000) return site;
            }
            return null;
        }

        private static bool Discovered(LaunchSite site)
        {
            if (!site.requiresPOIVisit) return true;
            ProgressTracking t = ProgressTracking.Instance;
            if (t == null || string.IsNullOrEmpty(site.poiName)) return false;
            foreach (var point in new[] { t.POIKerbinDiscoverableLaunchsite01, t.POIKerbinDiscoverableLaunchsite02,
                t.POIKerbinDiscoverableLaunchsite03, t.POIKerbinDiscoverableLaunchsite04 })
                if (point != null && point.IsComplete && (point.name == site.poiName || point.Id == site.poiName)) return true;
            return false;
        }

        internal static string EditorPad(byte team)
        {
            if (!HighLogic.LoadedSceneIsEditor || EditorLogic.fetch == null || EditorDriver.fetch == null ||
                !EditorDriver.OtherLaunchSitesValid() || EditorDriver.ValidLaunchSites == null) return null;
            LaunchSite site = Pad(team);
            if (site == null || !site.IsSetup || !Discovered(site)) return null;
            foreach (string id in EditorDriver.ValidLaunchSites)
                if (!string.IsNullOrEmpty(id) && (site.name == id || site.launchSiteName == id) &&
                    EditorDriver.ValidLaunchSite(id)) return id;
            return null;
        }

        internal static bool SelectPad(byte team)
        {
            string candidate = EditorPad(team);
            if (candidate == null) return false;
            // Update just the active editor selection. Stock launch checks remain in charge.
            EditorLogic.fetch.launchSiteName = candidate;
            return EditorLogic.fetch.launchSiteName == candidate;
        }

        internal bool Mark()
        {
            if (Showing) { Clear(); return true; }
            if (!HighLogic.LoadedSceneIsFlight || !StockHome || WaypointManager.Instance() == null) return false;
            for (byte team = 0; team < AgencyBook.Count; team++)
            {
                var center = AgencyCenter.All[team];
                var site = Pad(team);
                double lat = center.Latitude, lon = center.Longitude;
                if (site != null && site.spawnPoints != null)
                    foreach (var p in site.spawnPoints)
                        if (p != null && p.latlonaltSet && center.Distance(p.latitude, p.longitude, 600000) < 5000)
                        { lat = p.latitude; lon = p.longitude; break; }
                var pin = new Waypoint
                {
                    id = "report", navigationId = Guid.NewGuid(), name = center.Name + " / " + center.Pad,
                    celestialName = "Kerbin", latitude = lat, longitude = lon, altitude = 0,
                    seed = 8301 + 103 * team, isOnSurface = true, isNavigatable = true,
                    isCustom = false, visible = true, enableMarker = true, enableTooltip = true
                };
                WaypointManager.AddWaypoint(pin);
                markers.Add(pin);
            }
            return true;
        }

        internal bool Navigate(byte team)
        {
            if (!AgencyBook.Valid(team) || team >= markers.Count || NavWaypoint.fetch == null) return false;
            var pin = markers[team];
            if (NavWaypoint.fetch.IsUsing(pin)) NavWaypoint.DeactivateIfWaypoint(pin);
            else { NavWaypoint.fetch.Setup(pin); NavWaypoint.fetch.Activate(); }
            return true;
        }

        internal static byte Objectives(Vessel vessel, byte team)
        {
            if (!AgencyBook.Valid(team) || vessel == null || vessel.mainBody == null || !StockHome) return 0;
            var center = AgencyCenter.All[team];
            bool home = vessel.mainBody.isHomeWorld;
            byte flags = 0;
            if (home && vessel.situation == Vessel.Situations.LANDED &&
                center.Distance(vessel.latitude, vessel.longitude, vessel.mainBody.Radius) <= 5000) flags |= 1;
            var pad = Pad(team);
            bool departed = !string.IsNullOrEmpty(vessel.launchedFrom) && (center.Matches(vessel.launchedFrom) ||
                (pad != null && (pad.name == vessel.launchedFrom || pad.launchSiteName == vessel.launchedFrom)));
            if (!departed) return flags;
            if (!home || vessel.altitude >= 30000) flags |= 2;
            if (home && SettlementScenario.StableOrbit(vessel) && center.Charter(vessel.orbit.inclination)) flags |= 4;
            if (!home && vessel.situation == Vessel.Situations.LANDED && vessel.GetCrewCount() > 0) flags |= 8;
            return flags;
        }

        private void Update()
        {
            if (Current != this || !AgencyBook.Valid(Book.Active) || !HighLogic.LoadedSceneIsFlight ||
                !FlightGlobals.ready || Time.realtimeSinceStartup < nextObservation || LunaRelay.GuestMode ||
                (LunaRelay.Current != null && LunaRelay.Current.Room != null)) return;
            nextObservation = Time.realtimeSinceStartup + 0.8f;
            Vessel v = FlightGlobals.ActiveVessel;
            if (v != null && v.loaded && !v.isEVA && v.IsControllable && LunaRelay.CanControl(v))
                Book.Record(Book.Active, Objectives(v, Book.Active));
        }
    }
}
