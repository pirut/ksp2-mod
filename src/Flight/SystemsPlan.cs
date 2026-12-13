using System;
using System.Collections.Generic;

namespace Farbound
{
    internal struct TankState
    {
        internal readonly uint Part;
        internal readonly string Resource;
        internal readonly double Capacity;
        internal readonly bool CanLock, CanPump;
        internal bool Open;
        internal double Amount;

        internal TankState(uint part, string resource, double amount, double capacity, bool open, bool canLock, bool canPump)
        {
            Part = part;
            Resource = resource;
            Amount = amount;
            Capacity = capacity;
            Open = open;
            CanLock = canLock;
            CanPump = canPump;
        }

        internal bool Valid => Amount >= 0 && Capacity > 0 && Amount <= Capacity &&
                               DriveMath.Finite(Capacity) && !string.IsNullOrEmpty(Resource);
        internal bool Matches(TankState other) =>
            Part == other.Part && Resource == other.Resource && Capacity.Equals(other.Capacity) &&
            Amount.Equals(other.Amount) && Open == other.Open && CanLock == other.CanLock && CanPump == other.CanPump;
    }

    internal enum SystemEdit { Transfer, Flow, Lights, Rcs }
    internal enum PumpMode { Tenth, Half, Fill, Balance }
    internal enum PauseAction { Wait, Relinquish, Discard, Apply }

    internal readonly struct SystemOrder
    {
        internal readonly SystemEdit Kind;
        internal readonly int From, To;
        internal readonly bool Enable;
        internal readonly double Units;

        internal SystemOrder(SystemEdit kind, bool enable, int from = -1, int to = -1, double units = 0)
        {
            Kind = kind;
            From = from;
            To = to;
            Enable = enable;
            Units = units;
        }
    }

    // All changes are made on a private projection. Replaying the queue on newly
    // sampled state is a precondition for committing any tank or group change.
    internal sealed class SystemsPlan
    {
        private const int MaxOrders = 64;
        private readonly TankState[] initial;
        private readonly bool initialLights, initialRcs;
        private readonly List<SystemOrder> orders = new List<SystemOrder>();
        internal readonly TankState[] Tanks;
        internal int Count => orders.Count;
        internal bool Lights { get; private set; }
        internal bool Rcs { get; private set; }
        internal SystemOrder Order(int i) => orders[i];
        internal bool Changed(int i) => !initial[i].Matches(Tanks[i]);

        // Only the planner's own pause may be resumed. A menu or a different
        // owner resuming first invalidates even an already clicked Apply.
        internal static PauseAction Resolve(bool paused, bool stockMenu, bool valid, PauseAction requested)
        {
            if (!paused || stockMenu) return PauseAction.Relinquish;
            if (!valid) return PauseAction.Discard;
            return requested;
        }

        internal SystemsPlan(TankState[] current, bool lights, bool rcs)
        {
            initial = (TankState[])current.Clone();
            Tanks = (TankState[])current.Clone();
            Lights = initialLights = lights;
            Rcs = initialRcs = rcs;
        }

        internal string Preview(int from, int to, PumpMode mode, out SystemOrder order)
        {
            order = default(SystemOrder);
            if (from < 0 || from >= Tanks.Length || to < 0 || to >= Tanks.Length || from == to)
                return "Select two different tanks.";
            TankState a = Tanks[from], b = Tanks[to];
            if (!a.Valid || !b.Valid || a.Part == b.Part || a.Resource != b.Resource || !a.CanPump || !b.CanPump)
                return "Choose two transferable tanks of the same resource.";
            if (!a.Open || !b.Open) return "Unlock both tanks before transferring.";
            double move;
            switch (mode)
            {
                case PumpMode.Tenth: move = a.Amount * 0.1; break;
                case PumpMode.Half: move = a.Amount * 0.5; break;
                case PumpMode.Fill: move = a.Amount; break;
                case PumpMode.Balance:
                    move = a.Amount - a.Capacity * ((a.Amount + b.Amount) / (a.Capacity + b.Capacity));
                    if (move < 0) return "Swap tanks to balance from the fuller one.";
                    break;
                default: return "Select a transfer mode.";
            }
            move = Math.Min(move, b.Capacity - b.Amount);
            if (a.Resource == "FarboundPulseCell") move = Math.Floor(move);
            if (!(move > 1e-9) || !DriveMath.Finite(move) || move > a.Amount ||
                a.Amount - move == a.Amount || b.Amount + move == b.Amount)
                return "No room or no transferable units for this move.";
            order = new SystemOrder(SystemEdit.Transfer, false, from, to, move);
            return null;
        }

        internal string Queue(SystemOrder order)
        {
            if (orders.Count >= MaxOrders) return "Batch full. Resume or undo an edit.";
            if ((order.Kind != SystemEdit.Transfer && order.To != -1) ||
                ((order.Kind == SystemEdit.Lights || order.Kind == SystemEdit.Rcs) && order.From != -1))
                return "Invalid command target.";
            switch (order.Kind)
            {
                case SystemEdit.Transfer:
                    if (order.From < 0 || order.From >= Tanks.Length || order.To < 0 || order.To >= Tanks.Length)
                        return "Tanks unavailable.";
                    TankState a = Tanks[order.From], b = Tanks[order.To];
                    if (!a.Valid || !b.Valid || !a.Open || !b.Open || !a.CanPump || !b.CanPump ||
                        a.Part == b.Part || a.Resource != b.Resource || !(order.Units > 0) ||
                        order.Units > a.Amount || order.Units > b.Capacity - b.Amount ||
                        a.Amount - order.Units == a.Amount || b.Amount + order.Units == b.Amount ||
                        (a.Resource == "FarboundPulseCell" && order.Units != Math.Floor(order.Units)))
                        return "Transfer unavailable.";
                    Tanks[order.From].Amount -= order.Units;
                    Tanks[order.To].Amount = Math.Min(b.Capacity, b.Amount + order.Units);
                    break;
                case SystemEdit.Flow:
                    if (order.From < 0 || order.From >= Tanks.Length || !Tanks[order.From].CanLock ||
                        !Tanks[order.From].Valid || Tanks[order.From].Open == order.Enable)
                        return "Flow control unavailable.";
                    Tanks[order.From].Open = order.Enable;
                    break;
                case SystemEdit.Rcs: Rcs = order.Enable; break;
                case SystemEdit.Lights: Lights = order.Enable; break;
                default: return "Unknown command.";
            }
            orders.Add(order);
            return null;
        }

        internal void Reset(bool undo)
        {
            int keep = undo ? Math.Max(0, Count - 1) : 0;
            SystemOrder[] prior = orders.ToArray();
            orders.Clear();
            Array.Copy(initial, Tanks, initial.Length);
            Lights = initialLights;
            Rcs = initialRcs;
            for (int i = 0; i < keep; i++) Queue(prior[i]);
        }

        internal string Validate(TankState[] current, bool lights, bool rcs, Func<int, int, bool> canPump)
        {
            if (current == null || current.Length != initial.Length || lights != initialLights || rcs != initialRcs)
                return "Vessel systems changed.";
            SystemsPlan check = new SystemsPlan(current, lights, rcs);
            foreach (SystemOrder order in orders)
            {
                if (order.From >= 0 && !initial[order.From].Matches(current[order.From]) ||
                    order.To >= 0 && !initial[order.To].Matches(current[order.To]))
                    return "Tank state changed.";
                if (order.Kind == SystemEdit.Transfer && (canPump == null || !canPump(order.From, order.To)))
                    return "Transfer path unavailable.";
                string issue = check.Queue(order);
                if (issue != null) return issue;
            }
            // Ignore unrelated live changes. Every projected write must be
            // reproducible by the command list, including a net zero result.
            for (int i = 0; i < Tanks.Length; ++i)
                if (Changed(i) != check.Changed(i) || (Changed(i) && !Tanks[i].Matches(check.Tanks[i])))
                    return "Draft and replay disagree.";
            return null;
        }
    }
}
