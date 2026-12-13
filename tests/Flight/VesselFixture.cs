// Small in-memory host for the actual VesselSystems binding and commit path.
// The separate net472 plugin build checks the same source against KSP assemblies.
using System;
using System.Collections.Generic;
using Farbound;

internal static class VesselFixture
{
    private static VesselSystems Draft(out Vessel ship, out PartResource source, out PartResource target)
    {
        ship = FlightGlobals.ActiveVessel = new Vessel();
        source = Add(ship, 1, 90);
        target = Add(ship, 2, 10);
        target.part.crossfeedPartSet.Feed = source.part;
        var view = new VesselSystems(ship);
        var plan = view.Draft;
        SystemOrder move;
        if (plan.Preview(0, 1, PumpMode.Half, out move) != null || plan.Queue(move) != null ||
            plan.Queue(new SystemOrder(SystemEdit.Flow, false, 0)) != null ||
            plan.Queue(new SystemOrder(SystemEdit.Lights, true)) != null ||
            plan.Queue(new SystemOrder(SystemEdit.Rcs, true)) != null)
            throw new InvalidOperationException("Invalid fixture.");
        return view;
    }

    private static PartResource Add(Vessel ship, uint id, double amount)
    {
        var part = new Part { flightID = id, vessel = ship };
        var tank = new PartResource { part = part, amount = amount };
        part.Resources.Add(tank);
        ship.parts.Add(part);
        return tank;
    }

    internal static void Run(Action<bool, string> check)
    {
        Vessel ship;
        PartResource a, b;
        VesselSystems view = Draft(out ship, out a, out b);
        check(view.Commit() == null && a.amount == 45 && b.amount == 55 && !a.flowState &&
            ship.ActionGroups[KSPActionGroup.Light] && ship.ActionGroups[KSPActionGroup.RCS] &&
            ship.resourcesDirty, "commit projected amounts, reserve and final group states");
        check(view.Commit() != null && a.amount == 45 && b.amount == 55, "same snapshot cannot transfer twice");
        for (int change = 0; change < 11; ++change)
        {
            view = Draft(out ship, out a, out b);
            switch (change)
            {
                case 0: ship.loaded = false; break;
                case 1: FlightGlobals.ActiveVessel = new Vessel(); break;
                case 2: ship.id = Guid.NewGuid(); break;
                case 3: ship.parts.Reverse(); break;
                case 4: b.part.Resources.Clear(); break;
                case 5: b.part.Resources[0] = new PartResource { part = b.part, amount = 10 }; break;
                case 6: b.part.crossfeedPartSet.Feed = null; break;
                case 7: GameVariables.Instance.Unlocked = false; break;
                case 8: b.info.resourceTransferMode = ResourceTransferMode.NONE; break;
                case 9: b.info.resourceFlowMode = ResourceFlowMode.NO_FLOW; break;
                case 10: ship.ActionGroups.ThrowOnRcs = true; break;
            }
            check(view.Commit() != null && a.amount == 90 && b.amount == 10 && a.flowState &&
                !ship.ActionGroups[KSPActionGroup.Light] && !ship.ActionGroups[KSPActionGroup.RCS],
                "resume rejection or rollback " + change);
            GameVariables.Instance.Unlocked = true;
        }
        view = Draft(out ship, out a, out b);
        b.part.crossfeedPartSet.Feed = null;
        HighLogic.CurrentGame.Parameters.ResourceTransferObeyCrossfeed = false;
        check(view.Commit() == null && b.amount == 55, "stock crossfeed setting disabled");
        HighLogic.CurrentGame.Parameters.ResourceTransferObeyCrossfeed = true;
    }
}

namespace UnityEngine { internal static class Debug { internal static void LogError(string _) { } } }
internal static class FlightGlobals { internal static Vessel ActiveVessel; }
internal enum KSPActionGroup { RCS, Light }
internal enum ResourceFlowMode { ALL_VESSEL, NO_FLOW }
internal enum ResourceTransferMode { PUMP, NONE }
internal enum SpaceCenterFacility { ResearchAndDevelopment }
internal sealed class Vessel
{
    internal bool loaded = true, resourcesDirty;
    internal Guid id = Guid.NewGuid();
    internal readonly List<Part> parts = new List<Part>();
    internal readonly Groups ActionGroups = new Groups();
}
internal sealed class Groups
{
    private readonly bool[] current = new bool[2];
    internal bool ThrowOnRcs;
    internal bool this[KSPActionGroup group] => current[(int)group];
    internal void SetGroup(KSPActionGroup group, bool value)
    {
        if (ThrowOnRcs && group == KSPActionGroup.RCS) throw new InvalidOperationException("Binding failed.");
        current[(int)group] = value;
    }
}
internal sealed class Part
{
    internal Vessel vessel;
    internal uint flightID;
    internal readonly ResourceList Resources = new ResourceList();
    internal Part partInfo => this;
    internal string title => "Fixture tank";
    internal Part crossfeedPartSet => this;
    internal Part Feed;
    internal bool ContainsPart(Part part) => Feed == part;
}
internal sealed class ResourceList : List<PartResource>
{
    internal bool Contains(string name) => Get(name) != null;
    internal PartResource Get(string name) => Find(r => r.resourceName == name);
}
internal sealed class PartResource
{
    internal Part part;
    internal double amount, maxAmount = 100;
    internal string resourceName => "LiquidFuel";
    internal string displayName => "Liquid fuel";
    internal PartResource info => this;
    internal bool isVisible = true, isTweakable = true, flowState = true;
    internal ResourceFlowMode resourceFlowMode = ResourceFlowMode.ALL_VESSEL;
    internal ResourceTransferMode resourceTransferMode = ResourceTransferMode.PUMP;
}
internal static class HighLogic { internal static readonly Game CurrentGame = new Game(); }
internal sealed class Game
{
    internal enum Modes { CAREER }
    internal Modes Mode => Modes.CAREER;
    internal readonly GameParameters Parameters = new GameParameters();
}
internal sealed class GameParameters
{
    internal sealed class AdvancedParams { }
    internal bool ResourceTransferObeyCrossfeed = true;
    internal GameParameters CustomParams<T>() => this;
}
internal sealed class GameVariables
{
    internal static readonly GameVariables Instance = new GameVariables();
    internal bool Unlocked = true;
    internal bool UnlockedFuelTransfer(float _) => Unlocked;
}
internal static class ScenarioUpgradeableFacilities
{
    internal static float GetFacilityLevel(SpaceCenterFacility _) => 1;
}
