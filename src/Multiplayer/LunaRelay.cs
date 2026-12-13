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
        private const string Channel = "Farbound.1";
        internal static LunaRelay Current { get; private set; }
        internal static bool GuestMode { get { return Current != null && Current.connected &&
            (Current.Room == null || !Current.Room.Manager); } }
        internal MissionRoom Room { get; private set; }
        internal string State { get; private set; } = "Luna Multiplayer not installed";
        internal bool Available { get { return connected && ready; } }
        private bool connected, ready, flewAsGuest;
        private float poll, sendAt, observeAt, joined;
        private object api;
        private PropertyInfo network;
        private MethodInfo send;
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
                Type modApi = FindType("LmpClient.Systems.ModApi.ModApiSystem");
                var singleton = modApi?.GetProperty("Singleton",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy);
                api = singleton?.GetValue(null, null);
                send = modApi?.GetMethod("SendModMessage", new[] { typeof(string), typeof(byte[]), typeof(bool) });
                eventField = FindType("LmpClient.Events.ModApiEvent")?.GetField("onModMessageReceived");
                ready = network != null && api != null && send != null && eventField != null && publication != null;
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
            lock (inbox) inbox.Clear();
            publication?.Restrict();
        }

        internal bool Join(uint room)
        {
            if (!Available || Room != null || (room == 0 && flewAsGuest)) return false;
            try
            {
                receiver = eventField.GetValue(null) as EventData<string, byte[]>;
                if (receiver == null) { State = "Waiting for Luna events"; return false; }
                uint pilot;
                do { pilot = BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0); } while (pilot == 0 || pilot == room);
                if (room == 0)
                {
                    if (!publication.Publish())
                    {
                        State = "Server policy blocks settlement publishing.";
                        receiver = null;
                        return false;
                    }
                }
                Room = new MissionRoom(pilot, room == 0 ? pilot : room);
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
                    Room.Receive(packet, now);
                }
                Room.Expire(now);
                if (!Room.Manager && Room.Lead == null && now - joined > 25)
                {
                    Leave();
                    return;
                }
                if (now >= observeAt)
                {
                    observeAt = now + 0.25f;
                    Observe();
                }
                if (now < sendAt) return;
                sendAt = now + 1.5f;
                if (Room.Manager) Report();
                send.Invoke(api, new object[] { Channel, Room.Broadcast(), true });
            }
            catch (Exception) { Fail(); }
        }

        private void Observe()
        {
            Vessel v = HighLogic.LoadedSceneIsFlight && FlightGlobals.ready ? FlightGlobals.ActiveVessel : null;
            if (v == null || !v.loaded || v.mainBody == null || v.isEVA || !v.IsControllable)
            {
                Room.Observe(Guid.Empty, -1, FlightPhase.Away, false);
                return;
            }
            FlightPhase phase = SettlementScenario.StableOrbit(v) ? FlightPhase.Orbit :
                v.situation == Vessel.Situations.LANDED ? FlightPhase.Surface : FlightPhase.Transit;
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
            Room.Self.Sites.Clear();
            foreach (Settlement site in game.Data.Sites)
            {
                if (Room.Self.Sites.Count >= MissionPacket.MaxSites) break;
                var body = FlightGlobals.Bodies.Find(b => b != null && b.bodyName == site.Body);
                if (body == null) continue;
                Room.Self.Sites.Add(new SiteReport
                {
                    Core = site.Core, Body = body.flightGlobalsIndex, Online = site.Online,
                    Orbital = site.Orbital, Yard = site.HasYard, Kits = (ushort)site.Stock(Freight.Kits),
                    Ore = (ushort)site.Stock(Freight.Ore), Fuel = (ushort)site.Stock(Freight.Propellant)
                });
            }
        }

        // Called solely from an explicit manager-side button. No packet can perform a transaction.
        internal static bool Fulfil(uint core, WorkOrder order)
        {
            var game = SettlementScenario.Current;
            if (Current == null || Current.Room == null || !Current.Room.Manager ||
                !HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready || game == null || !game.Ready) return false;
            Settlement site = game.Data.Find(core);
            if (site == null || !site.Online) return false;
            if (order >= WorkOrder.Habitat && order <= WorkOrder.Shipyard)
                return site.Build((Facility)((int)order - (int)WorkOrder.Habitat));
            if (order < WorkOrder.Kits || order > WorkOrder.Propellant) return false;
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || !vessel.IsControllable || !game.InRange(site, vessel)) return false;
            foreach (Part p in vessel.parts)
                if (SettlementServices.Named(p, SettlementServices.PodPart) && game.Data.Manifest(p.persistentId) == null)
                    return SettlementServices.Courier(game, site, vessel, p, (Freight)((int)order - (int)WorkOrder.Kits));
            return false;
        }
    }
}
