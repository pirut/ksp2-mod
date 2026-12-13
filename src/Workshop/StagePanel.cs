using System;
using System.Collections.Generic;
using UnityEngine;

namespace Farbound
{
    public static partial class WorkshopPanel
    {
        private static readonly string[] Environments = { "Vacuum", "Sea level", "Local conditions" };
        private static readonly List<CelestialBody> worlds = new List<CelestialBody>();
        private static readonly Dictionary<int, BurnMix> mixtures = new Dictionary<int, BurnMix>();
        private static readonly List<int> unknownStages = new List<int>();
        private static readonly List<DeltaVStageInfo> liveStages = new List<DeltaVStageInfo>();
        private static bool local, showEngines;
        private static int world;
        private static string kilometres = "0";
        private static float throttle = 100;

        private static void ResetEnvironment()
        {
            local = showEngines = false;
            vacuum = true;
            worlds.Clear();
            world = 0;
            kilometres = "0";
            throttle = 100;
        }

        private static bool Conditions(out double pressure, out double gravity)
        {
            pressure = gravity = 0;
            if (worlds.Count == 0 && FlightGlobals.Bodies != null)
            {
                foreach (CelestialBody b in FlightGlobals.Bodies)
                {
                    if (b == null || b.isStar || !(b.Radius > 0 && b.gravParameter > 0)) continue;
                    if (b.isHomeWorld) world = worlds.Count;
                    worlds.Add(b);
                }
            }
            if (worlds.Count == 0)
            {
                GUILayout.Label("Waiting for the planetary system.");
                return false;
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", GUILayout.Width(30))) world = (world + worlds.Count - 1) % worlds.Count;
            GUILayout.Label(worlds[world].bodyName, GUILayout.Width(122));
            if (GUILayout.Button(">", GUILayout.Width(30))) world = (world + 1) % worlds.Count;
            GUILayout.Label("Altitude (km)");
            GUI.SetNextControlName("FarboundInputStageAltitude");
            kilometres = GUILayout.TextField(kilometres, 12, GUILayout.Width(84));
            if (GUILayout.Button("Zero")) kilometres = "0";
            GUILayout.EndHorizontal();
            CelestialBody body = worlds[world];
            throttle = Slider("Throttle", throttle, 1, 100, 1, "%");
            double height;
            if (!Number(kilometres, out height) || (body.sphereOfInfluence > 0
                && height * 1000 + body.Radius >= body.sphereOfInfluence))
            {
                GUILayout.Label("Enter a non-negative altitude inside the chosen body's sphere of influence.");
                return false;
            }
            height *= 1000;
            gravity = BurnMix.Gravity(body.gravParameter, body.Radius, height);
            pressure = body.atmosphere && height < body.atmosphereDepth ? body.GetPressure(height) / 101.325 : 0;
            GUILayout.Label(string.Format("{0}   {1:N3} atm    {2:N3} m/s²    Throttle-locked motors stay at full power.",
                body.bodyName, pressure, gravity));
            return pressure >= 0 && gravity > 0;
        }

        private static bool Sample(DeltaVStageInfo info, double pressure, out BurnMix mix)
        {
            mix = new BurnMix();
            if (info.enginesActiveInStage == null) return false;
            foreach (DeltaVEngineInfo entry in info.enginesActiveInStage)
            {
                ModuleEngines engine = entry == null ? null : entry.engine;
                if (engine == null || entry.requiresAir || engine.atmosphereCurve == null
                    || engine.useAtmCurve || engine.atmChangeFlow || engine.useVelCurve
                    || engine.useAtmCurveIsp || engine.useVelCurveIsp || engine.useThrottleIspCurve
                    || engine.independentThrottle || engine.useThrustCurve) return false;
                if (!mix.Add(entry.thrustVac, entry.ispVac, engine.atmosphereCurve.Evaluate(0),
                    Math.Max(0, engine.atmosphereCurve.Evaluate((float)pressure)), throttle / 100.0,
                    engine.throttleLocked)) return false;
            }
            return mix.Engines > 0;
        }

        private static bool Analyze(VesselDeltaV dv)
        {
            int mode = GUILayout.Toolbar(local ? 2 : vacuum ? 0 : 1, Environments);
            local = mode == 2;
            vacuum = mode != 1;
            double pressure = 0, gravity = 0;
            if (local && !Conditions(out pressure, out gravity)) return false;
            if (Event.current.type == EventType.Layout)
            {
                stages.Clear();
                mixtures.Clear();
                unknownStages.Clear();
                foreach (DeltaVStageInfo item in dv.OperatingStageInfo)
                {
                    if (item == null || (item.deltaVinVac <= 0 && item.deltaVatASL <= 0)) continue;
                    var stage = new PayloadStage(item.stage, item.startMass, item.endMass,
                        item.deltaVinVac, item.deltaVatASL, item.TWRASL, item.stageBurnTime);
                    if (!stage.Valid)
                    {
                        unknownStages.Add(item.stage);
                        continue;
                    }
                    if (local)
                    {
                        BurnMix mix;
                        PayloadStage result;
                        if (!Sample(item, pressure, out mix) || !mix.Project(stage, gravity, out result))
                        {
                            unknownStages.Add(item.stage);
                            continue;
                        }
                        stage = result;
                        mixtures[item.stage] = mix;
                    }
                    stages.Add(stage);
                }
                stages.Sort((a, b) => b.Number.CompareTo(a.Number));
            }
            if (unknownStages.Count > 0)
                GUILayout.Label("No estimate for stage(s) " + string.Join(", ", unknownStages) +
                    ". Check mass, engine simulation or air, speed and throttle dependencies. Partial results only.");
            if (stages.Count > 0) return true;
            if (unknownStages.Count == 0) GUILayout.Label("No powered stages with usable mass data. Check fuel, engine mode and staging.");
            return false;
        }

        private static void StageTable(double extra)
        {
            GUILayout.BeginVertical(GUI.skin.box);
            Row("Stage", "m/s", local ? "Local TWR" : "ASL TWR", "Burn (s)");
            if (local) showEngines = GUILayout.Toggle(showEngines, "Engine count, thrust and effective Isp");
            double biggest = 1, time = 0;
            foreach (PayloadStage stage in stages) biggest = Math.Max(biggest, stage.DeltaV(extra, vacuum));
            for (int i = 0; i < stages.Count; ++i)
            {
                PayloadStage stage = stages[i];
                double delta = stage.DeltaV(extra, vacuum);
                time += stage.Seconds;
                Row(stage.Number.ToString(), delta.ToString("N0"), stage.Twr(extra).ToString("N2"), stage.Seconds.ToString("N1"));
                Rect bar = GUILayoutUtility.GetRect(1, 4, GUILayout.ExpandWidth(true));
                if (Event.current.type == EventType.Repaint)
                {
                    Color old = GUI.color;
                    GUI.color = new Color(.09f, .15f, .18f);
                    GUI.DrawTexture(bar, Texture2D.whiteTexture);
                    GUI.color = stage.Twr(extra) < 1 ? new Color(.97f, .62f, .22f) : new Color(.3f, .76f, .8f);
                    bar.width *= (float)(delta / biggest);
                    GUI.DrawTexture(bar, Texture2D.whiteTexture);
                    GUI.color = old;
                }
                BurnMix mix;
                if (local && showEngines && mixtures.TryGetValue(stage.Number, out mix))
                    GUILayout.Label(string.Format("   {0} engine(s)    {1:N1} kN    {2:N1} s Isp",
                        mix.Engines, mix.Thrust, mix.Isp));
            }
            GUILayout.Label(string.Format("{0:N1} s powered    Bars show relative delta-v. Amber marks TWR below 1.", time));
            GUILayout.EndVertical();
        }

        private static void LiveStages(Vessel vessel)
        {
            VesselDeltaV info = vessel.VesselDeltaV;
            GUILayout.Label(vessel.vesselName + "    /    Live stages");
            if (info == null || !info.IsReady || info.OperatingStageInfo == null)
            {
                GUILayout.Label("Waiting for KSP to calculate the current stages.");
                return;
            }
            if (Event.current.type == EventType.Layout)
            {
                liveStages.Clear();
                foreach (DeltaVStageInfo stage in info.OperatingStageInfo)
                    if (stage != null && (stage.deltaVActual > 0 || stage.thrustActual > 0)) liveStages.Add(stage);
                liveStages.Sort((a, b) => b.stage.CompareTo(a.stage));
            }
            GUILayout.Label(string.Format("{0}    {1:N2} km ASL    Current pressure {2:N2} kPa",
                vessel.mainBody.bodyName, vessel.altitude / 1000, vessel.staticPressurekPa));
            if (liveStages.Count == 0)
            {
                GUILayout.Label("No operating stages reported.");
                return;
            }
            Row("Stage", "m/s", "TWR", "Burn (s)");
            foreach (DeltaVStageInfo stage in liveStages)
                Row(stage.stage.ToString(), stage.deltaVActual.ToString("N0"), stage.TWRActual.ToString("N2"),
                    stage.stageBurnTime.ToString("N1"));
            GUILayout.Label("KSP's current-condition estimates. Burn time assumes the stock simulation's engine settings.");
        }
    }
}
