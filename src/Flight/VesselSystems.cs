using System;
using System.Collections.Generic;
using UnityEngine;

namespace Farbound
{
    // Ephemeral bindings for one active vessel. Never reacquire a resource by
    // title or switch a pending command to a newly rebuilt part.
    internal sealed class VesselSystems
    {
        internal readonly Vessel Ship;
        private readonly Guid vesselId;
        private readonly Part[] parts;
        private readonly PartResource[] resources;
        internal readonly List<string> Names = new List<string>();
        internal readonly SystemsPlan Draft;

        internal VesselSystems(Vessel ship)
        {
            Ship = ship;
            vesselId = ship.id;
            parts = ship.parts.ToArray();
            List<PartResource> visible = new List<PartResource>();
            foreach (Part part in parts)
            {
                foreach (PartResource r in part.Resources)
                {
                    if (r.info == null || !r.info.isVisible) continue;
                    if (!Names.Contains(r.resourceName)) Names.Add(r.resourceName);
                    visible.Add(r);
                }
            }
            Names.Sort(StringComparer.Ordinal);
            resources = visible.ToArray();
            Draft = new SystemsPlan(Sample(), Lights, Rcs);
        }

        private bool Lights => Ship.ActionGroups[KSPActionGroup.Light];
        private bool Rcs => Ship.ActionGroups[KSPActionGroup.RCS];

        internal bool SameShip => Ship != null && Ship == FlightGlobals.ActiveVessel && Ship.id == vesselId &&
                                  Ship.loaded && Ship.parts.Count == parts.Length;
        internal string PartTitle(int i) => resources[i].part.partInfo?.title ?? "Part";
        internal string Name(int i) => resources[i].info.displayName ?? resources[i].resourceName;

        private TankState[] Sample()
        {
            TankState[] state = new TankState[resources.Length];
            for (int i = 0; i < resources.Length; ++i)
            {
                PartResource r = resources[i];
                bool accessible = r.isTweakable && r.info.resourceFlowMode != ResourceFlowMode.NO_FLOW;
                state[i] = new TankState(r.part.flightID, r.resourceName, r.amount, r.maxAmount, r.flowState,
                    accessible, accessible && r.info.resourceTransferMode == ResourceTransferMode.PUMP);
            }
            return state;
        }

        internal string PathIssue(int from, int to)
        {
            if (HighLogic.CurrentGame.Mode == Game.Modes.CAREER && !GameVariables.Instance.UnlockedFuelTransfer(
                ScenarioUpgradeableFacilities.GetFacilityLevel(SpaceCenterFacility.ResearchAndDevelopment)))
                return "Upgrade Research & Development to unlock transfers.";
            if (HighLogic.CurrentGame.Parameters.CustomParams<GameParameters.AdvancedParams>().ResourceTransferObeyCrossfeed)
            {
                Part a = resources[from].part, b = resources[to].part;
                if (b.crossfeedPartSet == null || !b.crossfeedPartSet.ContainsPart(a))
                    return "The selected tanks lack a crossfeed path.";
            }
            return null;
        }

        internal string Commit()
        {
            if (!SameShip) return "The vessel changed.";
            for (int i = 0; i < parts.Length; i++)
                if (parts[i] == null || Ship.parts[i] != parts[i]) return "Part layout changed.";
            foreach (PartResource r in resources)
            {
                if (r.part == null || r.part.vessel != Ship || !r.part.Resources.Contains(r.resourceName) ||
                    !ReferenceEquals(r, r.part.Resources.Get(r.resourceName)))
                    return "A tank was replaced.";
            }
            TankState[] current = Sample();
            bool lights = Lights, rcs = Rcs;
            string issue = Draft.Validate(current, lights, rcs, (from, to) => PathIssue(from, to) == null);
            if (issue != null) return issue;
            try
            {
                Write(Draft.Tanks);
                if (Draft.Lights != lights) Ship.ActionGroups.SetGroup(KSPActionGroup.Light, Draft.Lights);
                if (Draft.Rcs != rcs) Ship.ActionGroups.SetGroup(KSPActionGroup.RCS, Draft.Rcs);
            }
            catch (Exception ex)
            {
                Debug.LogError("[Farbound] Could not apply system edits: " + ex);
                Write(current);
                if (Lights != lights) Ship.ActionGroups.SetGroup(KSPActionGroup.Light, lights);
                if (Rcs != rcs) Ship.ActionGroups.SetGroup(KSPActionGroup.RCS, rcs);
                return "Action interrupted. Check the group bindings and tank levels.";
            }
            return null;
        }

        private void Write(TankState[] states)
        {
            for (int i = 0; i < states.Length; i++)
            {
                if (!Draft.Changed(i)) continue;
                if (resources[i].amount != states[i].Amount) resources[i].amount = states[i].Amount;
                if (resources[i].flowState != states[i].Open) resources[i].flowState = states[i].Open;
            }
            Ship.resourcesDirty = true;
        }
    }
}
