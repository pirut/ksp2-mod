using System;
using System.Collections.Generic;
using UnityEngine;

namespace Farbound
{
    public sealed class FarboundPulseDrive : PartModule
    {
        [KSPField(guiActive = true, guiName = "Cadence")]
        public string readiness = "Off";
        internal bool Standby { get; private set; }

        public override string GetInfo() =>
            "Set to standby, cut stock throttle, then open Farbound → Drives. Each beat spends one complete plasma cell per participating drive.";

        [KSPEvent(guiActive = true, guiName = "Standby / shut down")]
        public void Toggle()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || FlightGlobals.ActiveVessel != vessel ||
                !vessel.IsControllable || FlightDriver.Pause || !LunaRelay.CanControl(vessel)) return;
            if (!Standby && (vessel.packed || TimeWarp.CurrentRate > 1)) return;
            Set(!Standby);
        }

        internal void Set(bool active)
        {
            if (active == Standby) return;
            Standby = active;
            readiness = Standby ? "Standby" : "Off";
            FarboundRailPilot pilot = FarboundRailPilot.Instance;
            if (pilot != null && pilot.Armed && pilot.Pulsed && FlightGlobals.ActiveVessel == vessel)
                pilot.Stop("Cadence bank changed.");
        }
    }

    internal sealed class PulseBank
    {
        internal const string Cell = "FarboundPulseCell";
        private readonly List<PartResource> tanks = new List<PartResource>();
        private readonly List<double> stock = new List<double>();
        private readonly List<FarboundPulseDrive> drives = new List<FarboundPulseDrive>();
        private readonly List<uint> active = new List<uint>();
        private readonly List<uint> armed = new List<uint>();
        internal PulseProfile Profile { get; private set; }
        internal int Installed => drives.Count;

        internal void SelectDrives(bool standby)
        {
            foreach (FarboundPulseDrive drive in drives)
                if (drive != null && drive.vessel == FlightGlobals.ActiveVessel) drive.Set(standby);
        }

        internal void Capture()
        {
            armed.Clear();
            armed.AddRange(active);
        }

        internal string Inspect(Vessel vessel, bool economy, bool checkArmed = false)
        {
            tanks.Clear();
            stock.Clear();
            drives.Clear();
            active.Clear();
            Profile = default(PulseProfile);
            if (vessel == null || !vessel.loaded) return "Switch to a loaded vessel.";
            double mass = 0;
            int cells = 0;
            foreach (Part part in vessel.parts)
            {
                mass += (double)part.mass + part.GetResourceMass();
                if (part.Resources.Contains(Cell))
                {
                    PartResource tank = part.Resources.Get(Cell);
                    if (tank.flowState)
                    {
                        if (!DriveMath.Finite(tank.amount) || tank.amount < 0 || tank.amount > tank.maxAmount ||
                            tank.amount > int.MaxValue - cells ||
                            Math.Abs(tank.info.density - PulseProfile.CellMass) > 1e-8)
                            return "Incompatible plasma cell supply.";
                        tanks.Add(tank);
                        stock.Add(tank.amount);
                        cells += (int)Math.Floor(tank.amount);
                    }
                }
                if (part.partInfo == null || part.partInfo.name != "FBCadence") continue;
                FarboundPulseDrive drive = part.FindModuleImplementing<FarboundPulseDrive>();
                if (drive == null) continue;
                drives.Add(drive);
                if (drive.Standby && drive.isEnabled && !part.ShieldedFromAirstream) active.Add(part.persistentId);
            }
            Profile = new PulseProfile(mass, cells, active.Count, economy);
            if (Installed == 0) return "Fit a Cadence drive and a plasma cell vault.";
            if (checkArmed)
            {
                if (active.Count != armed.Count) return "Cadence bank changed.";
                for (int i = 0; i < active.Count; i++)
                    if (active[i] != armed[i]) return "Cadence bank changed.";
            }
            if (active.Count == 0) return "Activate an exposed Cadence drive at 1×.";
            if (!Profile.Ready) return "Unlock at least one full cell per active drive.";
            return null;
        }

        // No split cells. Preflight again before committing the resource side of an orbit update.
        internal bool Debit(int required)
        {
            for (int i = 0; i < tanks.Count; i++)
                if (!tanks[i].flowState || tanks[i].amount != stock[i]) return false;
            if (!PulseMath.Withdraw(stock, required)) return false;
            for (int i = 0; i < tanks.Count; i++)
            {
                if (tanks[i].amount != stock[i]) tanks[i].amount = stock[i];
            }
            return true;
        }
    }
}
