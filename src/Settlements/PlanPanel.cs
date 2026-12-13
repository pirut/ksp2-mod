using System;
using System.Collections.Generic;
using UnityEngine;

namespace Farbound
{
    internal static class PlanPanel
    {
        private static Settlement owner;
        private static SitePlan installed, draft;
        private static readonly Stack<SitePlan> undo = new Stack<SitePlan>();
        private static Block tool = Block.Link;
        private static string message;
        private static readonly string[] Help =
        {
            "Erase a block. Rebuild the same type elsewhere in this draft to move it free.",
            "", "Extends a corridor or surface road across an empty tile.",
            "Adds a solar canopy with battery storage.", "Houses four more workers.",
            "Feeds four people per shift.", "Welcomes an extra recruit for each new discovery.",
            "Adds space for 120 kits, 1,200 ore and 1,200 fuel.", "Adds a processing line and pellet refining.",
            "Adds a line to the surface mine.", "Surveys deeper seams for 25% more ore across this site.",
            "Collects power on worlds with air.", "Taps heat in solid ground.",
            "Enables shipbuilding. Move the control to set the launch direction from HQ."
        };

        private static void Reset(Settlement site)
        {
            owner = site;
            draft = installed = site.Plan;
            undo.Clear();
            message = "";
        }

        private static void Paint(SitePlan next)
        {
            if (next == draft) return;
            if (undo.Count == 100) undo.Clear();
            undo.Push(draft);
            draft = next;
            message = "";
        }

        internal static void Draw(Settlement site)
        {
            if (owner != site || installed != site.Plan) Reset(site);
            var body = FlightGlobals.Bodies.Find(b => b != null && b.bodyName == site.Body);
            bool air = body != null && body.atmosphere;
            if (!SitePlan.Allowed(tool, site.Orbital, air)) tool = Block.Link;
            int price = draft.Quote(installed);
            string problem = draft.Problem(site.Orbital, air);
            Color original = GUI.color;
            GUILayout.BeginHorizontal();
            GUILayout.Label(site.Orbital ? "Dock plan" : "Ground plan    /    North up");
            GUILayout.FlexibleSpace();
            GUI.color = draft.Balance < 0 || price > site.Stock(Freight.Kits) ? new Color(1,.56f,.38f) : new Color(.55f,1,.86f);
            GUILayout.Label("Power " + draft.Balance.ToString("+0;-0;0") + "    /    " +
                (price < 0 ? "Recover " + -price : "Spend " + price) + " kits");
            GUI.color = original;
            GUILayout.EndHorizontal();

            for (int row = 0; row < SitePlan.Height; ++row)
            {
                GUILayout.BeginHorizontal();
                for (int col = 0; col < SitePlan.Width; ++col)
                {
                    int i = row * SitePlan.Width + col;
                    var kind = draft[i];
                    GUI.color = kind == Block.Hearth ? new Color(1,.78f,.36f) :
                        kind != installed[i] ? new Color(.56f,1,.85f) :
                        kind == Block.Empty ? new Color(.52f,.65f,.74f) : new Color(.63f,.84f,1);
                    if (GUILayout.Button(SitePlan.Codes[(int)kind], GUILayout.Width(48), GUILayout.Height(24)))
                        Paint(draft.Paint(i, tool));
                }
                GUI.color = original;
                GUILayout.EndHorizontal();
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Undo") && undo.Count != 0) { draft = undo.Pop(); message = ""; }
            if (GUILayout.Button("Reset draft")) Reset(site);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && draft != installed && problem == null && site.Online && price <= site.Stock(Freight.Kits);
            if (GUILayout.Button("Build changes"))
            {
                string error = site.Install(draft, air);
                if (error == null) Reset(site);
                message = error ?? "Construction complete.";
            }
            GUI.enabled = enabled;
            GUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(message)) GUILayout.Label(message);
            if (problem != null) GUILayout.Label(problem);
            else if (price > site.Stock(Freight.Kits)) GUILayout.Label("Deliver more kits to this site first.");
            else if (draft.Port >= 0 && !site.Orbital)
                GUILayout.Label("Marked pad   /   " + SitePlan.Apron + " m from HQ on bearing " + draft.Heading.ToString("0.0") + "°. Check terrain before release.");
            int count = 0;
            for (int i = 0; i < SitePlan.Prices.Length; i++)
            {
                Block b = (Block)i;
                if (!SitePlan.Allowed(b, site.Orbital, air)) continue;
                if (count % 4 == 0) GUILayout.BeginHorizontal();
                string name = b == Block.Empty ? "Erase" : b == Block.Array ? "Solar" :
                    b == Block.Port ? (site.Orbital ? "Dock" : "Pad") : b.ToString();
                GUI.color = tool == b ? new Color(.45f,1,.8f) : original;
                if (GUILayout.Button(name, GUILayout.Width(116))) tool = b;
                GUI.color = original;
                if (++count % 4 == 0) GUILayout.EndHorizontal();
            }
            if (count % 4 != 0) GUILayout.EndHorizontal();
            int index = (int)tool;
            GUILayout.Label((tool == Block.Empty ? "Erase" : SitePlan.Codes[index]) + "    /    " + SitePlan.Prices[index] +
                " kits    /    " + SitePlan.Power[index].ToString("+0;-0;0") + " power");
            GUILayout.Label(tool == Block.Port && site.Orbital ? "Enables fabrication and orbital release." : Help[index]);
            GUILayout.Label("Choose a tool, then a tile. Connect to HQ. Removal recovers half the kits, rounded down. Apply before switching sites. District structures have no collision.");
        }
    }
}
