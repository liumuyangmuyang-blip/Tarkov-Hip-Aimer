// v5.3 (X25, Leo 30 Nov 2026): 「短按和换向」 (Profile.TapRevOn: off = plain movement), 「侧头短按和换向」 (Profile.LeanTapRevOn +
// four lean tunables, LeanTapRev in LeanCurve.cs), 只在游戏前台显示 off by default, and 最新推荐 = Leo's FINAL settings
// (fixtures/leo-v53-1130-final-settings.json, profile 「Leo默认」).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace TarkovCrosshair.Tests
{
    static partial class Program
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void V53X25Init() { V53X25Tests(); }

        static MotionEngine X25Engine() { MotionEngine e = new MotionEngine(); e.GameFocused = true; e.OwnForeground = true; return e; }

        /// <summary>Lean trace: Q / E pressed by script (ms, 'Q' / 'E' / ' '), returns lean per frame.</summary>
        static List<double> X25Lean(Profile p, GlobalSettings g, double fps, double totalMs, Func<double, char> key)
        {
            MotionEngine e = X25Engine();
            List<double> l = new List<double>();
            double dt = 1.0 / fps;
            int n = (int)Math.Round(totalMs / 1000.0 * fps);
            for (int k = 0; k < n; k++)
            {
                double t = k * 1000.0 / fps;
                InputState s = new InputState(); char c = key(t); s.LeanL = c == 'Q'; s.LeanR = c == 'E';
                e.Update(dt, s, p, g, PreviewMode.Live, 1.0);
                l.Add(e.Lean);
            }
            return l;
        }

        static ulong X25LeanHash(Profile p, GlobalSettings g, int seed)
        {
            MotionEngine e = X25Engine();
            Random rnd = new Random(seed); InputState s = new InputState();
            ulong h = 1469598103934665603UL;
            for (int k = 0; k < 6000; k++)
            {
                if (rnd.Next(10) == 0) { s = new InputState(); s.LeanL = rnd.Next(3) == 0; s.LeanR = rnd.Next(3) == 0; s.Left = rnd.Next(4) == 0; s.Back = rnd.Next(5) == 0; }
                double dt = rnd.Next(3) == 0 ? 1.0 / 60 : rnd.Next(2) == 0 ? 1.0 / 144 : 1.0 / 240;
                e.Update(dt, s, p, g, PreviewMode.Live, 1.0);
                h = (h ^ (ulong)BitConverter.DoubleToInt64Bits(e.OffsetX)) * 1099511628211UL;
                h = (h ^ (ulong)BitConverter.DoubleToInt64Bits(e.OffsetY)) * 1099511628211UL;
                h = (h ^ (ulong)BitConverter.DoubleToInt64Bits(e.Lean)) * 1099511628211UL;
            }
            return h;
        }

        static string X25Src(string file) { return File.ReadAllText(Path.Combine(UiSrcDir(), file)); }

        static void V53X25Tests()
        {
            GlobalSettings g0 = GlobalSettings.CreateDefault();
            // X25-1 「短按和换向」 on = the movement before X25 bit for bit (v5.2 golden hashes at 60 / 144 / 240 fps, also with the
            // lean switch on: the trace has no Q / E), and the X19-4 blank golden
            {
                string d = "";
                ulong[] blank = { 0x1e06349ac4d0111dUL, 0x4720e75b035c5f81UL, 0xbd71208ab78feb3dUL };
                for (int i = 0; i < 3; i++)
                {
                    GlobalSettings g = GlobalSettings.CreateDefault(); int fr; double mx;
                    Profile p = Profile.CreateLeoDefaultV52("on");
                    if (!p.TapRevOn || !p.LeanTapRevOn) d += "v52 slot switches; ";
                    p.TapRevOn = true;
                    if (X19TraceHash(p, g, X21Fps[i], out fr, out mx) != X21Leo52[i]) d += "leo " + X21Fps[i] + "; ";
                    Profile q = Profile.CreateBlank("blank"); q.Dirs = Profile.CreateLeoDefaultV52("x").Dirs; q.CurveAD.DurationMs = 250; q.CurveWS.Speeds = new double[] { 100, 75, 50, 25, 0 };
                    q.CurveAD.ReturnOwn = false; q.CurveWS.ReturnOwn = false; q.TapRevOn = true;
                    if (X19TraceHash(q, g, X21Fps[i], out fr, out mx) != blank[i]) d += "blank " + X21Fps[i] + "; ";
                }
                Check("X25-1 「短按和换向」 on = movement before X25 bit for bit (v5.2 + blank golden hashes, 60 / 144 / 240 fps)", d.Length == 0, d);
            }
            // X25-2 off: a short tap travels like a hold (reaches the full offset), then comes back; on: only part way
            {
                string d = "";
                foreach (double fps in X21Fps)
                {
                    Profile on = Profile.CreateLeoDefault("t"), off = Profile.CreateLeoDefault("t"); off.TapRevOn = false;
                    List<X4Press> tap = X19Keys(100, 180, 'A'), hold = X19Keys(100, 1600, 'A');
                    double full = Math.Abs(X12ScriptMax(off, hold, 2600, fps));
                    double offMax = Math.Abs(X12ScriptMax(off, tap, 2600, fps)), onMax = Math.Abs(X12ScriptMax(on, tap, 2600, fps));
                    if (!(full > 50) || Math.Abs(offMax - full) > 1e-9) d += fps + ": off tap " + F(offMax) + " vs full " + F(full) + "; ";
                    if (!(onMax < full * 0.6)) d += fps + ": on tap " + F(onMax) + "; ";
                    double back = X19BackAt(off, tap, 180, 0, 3000);
                    if (!(back > 0)) d += fps + ": off tap never back; ";
                }
                Check("X25-2 「短按和换向」 off: an 80 ms tap of A reaches the full offset (like a hold) and comes back; on: part way only (60 / 144 / 240 fps)", d.Length == 0, d);
            }
            // X25-3 off: A held, then D = one leg straight to the other side over 总时长 (no stop at 0, no 换向最短时间 / 停顿); on: stops at 0
            {
                string d = "";
                GlobalSettings g = X12G(); g.ReverseMinMs = 1500; g.ReversePauseMs = 300;
                Profile off = Profile.CreateLeoDefault("r"); off.TapRevOn = false;
                Profile on = Profile.CreateLeoDefault("r");
                List<X4Press> ps = X19Keys(100, 1600, 'A', 1600, 4000, 'D');
                double T = off.CurveAD.DurationMs;
                int zeroFrames = 0; double arrive = -1, prev = double.NaN; bool mono = true; double target = double.NaN;
                X12Script(off, g, ps, 4000, 1000, delegate(double t, MotionEngine m)
                {
                    if (t < 1600) return;
                    if (m.MoveX == 0) zeroFrames++;
                    if (arrive < 0 && !m.Traveling(0)) arrive = t - 1600;
                    prev = m.MoveX;
                });
                double endX = X19At(off, ps, 3990, 0, 4000);
                target = endX; prev = double.NaN; mono = true;
                X12Script(off, g, ps, 4000, 1000, delegate(double t, MotionEngine m)
                {
                    if (t < 1600) return;
                    if (!double.IsNaN(prev) && Math.Abs(m.MoveX - target) > Math.Abs(prev - target) + 1e-9) mono = false;
                    prev = m.MoveX;
                });
                if (zeroFrames > 1) d += "off rests at 0 for " + zeroFrames + " frames; ";
                if (!mono) d += "off not straight; ";
                if (Math.Abs(arrive - T) > 2) d += "off took " + arrive + " vs 总时长 " + T + "; ";
                int onZero = 0; double onArrive = -1;
                X12Script(on, g, ps, 4000, 1000, delegate(double t, MotionEngine m)
                {
                    if (t < 1600) return;
                    if (m.MoveX == 0) onZero++;
                    if (onArrive < 0 && t > 1610 && !m.Traveling(0)) onArrive = t - 1600;
                });
                if (onZero < 250 || onArrive < 1500 - 2) d += "on: rest " + onZero + " ms, took " + onArrive + "; ";
                Check("X25-3 「短按和换向」 off: A -> D goes straight to D in 总时长 (" + F(arrive) + " ms), never resting at 0, 换向最短时间 1500 / 停顿 300 ignored; on: rests " + onZero + " ms, ≥ 1500 ms", d.Length == 0, d);
            }
            // X25-4 off: 短按 / 换向 numbers and the 「短按和来回快按」「长按后换向」 groups change nothing
            {
                string d = "";
                for (int i = 0; i < 3; i++)
                {
                    GlobalSettings g = GlobalSettings.CreateDefault(); int fr; double mx;
                    Profile a = Profile.CreateLeoDefault("p"); a.TapRevOn = false;
                    Profile b = a.Clone();
                    X21Wild(b.CurveAD); X21Wild(b.CurveWS);
                    b.CurveAD.DurationMs = a.CurveAD.DurationMs; b.CurveWS.DurationMs = a.CurveWS.DurationMs;
                    b.CurveAD.Speeds = (double[])a.CurveAD.Speeds.Clone(); b.CurveWS.Speeds = (double[])a.CurveWS.Speeds.Clone();
                    b.CurveAD.ReturnSpeeds = (double[])a.CurveAD.ReturnSpeeds.Clone(); b.CurveWS.ReturnSpeeds = (double[])a.CurveWS.ReturnSpeeds.Clone();
                    b.CurveAD.ReturnMs = a.CurveAD.ReturnMs; b.CurveWS.ReturnMs = a.CurveWS.ReturnMs;
                    X21Switch(b, true, true, true, true);
                    GlobalSettings gw = GlobalSettings.CreateDefault();
                    gw.TapThresholdMs = 20; gw.ReverseMinMs = 1500; gw.ReturnTimePct = 10; gw.ReversePauseMs = 900;
                    gw.WsTapThresholdMs = 600; gw.WsReverseMinMs = 0; gw.WsReturnTimePct = 400; gw.WsReversePauseMs = 1000;
                    if (X19TraceHash(a, g, X21Fps[i], out fr, out mx) != X19TraceHash(b, gw, X21Fps[i], out fr, out mx)) d += X21Fps[i] + "; ";
                    Profile c = a.Clone(); c.TapRevOn = true;
                    if (X19TraceHash(a, g, X21Fps[i], out fr, out mx) == X19TraceHash(c, g, X21Fps[i], out fr, out mx)) d += "off = on " + X21Fps[i] + "; ";
                }
                string pm = X25Src("SettingsForm.PageMove.cs");
                if (pm.IndexOf("EnableWhen(delegate { return Cur.TapRevOn; }, gTap, gAlt, gRev)", StringComparison.Ordinal) < 0) d += "groups not greyed; ";
                Check("X25-4 「短按和换向」 off: 短按阈值 / 换向最短时间 / 回程时间 / 换向停顿 and 「短按和来回快按」「长按后换向」 change nothing (greyed on the page); off differs from on", d.Length == 0, d);
            }
            // X25-5 「侧头短按和换向」 off = the lean before X25 bit for bit: ease (reference formula) and lean curve (a bare LeanCurve)
            {
                string d = "";
                foreach (bool curve in new bool[] { false, true })
                {
                    Profile p = Profile.CreateLeoDefault("l"); p.LeanTapRevOn = false; p.LeanCurveOn = curve;
                    MotionEngine e = X25Engine(); LeanCurve lc = new LeanCurve();
                    Random rnd = new Random(25); InputState s = new InputState(); double refLean = 0;
                    for (int k = 0; k < 8000 && d.Length < 200; k++)
                    {
                        if (rnd.Next(9) == 0) { s = new InputState(); s.LeanL = rnd.Next(3) == 0; s.LeanR = rnd.Next(3) == 0; }
                        double dt = rnd.Next(3) == 0 ? 1.0 / 60 : rnd.Next(2) == 0 ? 1.0 / 144 : 1.0 / 240;
                        e.Update(dt, s, p, g0, PreviewMode.Live, 1.0);
                        if (curve) refLean = lc.Step(dt * 1000.0, refLean, e.LeanTarget, p.LeanCurveMs, p.LeanCurveSpeeds);
                        else refLean += (e.LeanTarget - refLean) * (1.0 - Math.Exp(-dt / (p.LeanMs / 3000.0)));
                        if (BitConverter.DoubleToInt64Bits(e.Lean) != BitConverter.DoubleToInt64Bits(refLean)) d += (curve ? "curve" : "ease") + " frame " + k + "; ";
                    }
                    Profile q = p.Clone(); q.LeanTapThresholdMs = 600; q.LeanReverseMinMs = 1500; q.LeanReturnTimePct = 10; q.LeanReversePauseMs = 900;
                    for (int seed = 1; seed <= 3; seed++) if (X25LeanHash(p, g0, seed) != X25LeanHash(q, g0, seed)) d += "tunables used while off; ";
                }
                Check("X25-5 「侧头短按和换向」 off = the lean before X25 bit for bit (ease and lean curve paths), its numbers ignored", d.Length == 0, d);
            }
            // X25-6 on: a held lean and its release are exactly the normal lean; a 100 ms tap leans part way and is back in 100 ms
            {
                string d = "";
                foreach (bool curve in new bool[] { false, true })
                    foreach (double fps in X21Fps)
                    {
                        Profile on = Profile.CreateLeoDefault("l"); on.LeanCurveOn = curve;
                        Profile off = on.Clone(); off.LeanTapRevOn = false;
                        Func<double, char> held = delegate(double t) { return t >= 100 && t < 1500 ? 'E' : ' '; };
                        List<double> a = X25Lean(on, g0, fps, 3000, held), b = X25Lean(off, g0, fps, 3000, held);
                        for (int k = 0; k < a.Count; k++) if (BitConverter.DoubleToInt64Bits(a[k]) != BitConverter.DoubleToInt64Bits(b[k])) { d += (curve ? "curve " : "ease ") + fps + " hold differs at " + k + "; "; break; }
                        Func<double, char> tap = delegate(double t) { return t >= 100 && t < 200 ? 'E' : ' '; };
                        List<double> ta = X25Lean(on, g0, fps, 1500, tap), tb = X25Lean(off, g0, fps, 1500, tap);
                        double mx = 0; int back = -1;
                        for (int k = 0; k < ta.Count; k++) { mx = Math.Max(mx, ta[k]); double t = (k + 1) * 1000.0 / fps; if (back < 0 && t > 200 && ta[k] == 0) back = (int)Math.Round(t - 200); }
                        double frame = 1000.0 / fps;
                        if (!(mx > 0.02 && mx < 0.6)) d += (curve ? "curve " : "ease ") + fps + " tap max " + F(mx) + "; ";
                        if (back < 0 || Math.Abs(back - 100) > frame + 1) d += (curve ? "curve " : "ease ") + fps + " tap back in " + back + " ms; ";
                        int idx = (int)Math.Round(0.35 * fps);
                        if (!curve && !(tb[idx] > 0.01)) d += "off tap already back; "; // the old ease is still out there
                    }
                Check("X25-6 「侧头短按和换向」 on: held E and its release = the normal lean bit for bit; a 100 ms E tap leans part way and is back at 0 after 100 ms (ease and curve, 60 / 144 / 240 fps)", d.Length == 0, d);
            }
            // X25-7 on: Q held (full), then E: back to 0 in the time it took (过渡时间), rest 换向停顿, then out to E; 换向最短时间 stretches
            {
                string d = "";
                foreach (bool curve in new bool[] { false, true })
                {
                    Profile p = Profile.CreateLeoDefault("r"); p.LeanCurveOn = curve; p.LeanReversePauseMs = 100;
                    double reach = curve ? p.LeanCurveMs : p.LeanMs;
                    Func<double, char> k1 = delegate(double t) { return t < 2500 ? 'Q' : 'E'; };
                    List<double> l = X25Lean(p, g0, 1000, 5500, k1);
                    int zeroAt = -1, leaveAt = -1;
                    for (int k = 2500; k < l.Count; k++) { if (zeroAt < 0 && l[k] == 0) zeroAt = k + 1 - 2500; if (zeroAt > 0 && leaveAt < 0 && l[k] > 0) leaveAt = k + 1 - 2500; }
                    if (Math.Abs(zeroAt - reach) > 2) d += (curve ? "curve" : "ease") + " back in " + zeroAt + " vs " + reach + "; ";
                    if (Math.Abs(leaveAt - zeroAt - 100) > 2) d += (curve ? "curve" : "ease") + " rest " + (leaveAt - zeroAt) + "; ";
                    if (!(l[l.Count - 1] > 0.95)) d += "not out to E; ";
                    for (int k = 2500; k < 2500 + zeroAt - 1; k++) if (!(l[k] < 0) || l[k] < l[k - 1] - 1e-12) { d += "back not monotonic to 0; "; break; }
                    Profile m = p.Clone(); m.LeanReversePauseMs = 0; m.LeanReverseMinMs = reach + 900 + 400;
                    List<double> lm = X25Lean(m, g0, 1000, 5500, k1);
                    int z2 = -1; for (int k = 2500; k < lm.Count; k++) if (z2 < 0 && lm[k] == 0) z2 = k + 1 - 2500;
                    if (Math.Abs(z2 - (reach + 900 + 400 - reach)) > 2) d += "min stretch " + z2 + "; ";
                    Profile off = p.Clone(); off.LeanTapRevOn = false;
                    List<double> lo = X25Lean(off, g0, 1000, 5500, k1);
                    int zo = 0; for (int k = 2500; k < lo.Count; k++) if (lo[k] == 0) zo++;
                    if (zo > 1) d += "off rests at 0; ";
                }
                Check("X25-7 「侧头短按和换向」 on: Q -> E goes back to 0 in the time it took (过渡时间 / curve 总时长), rests 换向停顿 100 ms, then out to E; 换向最短时间 stretches the first leg; off: no rest", d.Length == 0, d);
            }
            // X25-8 defaults, 最新推荐 = Leo's final profile, old files, clamps
            {
                string d = "";
                foreach (Profile p in new Profile[] { new Profile(), Profile.CreateLeoDefault("x"), Profile.CreateBlank("b"), Profile.CreateLeoDefaultV52("v") })
                    if (!p.TapRevOn || !p.LeanTapRevOn || p.LeanTapThresholdMs != 200 || p.LeanReverseMinMs != 250 || p.LeanReturnTimePct != 100 || p.LeanReversePauseMs != 0) d += p.Name + " defaults; ";
                if (LeanTapRev.DefaultTapMs != new GlobalSettings().TapThresholdMs || LeanTapRev.DefaultReverseMinMs != new GlobalSettings().ReverseMinMs || LeanTapRev.DefaultReturnPct != new GlobalSettings().ReturnTimePct) d += "lean start values != A/D; ";
                // an old file (no X25 keys): on
                Profile o = Profile.CreateLeoDefault("o"); o.TapRevOn = false; o.LeanTapRevOn = false; o.LeanTapThresholdMs = 33;
                string j = X21Json(o);
                foreach (string k in new string[] { "TapRevOn", "LeanTapRevOn", "LeanTapThresholdMs", "LeanReverseMinMs", "LeanReturnTimePct", "LeanReversePauseMs" })
                    j = System.Text.RegularExpressions.Regex.Replace(j, "\"" + k + "\":[a-z0-9.]+,?", "");
                j = j.Replace(",}", "}");
                Profile r; using (MemoryStream ms = new MemoryStream(Encoding.UTF8.GetBytes(j))) r = (Profile)new DataContractJsonSerializer(typeof(Profile)).ReadObject(ms);
                r.Validate();
                if (!r.TapRevOn || !r.LeanTapRevOn || r.LeanTapThresholdMs != 200) d += "old file " + r.TapRevOn + r.LeanTapRevOn + r.LeanTapThresholdMs + "; ";
                if (LeoDefaultV52Json.Text.IndexOf("TapRevOn", StringComparison.Ordinal) >= 0) d += "v52 text touched; ";
                // 最新推荐 = profile 「Leo默认」 of Leo's final file (Name kept), switches on
                GlobalSettings f; string err;
                if (!SettingsIO.TryParse(File.ReadAllText(Fixture("leo-v53-1130-final-settings.json")), out f, out err)) d += "fixture " + err + "; ";
                else
                {
                    Profile his = f.FindProfile("Leo默认"), mine = Profile.CreateLeoDefault("Leo默认 (旧)");
                    his.Name = mine.Name; his.SavedDefault = null; his.SavedDefaultAt = null; his.DefaultsSlotUsed = 0;
                    if (X21Json(his) != X21Json(mine)) d += "built-in != Leo's final profile; ";
                    if (mine.LeanMs != 700 || mine.LeanCurveMs != 700 || !mine.LeanCurveOn || mine.RecoilMaxPx != 54.72 || !mine.CurveAD.ReturnOwn || mine.CurveAD.ReturnMs != 900 || mine.CurveWS.ReturnMs != 900 || mine.CurveAD.DurationMs != 600 || mine.RecoilRiseMs != 500 || mine.RecoilFallMs != 380
                        || mine.CurveAD.AltOn || mine.CurveAD.RevOn || Math.Abs(mine.Dirs[0].OffY + 11.52) > 1e-9 || Math.Abs(mine.Dirs[1].OffY - 22.32) > 1e-9 || Math.Abs(mine.Dirs[2].OffY) > 1e-9 || Math.Abs(mine.Dirs[3].OffY) > 1e-9) d += "spot values; ";
                    if (f.OnlyWhenGameFocused != true) d += "fixture changed; ";
                }
                Profile c = new Profile(); c.LeanTapThresholdMs = 1; c.LeanReverseMinMs = 99999; c.LeanReturnTimePct = double.NaN; c.LeanReversePauseMs = -5; c.Validate();
                if (c.LeanTapThresholdMs != GlobalSettings.TapThresholdMsMin || c.LeanReverseMinMs != GlobalSettings.ReverseMinMsMax || c.LeanReturnTimePct != 100 || c.LeanReversePauseMs != 0) d += "clamps; ";
                Check("X25-8 defaults on (new / 最新推荐 / blank / v5.2 slot / old files), lean 200 / 250 / 100 / 0 = A/D; 最新推荐 = Leo's final 「Leo默认」 field by field; clamps = movement ranges", d.Length == 0, d);
            }
            // X25-9 save / load, Clone, 存为我的默认
            {
                string d = ""; string err;
                GlobalSettings g = GlobalSettings.CreateDefault();
                Profile p = g.Profiles[0];
                p.TapRevOn = false; p.LeanTapRevOn = false; p.LeanTapThresholdMs = 130; p.LeanReverseMinMs = 420; p.LeanReturnTimePct = 85; p.LeanReversePauseMs = 40;
                g.Validate();
                GlobalSettings r;
                if (!SettingsIO.TryParse(SettingsIO.Serialize(g), out r, out err)) d += "parse; ";
                else
                {
                    Profile q = r.FindProfile(p.Name);
                    if (q.TapRevOn || q.LeanTapRevOn || q.LeanTapThresholdMs != 130 || q.LeanReverseMinMs != 420 || q.LeanReturnTimePct != 85 || q.LeanReversePauseMs != 40) d += "round trip; ";
                    q.SaveAsDefault("t"); q.TapRevOn = true; q.LeanReturnTimePct = 100; r.RestoreSaved(q);
                    Profile s = r.FindProfile(p.Name);
                    if (s.TapRevOn || s.LeanReturnTimePct != 85) d += "saved default; ";
                }
                Profile cl = p.Clone(); cl.LeanTapThresholdMs = 300;
                if (p.LeanTapThresholdMs != 130 || cl.TapRevOn) d += "clone; ";
                Check("X25-9 the 6 new fields survive save / load, Clone and 存为我的默认 / 恢复", d.Length == 0, d);
            }
            // X25-10 只在游戏前台显示 off by default; the v5.3 upgrade keeps the user's value and gives both switches on (replace set)
            {
                string d = "";
                if (new GlobalSettings().OnlyWhenGameFocused || GlobalSettings.CreateDefault().OnlyWhenGameFocused) d += "default on; ";
                string root = Path.Combine(Environment.GetEnvironmentVariable("KIROCREW_SCRATCH") ?? Path.GetTempPath(), "x25-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(root);
                string path = Path.Combine(root, "settings.json");
                GlobalSettings old; string err;
                if (!SettingsIO.TryParse(LeoDefaultV52Json.Text, out old, out err)) d += "parse " + err + "; ";
                else
                {
                    old.AppVersion = null; old.OnlyWhenGameFocused = true;
                    foreach (Profile p in old.Profiles) { p.TapRevOn = false; p.LeanTapRevOn = false; p.LeanReversePauseMs = 77; }
                    File.WriteAllText(path, SettingsIO.Serialize(old));
                    string dir;
                    string msg = SettingsIO.UpgradeTo53(path, old, File.ReadAllText(path), DateTime.Now, false, out dir);
                    if (msg == null) d += "no upgrade; ";
                    if (!old.OnlyWhenGameFocused) d += "user value lost; ";
                    foreach (Profile p in old.Profiles) if (!p.TapRevOn || !p.LeanTapRevOn || p.LeanReversePauseMs != 0) d += p.Name + " not replaced; ";
                    GlobalSettings o2; SettingsIO.TryParse(LeoDefaultV52Json.Text, out o2, out err); o2.AppVersion = null; o2.OnlyWhenGameFocused = false;
                    string path2 = Path.Combine(root, "b"); Directory.CreateDirectory(path2); path2 = Path.Combine(path2, "settings.json");
                    File.WriteAllText(path2, SettingsIO.Serialize(o2)); string dir2;
                    SettingsIO.UpgradeTo53(path2, o2, File.ReadAllText(path2), DateTime.Now, false, out dir2);
                    if (o2.OnlyWhenGameFocused) d += "user off lost; ";
                }
                Check("X25-10 只在游戏前台显示 off for fresh installs; the v5.3 upgrade keeps the user's own value (on or off) and puts 「短按和换向」/「侧头短按和换向」 on (replace set)", d.Length == 0, d);
            }
            // X25-11 UI: both switches in the normal view (not 高级设置 only), a one-line tooltip; lean numbers 高级设置 only
            {
                string d = "";
                string pm = X25Src("SettingsForm.PageMove.cs"), pl = X25Src("SettingsForm.PageLeanHand.cs");
                if (pm.IndexOf("CheckBox tapRev = Check(TapRevLabel", StringComparison.Ordinal) < 0 || pm.IndexOf("Wide(dirBox, tapRev);", StringComparison.Ordinal) < 0) d += "move switch; ";
                if (pm.IndexOf("AdvOnly(tapRev", StringComparison.Ordinal) >= 0) d += "move switch advanced; ";
                if (pm.IndexOf("TapRevLabel = \"短按和换向\"", StringComparison.Ordinal) < 0 || pm.IndexOf("Tip(tapRev, TapRevTip)", StringComparison.Ordinal) < 0) d += "move label/tip; ";
                if (pl.IndexOf("LeanTapRevLabel = \"侧头短按和换向\"", StringComparison.Ordinal) < 0 || pl.IndexOf("Wide(box, leanTapRev);", StringComparison.Ordinal) < 0 || pl.IndexOf("Tip(leanTapRev, LeanTapRevTip)", StringComparison.Ordinal) < 0) d += "lean switch; ";
                if (pl.IndexOf("AdvOnly(gt); // X25", StringComparison.Ordinal) < 0) d += "lean numbers not advanced-only; ";
                foreach (string tip in new string[] { "TapRevTip = \"", "LeanTapRevTip = \"" })
                {
                    string src = tip.StartsWith("Lean") ? pl : pm; int i = src.IndexOf(tip, StringComparison.Ordinal);
                    if (i < 0) { d += tip + "missing; "; continue; }
                    string t = src.Substring(i + tip.Length, src.IndexOf('"', i + tip.Length) - i - tip.Length);
                    if (t.IndexOf('\n') >= 0 || t.Length > 90) d += tip + "too long " + t.Length + "; ";
                }
                Check("X25-11 「短按和换向」 on the 移动 normal view and 「侧头短按和换向」 on the 侧身 normal view, each with a one-line tooltip; the lean numbers are 高级设置 only", d.Length == 0, d);
            }
        }

        /// <summary>Largest |MoveX| of a script at 'fps'.</summary>
        static double X12ScriptMax(Profile p, List<X4Press> ps, double total, double fps)
        {
            double mx = 0;
            X12Script(p, X12G(), ps, total, fps, delegate(double t, MotionEngine m) { if (Math.Abs(m.MoveX) > Math.Abs(mx)) mx = m.MoveX; });
            return mx;
        }
    }
}
