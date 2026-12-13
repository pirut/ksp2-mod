using System;
using System.Collections.Generic;

namespace Farbound
{
    // Input consists only of records from the live probe. Never collect player,
    // vessel or file names. World scope is chosen by the player, not inferred
    // from absence of all the optional bodies.
    internal sealed class CatalogReport
    {
        internal readonly List<string> Problems = new List<string>();
        internal readonly List<string> Mods = new List<string>();
        private readonly HashSet<string> observed = new HashSet<string>(StringComparer.Ordinal);
        private bool manager, kopernicus, kerbalism, systemsSeen, instrumentsSeen;
        internal int Parts, Resources, Experiments, Bodies;
        internal bool Worlds, Omitted;

        internal void Accept(string record)
        {
            string[] fields = record.Split(' ');
            if (fields.Length == 2)
            {
                if (fields[0] == "systems") { Worlds = fields[1] == "detected"; systemsSeen = true; }
                else if (fields[0] == "instruments") { Omitted = fields[1] == "omitted"; instrumentsSeen = true; }
                return;
            }
            if (fields.Length != 3 || !observed.Add(fields[0] + " " + fields[1]))
            {
                Problems.Add("Incomplete or duplicate catalog entry.");
                return;
            }
            if (fields[0] == "mod")
            {
                bool present = fields[2] != "absent";
                if (fields[1] == "ModuleManager") manager = present;
                if (fields[1] == "Kopernicus") kopernicus = present;
                if (fields[1] == "Kerbalism") kerbalism = present;
                if (present) Mods.Add(fields[1] + " " + fields[2]);
                return;
            }
            if (fields[2] != "ok")
            {
                Problems.Add(fields[1] + "   /   " + fields[0] + " check failed (" + fields[2] + ")");
                return;
            }
            switch (fields[0])
            {
                case "part": Parts++; break;
                case "body": Bodies++; break;
                case "resource": Resources++; break;
                case "experiment": Experiments++; break;
            }
        }

        internal void Finish(bool expectWorlds, string gameVersion)
        {
            if (gameVersion != "1.12.5") Problems.Add("This preview targets KSP 1.12.5.");
            if (!manager) Problems.Add("ModuleManager was not detected.");
            if (!systemsSeen || !instrumentsSeen) Problems.Add("The catalog scan did not finish.");
            if (Worlds != expectWorlds) Problems.Add(expectWorlds ? "Expected the two new stars. Check the full install." :
                "Star pack detected. Check that you selected the correct archive.");
            if (Worlds && !kopernicus) Problems.Add("The new systems require Kopernicus.");
            if (Omitted && !kerbalism) Problems.Add("Science instruments were skipped without Kerbalism.");
            int instruments = Omitted ? 0 : 9;
            if (Parts != 34 + instruments + (Worlds ? 1 : 0) || Resources != 9 ||
                Experiments != instruments || Bodies != (Worlds ? 15 : 2))
                Problems.Add("Catalog counts differ. Check the matching preview archive and dependencies.");
        }
    }
}
