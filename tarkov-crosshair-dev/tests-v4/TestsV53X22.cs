// v5.3 (X22, Leo 30 Nov 2026): 侧头加速曲线 (LeanCurveOn / LeanCurveMs / LeanCurveSpeeds, LeanCurve.cs). Off = the old LeanMs ease
// bit for bit; on = lean in / out / Q<->E along the 5-point curve over LeanCurveMs; 最新推荐 on, 500 ms, 0/75/100/75/0;
// the frozen v5.2 slot unchanged; the editor is 高级设置 only.
using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace TarkovCrosshair.Tests
{
    static partial class Program
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void V53X22Init() { V53X22Tests(); }

        static string X22Json(Profile p)
        {
            DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(Profile));
            using (MemoryStream ms = new MemoryStream()) { ser.WriteObject(ms, p); return Encoding.UTF8.GetString(ms.ToArray()); }
        }

        /// <summary>Random Q / E / move trace; hash of the offsets and the lean.</summary>
        static ulong X22Hash(Profile p, GlobalSettings g, int seed, int frames)
        {
            MotionEngine e = new MotionEngine(); e.GameFocused = true; e.OwnForeground = true;
            Random rnd = new Random(seed);
            InputState s = new InputState();
            ulong h = 1469598103934665603UL;
            for (int k = 0; k < frames; k++)
            {
                if (rnd.Next(12) == 0)
                {
                    s = new InputState();
                    s.LeanL = rnd.Next(3) == 0; s.LeanR = rnd.Next(3) == 0; s.Left = rnd.Next(5) == 0; s.Fwd = rnd.Next(5) == 0;
                }
                double dt = rnd.Next(3) == 0 ? 1.0 / 60 : rnd.Next(2) == 0 ? 1.0 / 144 : 1.0 / 240;
                e.Update(dt, s, p, g, PreviewMode.Live, 1.0);
                h = (h ^ (ulong)BitConverter.DoubleToInt64Bits(e.OffsetX)) * 1099511628211UL;
                h = (h ^ (ulong)BitConverter.DoubleToInt64Bits(e.OffsetY)) * 1099511628211UL;
                h = (h ^ (ulong)BitConverter.DoubleToInt64Bits(e.Lean)) * 1099511628211UL;
            }
            return h;
        }

        static void V53X22Tests()
        {
            GlobalSettings g0 = GlobalSettings.CreateDefault();
            // X22-1 off = the old ease bit for bit (reference formula), and the curve fields are ignored while off
            {
                string d = "";
                Profile p = Profile.CreateLeoDefault("a"); p.LeanCurveOn = false; p.LeanMs = 280; p.LeanTapRevOn = false; // X25: off = the lean before X25
                MotionEngine e = new MotionEngine(); e.GameFocused = true; e.OwnForeground = true;
                Random rnd = new Random(22); InputState s = new InputState(); double refLean = 0;
                for (int k = 0; k < 6000 && d.Length == 0; k++)
                {
                    if (rnd.Next(15) == 0) { s = new InputState(); s.LeanL = rnd.Next(3) == 0; s.LeanR = rnd.Next(3) == 0; }
                    double dt = rnd.Next(2) == 0 ? 1.0 / 144 : 1.0 / 60;
                    e.Update(dt, s, p, g0, PreviewMode.Live, 1.0);
                    refLean += (e.LeanTarget - refLean) * (1.0 - Math.Exp(-dt / (p.LeanMs / 3000.0)));
                    if (BitConverter.DoubleToInt64Bits(e.Lean) != BitConverter.DoubleToInt64Bits(refLean)) d += "frame " + k + " lean " + e.Lean + " ref " + refLean + "; ";
                }
                Profile q = p.Clone(); q.LeanCurveMs = 37; q.LeanCurveSpeeds = new double[] { 100, 0, 100, 0, 5 };
                for (int seed = 1; seed <= 3; seed++)
                    if (X22Hash(p, g0, seed, 5000) != X22Hash(q, g0, seed, 5000)) d += "fields not ignored seed " + seed + "; ";
                Profile v = Profile.CreateLeoDefaultV52("v52");
                if (v.LeanCurveOn) d += "v52 slot curve on; ";
                Check("X22-1 侧头加速曲线 off: lean = the old LeanMs ease bit for bit; LeanCurveMs / Speeds ignored while off", d.Length == 0, d);
            }
            // X22-2 on, linear points: full lean exactly at LeanCurveMs (not before), midway = the curve's position; out and Q<->E
            {
                string d = "";
                Profile p = Profile.CreateLeoDefault("b"); p.LeanCurveOn = true; p.LeanCurveMs = 500;
                p.LeanCurveSpeeds = new double[] { 0, 25, 50, 75, 100 };
                foreach (double fps in new double[] { 60, 144, 240 })
                {
                    MotionEngine e = new MotionEngine(); e.GameFocused = true; e.OwnForeground = true;
                    InputState s = new InputState(); s.LeanR = true;
                    double dt = 1.0 / fps, t = 0; bool full = false; double fullAt = -1, mid = double.NaN;
                    for (int k = 0; k < 400; k++)
                    {
                        e.Update(dt, s, p, g0, PreviewMode.Live, 1.0); t += dt * 1000;
                        if (Math.Abs(t - 250) < dt * 500 && double.IsNaN(mid)) mid = e.Lean;
                        if (!full && e.Lean >= 1) { full = true; fullAt = t; }
                        if (t < 500 - 1e-6 && e.Lean >= 1) d += fps + " full early at " + F(t) + "; ";
                    }
                    if (!full || fullAt > 500 + dt * 1000 + 1e-6) d += fps + " full at " + F(fullAt) + "; ";
                    if (e.Lean != 1) d += fps + " not held at 1; ";
                    // release: back to 0 within LeanCurveMs
                    s = new InputState(); double tb = 0;
                    while (e.Lean > 0 && tb < 2000) { e.Update(dt, s, p, g0, PreviewMode.Live, 1.0); tb += dt * 1000; }
                    if (tb > 500 + dt * 1000 + 1e-6 || e.Lean != 0) d += fps + " out " + F(tb) + "; ";
                }
                // pure model: midpoint of a fresh lean = Progress(linear, 0.5) = 0.25; full Q -> full E in exactly LeanCurveMs
                LeanCurve lc = new LeanCurve(); double l = 0;
                for (int k = 0; k < 50; k++) l = lc.Step(5, l, 1, 500, p.LeanCurveSpeeds);
                if (Math.Abs(l - MotionCurve.Progress(p.LeanCurveSpeeds, 0.5)) > 1e-9) d += "mid " + l + "; ";
                for (int k = 0; k < 60; k++) l = lc.Step(5, l, -1, 500, p.LeanCurveSpeeds); // Q<->E leg from 0.25
                l = 0; lc = new LeanCurve();
                for (int k = 0; k < 100; k++) l = lc.Step(5, l, -1, 500, p.LeanCurveSpeeds);
                if (l != -1) d += "Q not full; ";
                double ts = 0;
                while (l < 1 && ts < 2000) { l = lc.Step(5, l, 1, 500, p.LeanCurveSpeeds); ts += 5; if (ts < 500 - 1e-9 && l >= 1) d += "switch early; "; }
                if (Math.Abs(ts - 500) > 5 + 1e-9) d += "switch took " + ts + "; ";
                Check("X22-2 侧头加速曲线 on (0/25/50/75/100, 500 ms): full lean at 500 ms (60/144/240 fps), back in ≤500 ms, Q→E in 500 ms", d.Length == 0, d);
            }
            // X22-3 built-in 最新推荐 has the new values; new / blank profiles and old files: off
            {
                string d = "";
                Profile p = Profile.CreateLeoDefault("c");
                if (!p.LeanCurveOn || p.LeanCurveMs != 700 /* X25: Leo's final file */ || p.LeanCurveSpeeds == null || string.Join(",", p.LeanCurveSpeeds) != "0,75,100,75,0")
                    d += "default " + p.LeanCurveOn + " " + p.LeanCurveMs + " " + (p.LeanCurveSpeeds == null ? "null" : string.Join(",", p.LeanCurveSpeeds)) + "; ";
                if (new Profile().LeanCurveOn || new Profile().LeanCurveMs != 300 || string.Join(",", new Profile().LeanCurveSpeeds) != "0,25,50,75,100") d += "new Profile values; ";
                // an old file (no LeanCurve* keys) reads off with the built-in values behind
                string j = X22Json(p);
                j = System.Text.RegularExpressions.Regex.Replace(j, "\"LeanCurveOn\":(true|false),?", "");
                j = System.Text.RegularExpressions.Regex.Replace(j, "\"LeanCurveMs\":[0-9.]+,?", "");
                j = System.Text.RegularExpressions.Regex.Replace(j, "\"LeanCurveSpeeds\":\\[[^\\]]*\\],?", "");
                j = j.Replace(",}", "}");
                Profile r;
                using (MemoryStream ms = new MemoryStream(Encoding.UTF8.GetBytes(j))) r = (Profile)new DataContractJsonSerializer(typeof(Profile)).ReadObject(ms);
                r.Validate();
                if (r.LeanCurveOn || r.LeanCurveMs != LeanCurve.DefaultMs || r.LeanCurveSpeeds == null || r.LeanCurveSpeeds.Length != 5) d += "old file " + r.LeanCurveOn + " " + r.LeanCurveMs + "; ";
                // clamps
                Profile c = p.Clone(); c.LeanCurveMs = 5; c.LeanCurveSpeeds = new double[] { -5, 200, 50 }; c.Validate();
                if (c.LeanCurveMs != 20 || c.LeanCurveSpeeds.Length != 5) d += "clamp " + c.LeanCurveMs + "; ";
                Profile c2 = p.Clone(); c2.LeanCurveMs = 9999; c2.LeanCurveSpeeds = new double[] { -5, 200, 50, 1, 2 }; c2.Validate();
                if (c2.LeanCurveMs != 2000 || c2.LeanCurveSpeeds[0] != 0 || c2.LeanCurveSpeeds[1] != 100) d += "clamp2; ";
                Check("X22-3 最新推荐: 侧头加速曲线 on, 500 ms, 0/75/100/75/0; new profiles and old files off (300 ms linear behind the switch); 20..2000 ms, 0..100", d.Length == 0, d);
            }
            // X22-4 save / load round trip and Clone (deep copy of the speeds)
            {
                string d = "";
                GlobalSettings g = GlobalSettings.CreateDefault();
                Profile p = g.FindProfile(g.ActiveProfile) ?? g.Profiles[0];
                p.LeanCurveOn = true; p.LeanCurveMs = 730; p.LeanCurveSpeeds = new double[] { 5, 15, 35, 65, 95 };
                GlobalSettings r; string err;
                if (!SettingsIO.TryParse(SettingsIO.Serialize(g), out r, out err)) d += "parse " + err + "; ";
                else
                {
                    Profile q = r.FindProfile(p.Name);
                    if (!q.LeanCurveOn || q.LeanCurveMs != 730 || string.Join(",", q.LeanCurveSpeeds) != "5,15,35,65,95") d += "values; ";
                    if (X22Json(q) != X22Json(p)) d += "profile differs; ";
                    q.LeanCurveOn = false;
                    GlobalSettings r2;
                    if (!SettingsIO.TryParse(SettingsIO.Serialize(r), out r2, out err) || r2.FindProfile(p.Name).LeanCurveOn) d += "off round trip; ";
                }
                Profile cl = p.Clone(); cl.LeanCurveSpeeds[0] = 99;
                if (p.LeanCurveSpeeds[0] != 5) d += "clone shares the speeds array; ";
                Check("X22-4 侧头加速曲线 survives save / load (on and off); Clone copies the speeds", d.Length == 0, d);
            }
            // X22-5 frozen v5.2 slot unchanged; UI: main view = one checkbox, editor inside AdvOnly
            {
                string d = "";
                if (X19Fnv(LeoDefaultV52Json.Text) != X19V52TextHash) d += "LeoDefaultV52Json.Text changed; ";
                if (LeoDefaultV52Json.Text.Contains("LeanCurve")) d += "v52 text has LeanCurve; ";
                string src = File.ReadAllText(Path.Combine(UiSrcDir(), "SettingsForm.PageLeanHand.cs"));
                if (!src.Contains("Check(\"侧头加速曲线\"")) d += "no main checkbox; ";
                if (!src.Contains("Section gc = BuildLeanCurve();") || !src.Contains("AdvOnly(gc);")) d += "editor not AdvOnly; ";
                int b = src.IndexOf("private Section BuildLeanCurve()");
                int n = src.IndexOf("new CurveEditor()");
                if (b < 0 || n < b || src.IndexOf("new CurveEditor()", n + 1) >= 0) d += "CurveEditor outside BuildLeanCurve; ";
                if (!src.Contains("在顶部「高级设置」里")) d += "no 高级设置 hint; ";
                if (!src.Contains("\"和移动曲线一样\"")) d += "no copy button; ";
                Check("X22-5 v5.2 slot unchanged; 侧身 page: 「侧头加速曲线」 checkbox in the main view, 侧身曲线 editor 高级设置 only (+ hint)", d.Length == 0, d);
            }
        }
    }
}
