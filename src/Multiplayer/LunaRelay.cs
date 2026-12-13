using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Farbound
{
    // Optional adapter for Luna Multiplayer 0.29.2. Only the explicitly named public
    // API is used and nothing in the payload can select a method, type, or file.
    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public sealed class LunaRelay : MonoBehaviour
    {
        private const string Channel = "Farbound.2";
        private volatile bool legacy;
        private ManagerLease lease;
        internal string Notice { get; private set; }
        internal static LunaRelay Current { get; private set; }
        internal static bool GuestMode { get { return Current != null && Current.connected &&
            (Current.Room == null || !Current.Room.Manager || !Current.Room.Self.Publishing); } }
        internal MissionRoom Room { get; private set; }
        internal string State { get; private set; } = "Luna Multiplayer not installed";
        internal bool Available { get { return connected && ready; } }
        private bool connected, ready, flewAsGuest;
        private float poll, sendAt, observeAt, joined;
        private object api;
        private PropertyInfo network;
        private MethodInfo send, owns;
        private PropertyInfo locks, settings;
        private FieldInfo eventField;
        private EventData<string, byte[]> receiver;
        private ScenarioPublication publication;
        private readonly Queue<byte[]> inbox = new Queue<byte[]>();

        private static Type FindType(string fullName)
        {
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                string name = a.GetName().Name;
                if (name != "LmpClient" && name != "LmpCommon") continue;
                Type result = a.GetType(fullName, false);
                if (result != null) return result;
            }
            return null;
        }

        // Never acquire or force a lock. Luna is the authority for active vessel ownership.
        // Read the pilot name only for the local API query; never keep or transmit it.
        public static bool CanControl(Vessel vessel)
        {
            if (vessel == null) return false;
            var relay = Current;
            if (relay == null || relay.network == null) return true;
            try
            {
                string state = relay.network.GetValue(null, null)?.ToString();
                if (state == "Disconnected") return true;
                if (state != "Running" || !relay.Available || relay.owns == null || relay.settings == null) return false;
                var user = relay.settings.GetValue(null, null);
                if (user == null) return false;
                var type = user.GetType();
                var name = (type.GetProperty("PlayerName")?.GetValue(user, null) ?? type.GetField("PlayerName")?.GetValue(user)) as string;
                return !string.IsNullOrEmpty(name) && (bool)relay.owns.Invoke(relay.locks.GetValue(null, null),
                    new object[] { vessel.id, name });
            }
            catch (Exception) { return false; }
        }

        private void Awake()
        {
            Current = this;
            DontDestroyOnLoad(gameObject);
            try
            {
                Type main = FindType("LmpClient.MainSystem");
                if (main == null) return;
                network = main.GetProperty("NetworkState", BindingFlags.Public | BindingFlags.Static);
                Type policy = FindType("LmpCommon.IgnoredScenarios");
                var outgoing = policy?.GetProperty("IgnoreSend")?.GetValue(null, null) as List<string>;
                var incoming = policy?.GetProperty("IgnoreReceive")?.GetValue(null, null) as List<string>;
                if (outgoing != null && incoming != null) publication = new ScenarioPublication(outgoing, incoming);
                locks = FindType("LmpClient.Systems.Lock.LockSystem")?.GetProperty("LockQuery");
                settings = FindType("LmpClient.Systems.SettingsSys.SettingsSystem")?.GetProperty("CurrentSettings");
                owns = locks?.PropertyType.GetMethod("ControlLockBelongsToPlayer", new[] { typeof(Guid), typeof(string) });
                Type modApi = FindType("LmpClient.Systems.ModApi.ModApiSystem");
                var singleton = modApi?.GetProperty("Singleton",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy);
                api = singleton?.GetValue(null, null);
                send = modApi?.GetMethod("SendModMessage", new[] { typeof(string), typeof(byte[]), typeof(bool) });
                eventField = FindType("LmpClient.Events.ModApiEvent")?.GetField("onModMessageReceived");
                ready = network != null && api != null && send != null && eventField != null && publication != null &&
                    owns != null && settings != null;
                State = ready ? "Connect to a Luna Multiplayer server" : "Unsupported Luna Multiplayer API";
            }
            catch (Exception) { Fail(); }
        }

        private void OnDestroy()
        {
            Leave();
            publication?.Dispose();
            if (Current == this) Current = null;
        }

        private void Fail()
        {
            ready = false;
            Leave();
            State = "Luna relay unavailable. Check the client version.";
        }

        internal void Leave()
        {
            if (receiver != null) receiver.Remove(OnPacket);
            receiver = null;
            Room = null;
            lease = null;
            lock (inbox) inbox.Clear();
            publication?.Restrict();
        }

        internal bool Join(uint room)
        {
            if (!Available || Room != null || legacy || (room == 0 && flewAsGuest)) return false;
            Notice = null;
            try
            {
                receiver = eventField.GetValue(null) as EventData<string, byte[]>;
                if (receiver == null) { State = "Waiting for Luna events"; return false; }
                uint pilot;
                do { pilot = BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0); } while (pilot == 0 || pilot == room);
                if (room == 0 && FarboundAgencyScenario.Current == null) return false;
                Room = new MissionRoom(pilot, room == 0 ? pilot : room);
                // Do not expose the agency book or other scenarios during candidacy.
                if (room == 0) lease = new ManagerLease(pilot, Time.realtimeSinceStartup);
                receiver.Add(OnPacket);
                if (room != 0) flewAsGuest = true;
                joined = Time.realtimeSinceStartup;
                sendAt = observeAt = 0;
                return true;
            }
            catch (Exception) { Fail(); return false; }
        }

        private void OnPacket(string mod, byte[] bytes)
        {
            if (mod == "Farbound.1") { legacy = true; return; }
            if (mod != Channel || bytes == null || bytes.Length > MissionPacket.MaxBytes || bytes.Length < 5) return;
            lock (inbox) if (inbox.Count < 48) inbox.Enqueue((byte[])bytes.Clone());
        }

        private void Update()
        {
            if (network == null) return;
            float now = Time.realtimeSinceStartup;
            try
            {
                if (now >= poll)
                {
                    poll = now + 0.5f;
                    connected = network.GetValue(null, null)?.ToString() == "Running";
                    if (!connected)
                    {
                        if (Room != null) Leave();
                        flewAsGuest = false;
                        legacy = false;
                        Notice = null;
                    }
                    if (Room == null || !Room.Manager) publication?.Restrict();
                    if (ready) State = connected ? "Luna Multiplayer connected" : "Connect to a Luna Multiplayer server";
                }
                if (!Available || Room == null) return;
                for (int i = 0; i < 8; i++)
                {
                    byte[] packet;
                    lock (inbox)
                    {
                        if (inbox.Count == 0) break;
                        packet = inbox.Dequeue();
                    }
                    MissionPacket report = MissionPacket.Decode(packet, 0);
                    if (report == null) continue;
                    if (lease != null && report.Room == report.Pilot) lease.Observe(report.Pilot, report.Publishing);
                    Room.Receive(report, now);
                }
                if (legacy || (lease != null && lease.Conflict))
                {
                    Notice = legacy ? "An older Farbound client is active. Use matching versions and reconnect." :
                        lease.Blocked ? "Luna excludes one or more shared save records. No campaign was published. Check the server configuration and reconnect." :
                        "Another manager was detected. Sharing stopped. Reconnect to join the designated manager.";
                    flewAsGuest = true;
                    Leave();
                    return;
                }
                if (lease != null && !Room.Self.Publishing && FarboundAgencyScenario.Current != null &&
                    lease.Promote(now, publication.Publish))
                {
                    Room.Self.Book = FarboundAgencyScenario.Current.Book;
                    if (AgencyBook.Valid(Room.Self.Book.Active)) Room.SetTeam(Room.Self.Book.Active);
                    else Room.Self.Book.Active = Room.Self.Team;
                    Room.Self.Publishing = true;
                }
                Room.Expire(now);
                if (!Room.Manager && Room.Lead == null && now - joined > 25)
                {
                    Notice = "Manager signal lost. Verify the room code and matching Farbound versions.";
                    Leave();
                    return;
                }
                if (now >= observeAt && Room.Lead != null && Room.Lead.Publishing)
                {
                    observeAt = now + 0.25f;
                    Observe();
                }
                if (now < sendAt) return;
                sendAt = now + 1.5f;
                if (Room.Manager && Room.Self.Publishing) Report();
                send.Invoke(api, new object[] { Channel, Room.Broadcast(), true });
            }
            catch (Exception) { Fail(); }
        }

        private void Observe()
        {
            Vessel v = HighLogic.LoadedSceneIsFlight && FlightGlobals.ready ? FlightGlobals.ActiveVessel : null;
            if (v == null || !v.loaded || v.mainBody == null || v.isEVA || !v.IsControllable || !CanControl(v))
            {
                Room.Observe(Guid.Empty, -1, FlightPhase.Away, false);
                return;
            }
            FlightPhase phase = SettlementScenario.StableOrbit(v) ? FlightPhase.Orbit :
                v.situation == Vessel.Situations.LANDED ? FlightPhase.Surface : FlightPhase.Transit;
            Room.Self.Objectives |= FarboundAgencyScenario.Objectives(v, Room.Self.Team);
            if (Room.Manager) Room.Self.Book.Record(Room.Self.Team, Room.Self.Objectives);
            Room.Observe(v.id, v.mainBody.flightGlobalsIndex, phase, v.GetCrewCount() != 0);
        }

        internal static CelestialBody Body(int id)
        {
            if (FlightGlobals.Bodies == null) return null;
            foreach (CelestialBody body in FlightGlobals.Bodies)
                if (body != null && body.flightGlobalsIndex == id) return body;
            return null;
        }

        private void Report()
        {
            var game = SettlementScenario.Current;
            if (game == null || !game.Ready || FlightGlobals.Bodies == null) return;
            Room.Self.Services.Clear();
            foreach (var trial in game.Data.Trials)
            {
                if (Room.Self.Services.Count >= MissionPacket.MaxServices) break;
                Room.Self.Services.Add(new ServiceReport
                {
                    From = trial.Source.Core, Pod = trial.Pod, Cargo = (WorkOrder)((int)WorkOrder.Kits + (int)trial.Kind),
                    Loaded = true, Enabled = true
                });
            }
            foreach (var route in game.Data.Routes)
            {
                if (Room.Self.Services.Count >= MissionPacket.MaxServices) break;
                Room.Self.Services.Add(new ServiceReport
                {
                    From = route.Source.Core, To = route.Destination.Core, Cargo = (WorkOrder)((int)WorkOrder.Kits + (int)route.Kind),
                    Days = route.TransitDays, Delivered = (int)Math.Min(int.MaxValue, route.Delivered),
                    Enabled = route.Enabled, Loaded = route.InTransit
                });
            }
            Room.Self.Sites.Clear();
            foreach (Settlement site in game.Data.Sites)
            {
                if (Room.Self.Sites.Count >= MissionPacket.MaxSites) break;
                var body = FlightGlobals.Bodies.Find(b => b != null && b.bodyName == site.Body);
                if (body == null) continue;
                Room.Self.Sites.Add(new SiteReport
                {
                    Core = site.Core, Body = body.flightGlobalsIndex, Online = site.Online,
                    Orbital = site.Orbital, Yard = site.HasYard, Center = FarboundAgencyScenario.HomePad(site),
                    Kits = (ushort)site.Stock(Freight.Kits),
                    Ore = (int)site.Stock(Freight.Ore), Fuel = (int)site.Stock(Freight.Propellant)
                });
            }
        }

        // Called solely from an explicit manager-side button. No packet can perform a transaction.
        internal static bool Fulfil(uint core, WorkOrder order)
        {
            var game = SettlementScenario.Current;
            if (Current == null || Current.Room == null || !Current.Room.Manager || GuestMode ||
                !HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready || game == null || !game.Ready) return false;
            Settlement site = game.Data.Find(core);
            if (site == null || !site.Online) return false;
            if (order >= WorkOrder.Habitat && order <= WorkOrder.Shipyard)
                return site.Build((Facility)((int)order - (int)WorkOrder.Habitat));
            if (order < WorkOrder.Kits || order > WorkOrder.Propellant) return false;
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || !vessel.IsControllable || !CanControl(vessel) || !game.InRange(site, vessel)) return false;
            foreach (Part p in vessel.parts)
                if (SettlementServices.Named(p, SettlementServices.PodPart) && game.Data.Manifest(p.persistentId) == null)
                    return SettlementServices.Courier(game, site, vessel, p, (Freight)((int)order - (int)WorkOrder.Kits));
            return false;
        }
    }
}
