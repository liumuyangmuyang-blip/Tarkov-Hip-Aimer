// v5.3 (X19, Leo 30 Nov 2026): tunables for 回正曲线 / 短按和来回快按 / 长按后换向 per axis (MoveCurve fields of CurveAD / CurveWS),
// the editable 移动曲线, and three default slots (「v5.2 推荐」 frozen LeoDefaultV52Json, 「最新推荐」 CreateLeoDefault, 「我的默认」).
// Every new tunable at its default reproduces v5.2 bit for bit (X19-4: trace hashes recorded on the v5.2 engine, A/B harness).
using System;
using System.Collections.Generic;

namespace TarkovCrosshair.Tests
{
    static partial class Program
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void V53X19Init() { V53X19Tests(); }

        // v5.3 (X19): a long deterministic key script (taps, A/D and W/S spam, W A S D cycles, long holds, reversals after a
        // hold and after a tap, diagonals) through the live input filter at the given fps; FNV-1a hash of the bits of every
        // frame's OffsetX / OffsetY / MoveX / MoveY. Shared text: tests-v4/TestsV53X19.cs and the X19 A/B harness.
        static ulong X19TraceHash(Profile p, GlobalSettings g, double fps, out int frames, out double maxAbsX)
        {
            MotionEngine e = new MotionEngine(); e.GameFocused = true; e.OwnForeground = true;
            LiveInputFilter f = new LiveInputFilter();
            ulong h = 14695981039346656037UL;
            double dt = 1000.0 / fps;
            uint rng = 12345u;
            // segments: (start ms, end ms, keys)
            List<double[]> seg = new List<double[]>();
            double t0 = 100;
            string[] pattern = { "A", "D", "W", "S", "WA", "SD", "A", "D" };
            for (int round = 0; round < 6; round++)
            {
                // spam at 60..200 ms with jitter
                for (int k = 0; k < 24; k++)
                {
                    rng = rng * 1664525u + 1013904223u;
                    double len = 60 + (rng >> 8) % 141;
                    int key = (int)((rng >> 4) % 4);
                    if (round % 2 == 0) key = k % 2 == 0 ? 0 : 1; else if (round % 3 == 1) key = 2 + k % 2;
                    seg.Add(new double[] { t0, t0 + len, key });
                    rng = rng * 1664525u + 1013904223u;
                    double gap = (rng >> 9) % 3 == 0 ? (rng >> 12) % 40 : 0;
                    t0 += len + gap;
                }
                // long hold, then reversal; tap then hold the other way
                int ax = round % 2;
                seg.Add(new double[] { t0, t0 + 1500, ax == 0 ? 0 : 2 }); t0 += 1500;
                seg.Add(new double[] { t0, t0 + 1200, ax == 0 ? 1 : 3 }); t0 += 1200 + 600;
                seg.Add(new double[] { t0, t0 + 80, ax == 0 ? 0 : 2 }); t0 += 80;
                seg.Add(new double[] { t0, t0 + 900, ax == 0 ? 1 : 3 }); t0 += 900;
                // release from a hold, re-press while going back
                seg.Add(new double[] { t0 + 50, t0 + 50 + 60, ax == 0 ? 1 : 3 }); t0 += 700;
                // diagonals
                seg.Add(new double[] { t0, t0 + 1100, 4 + round % 4 }); t0 += 1100 + 400;
            }
            double total = t0 + 1500;
            int n = (int)Math.Ceiling(total / dt);
            maxAbsX = 0;
            for (int k = 0; k < n; k++)
            {
                double t = k * dt;
                InputState i = new InputState();
                foreach (double[] s in seg)
                {
                    if (t < s[0] || t >= s[1]) continue;
                    int key = (int)s[2];
                    if (key == 0) i.Left = true; else if (key == 1) i.Right = true; else if (key == 2) i.Fwd = true; else if (key == 3) i.Back = true;
                    else if (key == 4) { i.Fwd = true; i.Left = true; } else if (key == 5) { i.Fwd = true; i.Right = true; }
                    else if (key == 6) { i.Back = true; i.Left = true; } else { i.Back = true; i.Right = true; }
                }
                e.Update(dt / 1000.0, f.Next(i, true, true), p, g, PreviewMode.Live, 1.0);
                double[] v = { e.OffsetX, e.OffsetY, e.MoveX, e.MoveY };
                foreach (double d in v)
                {
                    ulong b = (ulong)BitConverter.DoubleToInt64Bits(d);
                    for (int s = 0; s < 8; s++) { h ^= (b >> (8 * s)) & 0xFF; h *= 1099511628211UL; }
                }
                if (Math.Abs(e.MoveX) > maxAbsX) maxAbsX = Math.Abs(e.MoveX);
            }
            frames = n;
            return h;
        }

        static MotionEngine X19Run(Profile p, List<X4Press> ps, double totalMs, Action<double, MotionEngine> perFrame)
        {
            return X12Script(p, X12G(), ps, totalMs, 1000, perFrame);
        }

        static List<X4Press> X19Keys(params object[] v)
        {
            List<X4Press> l = new List<X4Press>();
            for (int i = 0; i + 2 < v.Length; i += 3) l.Add(new X4Press(Convert.ToDouble(v[i]), Convert.ToDouble(v[i + 1]), (char)v[i + 2]));
            return l;
        }

        /// <summary>ms after 'after' until axis ax is at rest (0, not travelling); -1 if never.</summary>
        static double X19BackAt(Profile p, List<X4Press> ps, double after, int ax, double total)
        {
            double back = -1;
            X19Run(p, ps, total, delegate(double t, MotionEngine m)
            {
                double v = ax == 0 ? m.MoveX : m.MoveY;
                if (t >= after && back < 0 && v == 0 && !m.Traveling(ax)) back = t - after;
            });
            return back;
        }

        static double X19At(Profile p, List<X4Press> ps, double at, int ax, double total)
        {
            double r = double.NaN;
            X19Run(p, ps, total, delegate(double t, MotionEngine m) { if (double.IsNaN(r) && t >= at) r = ax == 0 ? m.MoveX : m.MoveY; });
            return r;
        }

        static double X19MaxAbs(Profile p, List<X4Press> ps, int ax, double total)
        {
            double mx = 0;
            X19Run(p, ps, total, delegate(double t, MotionEngine m) { if (t >= 500) mx = Math.Max(mx, Math.Abs(ax == 0 ? m.MoveX : m.MoveY)); }); // after the first presses (from rest, never damped)
            return mx;
        }

        static List<X4Press> X19Spam(char a, char b, double len, int n)
        {
            List<X4Press> l = new List<X4Press>();
            double t = 100;
            for (int i = 0; i < n; i++) { l.Add(new X4Press(t, t + len, i % 2 == 0 ? a : b)); t += len; }
            return l;
        }

        static string X19Json(Profile p) { return SettingsIO.ExportProfile(p.CloneValues()); }

        static void V53X19Tests()
        {
            // X19-1 defaults
            {
                string d = "";
                // X25 (Leo 30 Nov 2026): 最新推荐 (and so a blank profile, which takes its tuning) has its own 回正曲线 now (1000 ms, on);
                // the v5.2 defaults are checked on new curves here, the built-in field by field in X21-2
                foreach (MoveCurve c in new MoveCurve[] { new MoveCurve(), new MoveCurve(300, MotionCurve.Presets[0]), Profile.CreateLeoDefaultV52("x").CurveAD, Profile.CreateLeoDefaultV52("x").CurveWS })
                {
                    if (!c.TuneIsDefault) d += "not default; ";
                    if (c.TapBackPct != 100 || c.AltMaxSpeed != 2 || c.AltDampPct != 100 || c.AltWindowMs != 300 || c.RevTapBackPct != 100 || c.RevTapPauseMs != 0
                        || c.RevTapOutPct != 100 || c.RevHoldBackPct != 100 || c.RevHoldPauseMs != 0 || c.RevHoldOutPct != 100 || c.ReturnOwn) d += "values; ";
                    if (c.ReturnSpeeds == null || c.ReturnSpeeds.Length != 5) d += "return speeds missing; ";
                    else for (int i = 0; i < 5; i++) if (c.ReturnSpeeds[i] != c.Speeds[i]) { d += "return speeds != speeds; "; break; }
                    if (c.ReturnMs != c.DurationMs) d += "return ms " + c.ReturnMs + " != " + c.DurationMs + "; ";
                }
                if (MotionEngine.AltReturnMaxSpeed != MoveCurve.DefaultAltMaxSpeed) d += "alt speed const; ";
                Check("X19-1 new tunables default to v5.2 (回正曲线 follows the move curve = copy of its speeds / 总时长; 100 % / 2x / 100 % / 300 ms / 0 ms)", d.Length == 0, d);
            }
            // X19-2 old files (no X19 fields) -> defaults
            {
                string d = ""; GlobalSettings o; string err;
                foreach (string f in new string[] { "ReturnOwn", "ReturnSpeeds", "TapBackPct", "AltDampPct", "RevHoldBackPct" })
                    if (LeoDefaultV52Json.Text.IndexOf(f, StringComparison.Ordinal) >= 0) d += "text has " + f + "; "; // X21: only the frozen v5.2 text is an old file now
                if (!SettingsIO.TryParse(LeoDefaultV52Json.Text, out o, out err)) d += "parse " + err + "; ";
                else foreach (Profile p in o.Profiles) foreach (MoveCurve c in new MoveCurve[] { p.CurveAD, p.CurveWS })
                    {
                        if (!c.TuneIsDefault) d += p.Name + " not default; ";
                        if (c.ReturnMs != c.DurationMs) d += p.Name + " ReturnMs " + c.ReturnMs + "; ";
                        for (int i = 0; i < 5; i++) if (c.ReturnSpeeds[i] != c.Speeds[i]) { d += p.Name + " ReturnSpeeds; "; break; }
                    }
                Check("X19-2 old files (no X19 fields) load with the v5.2-identical defaults", d.Length == 0, d);
            }
            // X19-3 round trip, 存为我的默认, clamps, NaN, deep clone
            {
                string d = ""; string err;
                GlobalSettings g = GlobalSettings.CreateDefault();
                Profile p = g.Profiles[0];
                MoveCurve[] cs = { p.CurveAD, p.CurveWS };
                for (int k = 0; k < 2; k++)
                {
                    MoveCurve c = cs[k];
                    c.ReturnOwn = true; c.ReturnSpeeds = new double[] { 100, 80 - k, 50, 20, 5 }; c.ReturnMs = 333 + k;
                    c.TapBackPct = 55 + k; c.AltMaxSpeed = 3.5; c.AltDampPct = 60 + k; c.AltWindowMs = 220 + k;
                    c.RevTapBackPct = 70 + k; c.RevTapPauseMs = 40 + k; c.RevTapOutPct = 130 + k; c.RevHoldBackPct = 80 + k; c.RevHoldPauseMs = 25 + k; c.RevHoldOutPct = 150 + k;
                }
                g.Validate();
                GlobalSettings r;
                if (!SettingsIO.TryParse(SettingsIO.Serialize(g), out r, out err)) d += "parse; ";
                else
                {
                    Profile q = r.FindProfile(p.Name);
                    MoveCurve[] rs = { q.CurveAD, q.CurveWS };
                    for (int k = 0; k < 2; k++)
                    {
                        MoveCurve c = rs[k];
                        if (!c.ReturnOwn || c.ReturnSpeeds[0] != 100 || c.ReturnSpeeds[1] != 80 - k || c.ReturnSpeeds[4] != 5 || c.ReturnMs != 333 + k) d += k + " return; ";
                        if (c.TapBackPct != 55 + k || c.AltMaxSpeed != 3.5 || c.AltDampPct != 60 + k || c.AltWindowMs != 220 + k) d += k + " alt; ";
                        if (c.RevTapBackPct != 70 + k || c.RevTapPauseMs != 40 + k || c.RevTapOutPct != 130 + k) d += k + " revtap; ";
                        if (c.RevHoldBackPct != 80 + k || c.RevHoldPauseMs != 25 + k || c.RevHoldOutPct != 150 + k) d += k + " revhold; ";
                    }
                    q.SaveAsDefault("t"); q.CurveAD.TapBackPct = 100; r.RestoreSaved(q);
                    if (r.FindProfile(p.Name).CurveAD.TapBackPct != 55) d += "saved default; ";
                }
                MoveCurve x = new MoveCurve();
                x.TapBackPct = 1; x.AltMaxSpeed = 99; x.AltDampPct = 0; x.AltWindowMs = 5000; x.RevTapPauseMs = -4; x.RevHoldOutPct = 9999; x.ReturnMs = double.NaN; x.ReturnSpeeds = new double[] { -5, 200, double.NaN, 1, 2 };
                x.Validate();
                if (x.TapBackPct != MoveCurve.PctMin || x.AltMaxSpeed != MoveCurve.AltMaxSpeedMax || x.AltDampPct != MoveCurve.AltDampPctMin || x.AltWindowMs != MoveCurve.AltWindowMsMax || /* X21: wider ranges */ x.RevTapPauseMs != 0 || x.RevHoldOutPct != 400 || x.ReturnMs != x.DurationMs
                    || x.ReturnSpeeds[0] != 0 || x.ReturnSpeeds[1] != 100 || x.ReturnSpeeds[2] != x.Speeds[2]) d += "clamps; ";
                MoveCurve cl = p.CurveAD.Clone(); cl.ReturnSpeeds[0] = 1;
                if (p.CurveAD.ReturnSpeeds[0] == 1) d += "clone shares ReturnSpeeds; ";
                Check("X19-3 every new field (A/D and W/S) survives save / load and 存为我的默认; clamps, NaN; Clone is deep", d.Length == 0, d);
            }
            // X19-4 bit-identical to v5.2 (hashes recorded on the v5.2 engine with the A/B harness on backup-v5.3-X19/src)
            {
                string d = "";
                double[] fpss = { 60, 144, 240 };
                ulong[] leo = { 0x7b7f867b45760957UL, 0x2f5db1573efba2dcUL, 0xfa4e4bf168a53431UL };
                ulong[] blank = { 0x1e06349ac4d0111dUL, 0x4720e75b035c5f81UL, 0xbd71208ab78feb3dUL };
                for (int i = 0; i < 3; i++)
                {
                    GlobalSettings g = GlobalSettings.CreateDefault();
                    int fr; double mx;
                    // X21: the built-in default changed (Leo 30 Nov); the v5.2 trace is the frozen 「v5.2 推荐」 profile
                    Profile p = Profile.CreateLeoDefaultV52("ab");
                    if (X19TraceHash(p, g, fpss[i], out fr, out mx) != leo[i]) d += "leo " + fpss[i] + "; ";
                    Profile q = Profile.CreateBlank("blank"); q.Dirs = Profile.CreateLeoDefaultV52("x").Dirs; q.CurveAD.DurationMs = 250; q.CurveWS.Speeds = new double[] { 100, 75, 50, 25, 0 };
                    q.CurveAD.ReturnOwn = false; q.CurveWS.ReturnOwn = false; // X25: the built-in (so a blank profile) has 回正曲线 on now
                    if (X19TraceHash(q, g, fpss[i], out fr, out mx) != blank[i]) d += "blank " + fpss[i] + "; ";
                    Profile o = Profile.CreateLeoDefaultV52("own");
                    foreach (MoveCurve c in new MoveCurve[] { o.CurveAD, o.CurveWS }) { c.ResetReturnCurve(); c.ReturnOwn = true; c.AltWindowMs = 900; }
                    if (X19TraceHash(o, g, fpss[i], out fr, out mx) != leo[i]) d += "own-copy " + fpss[i] + "; ";
                }
                Check("X19-4 all new tunables at defaults = v5.2 bit for bit (trace hashes from the v5.2 engine, 2 profiles x 3 fps; also 回正曲线 自己调 with the copied curve)", d.Length == 0, d);
            }
            // X19-5 回正曲线
            {
                string d = "";
                List<X4Press> hold = X19Keys(100, 1600, 'A');
                Profile def = Profile.CreateLeoDefault("r"); def.CurveAD.ResetReturnCurve(); // X25: 最新推荐 has 回正曲线 on (1000 ms) now
                Profile eo = Profile.CreateLeoDefault("r"); eo.CurveAD.ResetReturnCurve(); eo.CurveAD.ReturnOwn = true; eo.CurveAD.ReturnSpeeds = new double[] { 100, 75, 50, 25, 0 };
                double full = Math.Abs(X19At(def, hold, 1590, 0, 1600));
                double a0 = Math.Abs(X19At(def, hold, 1700, 0, 2600)), a1 = Math.Abs(X19At(eo, hold, 1700, 0, 2600));
                if (!(a1 < a0 - 5)) d += "ease-out not faster early (" + F(a1) + " vs " + F(a0) + "); ";
                double b0 = X19BackAt(def, hold, 1600, 0, 3000), b1 = X19BackAt(eo, hold, 1600, 0, 3000);
                if (Math.Abs(b0 - b1) > 2) d += "same 回正时间 differs " + b0 + "/" + b1 + "; ";
                Profile sh = Profile.CreateLeoDefault("r"); sh.CurveAD.ResetReturnCurve(); sh.CurveAD.ReturnOwn = true; sh.CurveAD.ReturnMs = 200;
                double b2 = X19BackAt(sh, hold, 1600, 0, 3000);
                if (!(b2 > 0 && b2 < b0 - 100)) d += "short 回正时间 " + b2 + " vs " + b0 + "; ";
                List<X4Press> tap = X19Keys(100, 180, 'A');
                if (X19BackAt(def, tap, 180, 0, 1500) != X19BackAt(eo, tap, 180, 0, 1500)) d += "tap changed; ";
                Check("X19-5 回正曲线: ease-out returns faster early (|x| 100 ms after release " + F(a1) + " vs " + F(a0) + " px of " + F(full) + "), 回正时间 200 ms is back in " + F(b2) + " vs " + F(b0) + " ms; taps unchanged", d.Length == 0, d);
            }
            // X19-6 短按和来回快按
            {
                string d = "", info = "";
                List<X4Press> tap = X19Keys(100, 200, 'A');
                Profile def = X21On(Profile.CreateLeoDefaultV52("t"));
                Profile fast = X21On(Profile.CreateLeoDefaultV52("t")); fast.CurveAD.TapBackPct = 50;
                double t0 = X19BackAt(def, tap, 200, 0, 1500), t1 = X19BackAt(fast, tap, 200, 0, 1500);
                info += "tap back " + F(t1) + " vs " + F(t0) + " ms; ";
                if (!(t1 > 0 && t1 < t0 * 0.6)) d += "tap back; ";
                Profile slow = X21On(Profile.CreateLeoDefaultV52("t")); slow.CurveAD.TapBackPct = 200;
                if (!(X19BackAt(slow, tap, 200, 0, 1500) > t0 * 1.5)) d += "tap back slower; ";
                foreach (double len in new double[] { 100, 150 })
                {
                    List<X4Press> spam = X19Spam('A', 'D', len, 30);
                    Profile damp = X21On(Profile.CreateLeoDefaultV52("t")); damp.CurveAD.AltDampPct = 50;
                    double m0 = X19MaxAbs(def, spam, 0, 100 + len * 30 + 800), m1 = X19MaxAbs(damp, spam, 0, 100 + len * 30 + 800);
                    info += "A/D " + len + " ms max after 0.5 s " + F(m1) + " vs " + F(m0) + " px; ";
                    if (!(m1 < m0 * 0.85)) d += "damp " + len + "; ";
                    Profile nowin = X21On(Profile.CreateLeoDefaultV52("t")); nowin.CurveAD.AltDampPct = 50; nowin.CurveAD.AltWindowMs = 0;
                    if (X19MaxAbs(nowin, spam, 0, 100 + len * 30 + 800) != m0) d += "window 0 should switch damping off; ";
                }
                List<X4Press> rp = X19Keys(100, 1600, 'A', 1650, 1710, 'A');
                Profile m4 = X21On(Profile.CreateLeoDefaultV52("t")); m4.CurveAD.AltMaxSpeed = 4;
                Profile m1x = X21On(Profile.CreateLeoDefaultV52("t")); m1x.CurveAD.AltMaxSpeed = 1;
                double r2 = X19BackAt(def, rp, 1710, 0, 3500), r4 = X19BackAt(m4, rp, 1710, 0, 3500), r1 = X19BackAt(m1x, rp, 1710, 0, 3500);
                info += "re-press back x1 " + F(r1) + " / x2 " + F(r2) + " / x4 " + F(r4) + " ms; ";
                if (!(r4 < r2 && r2 < r1)) d += "alt max speed order; ";
                Profile ws = X21On(Profile.CreateLeoDefaultV52("t")); ws.CurveWS.TapBackPct = 40; ws.CurveWS.AltDampPct = 30; ws.CurveWS.RevTapOutPct = 300; ws.CurveWS.RevHoldBackPct = 30;
                ws.CurveWS.ReturnOwn = true; ws.CurveWS.ReturnSpeeds = new double[] { 100, 0, 0, 0, 0 };
                List<double> xa = new List<double>(), xb = new List<double>();
                List<X4Press> mix = X19Keys(100, 400, 'A', 300, 900, 'W', 900, 1100, 'S', 1000, 1300, 'D', 1500, 3200, 'A', 3200, 4200, 'D', 3300, 3400, 'W');
                X19Run(def, mix, 5000, delegate(double t, MotionEngine m) { xa.Add(m.MoveX); });
                X19Run(ws, mix, 5000, delegate(double t, MotionEngine m) { xb.Add(m.MoveX); });
                for (int i = 0; i < xa.Count; i++) if (xa[i] != xb[i]) { d += "W/S changed X at " + i + "; "; break; }
                Check("X19-6 短按和来回快按: 短按回去时间 / 来回快按幅度 / 回去最快倍数 act in the expected direction; W/S column never changes X (" + info + ")", d.Length == 0, d);
            }
            // X19-7 长按后换向 / 短按后换向
            {
                string d = "", info = "";
                string[] kinds = { "hold", "tap" };
                for (int kk = 0; kk < 2; kk++)
                {
                    bool hold = kk == 0;
                    double sw = hold ? 1600 : 180;
                    List<X4Press> ks = X19Keys(100, sw, 'A', sw, sw + 2500, 'D');
                    Func<Profile, double[]> probe = delegate(Profile p)
                    {
                        double zeroAt = -1, leaveAt = -1, landAt = -1;
                        X19Run(p, ks, sw + 2500, delegate(double t, MotionEngine m)
                        {
                            if (t < sw) return;
                            if (zeroAt < 0 && m.MoveX == 0) zeroAt = t - sw;
                            if (zeroAt >= 0 && leaveAt < 0 && m.MoveX != 0) leaveAt = t - sw;
                            if (leaveAt >= 0 && landAt < 0 && !m.Traveling(0)) landAt = t - sw;
                        });
                        return new double[] { zeroAt, leaveAt, landAt };
                    };
                    Profile def = X21On(Profile.CreateLeoDefaultV52("v"));
                    double[] p0 = probe(def);
                    Profile back = X21On(Profile.CreateLeoDefaultV52("v")); if (hold) back.CurveAD.RevHoldBackPct = 50; else back.CurveAD.RevTapBackPct = 50;
                    Profile pause = X21On(Profile.CreateLeoDefaultV52("v")); if (hold) pause.CurveAD.RevHoldPauseMs = 100; else pause.CurveAD.RevTapPauseMs = 100;
                    Profile outp = X21On(Profile.CreateLeoDefaultV52("v")); if (hold) outp.CurveAD.RevHoldOutPct = 200; else outp.CurveAD.RevTapOutPct = 200;
                    Profile other = X21On(Profile.CreateLeoDefaultV52("v")); if (hold) other.CurveAD.RevTapBackPct = 50; else other.CurveAD.RevHoldBackPct = 50;
                    double[] pb = probe(back), pp = probe(pause), po = probe(outp), px = probe(other);
                    info += kinds[kk] + ": rest after " + F(p0[0]) + "->" + F(pb[0]) + " ms, at rest " + F(p0[1] - p0[0]) + "->" + F(pp[1] - pp[0]) + " ms, lands " + F(p0[2]) + "->" + F(po[2]) + " ms; ";
                    if (!(p0[0] > 0 && pb[0] > 0 && pb[0] < p0[0] * 0.75)) d += kinds[kk] + " back; ";
                    if (!(Math.Abs((pp[1] - pp[0]) - (p0[1] - p0[0]) - 100) <= 2)) d += kinds[kk] + " pause; ";
                    if (!(po[2] > p0[2] + 200)) d += kinds[kk] + " out; ";
                    if (px[0] != p0[0] || px[2] != p0[2]) d += kinds[kk] + ": the other kind's value changed it; ";
                }
                Check("X19-7 长按后换向 / 短按后换向: 回去 50 % reaches rest sooner, 中间多停 100 ms rests 100 ms longer, 出去 200 % lands later; each kind only by its own values (" + info + ")", d.Length == 0, d);
            }
            // X19-8 default slots
            {
                string d = "";
                // X21: Leo's new numbers landed (最新推荐 != v5.2 推荐 now)
                if (X19Fnv(LeoDefaultV52Json.Text) != X19V52TextHash) d += "LeoDefaultV52Json.Text changed (fnv " + X19Fnv(LeoDefaultV52Json.Text).ToString("x16") + "); ";
                if (LeoDefaultV52Json.ProfileName != "Leo默认 (旧)") d += "v5.2 profile name; ";
                GlobalSettings g = GlobalSettings.CreateDefault();
                if (X19Json(g.Profiles[0]) != X19Json(Profile.CreateLeoDefault(g.Profiles[0].Name))) d += "fresh install != 最新推荐; ";
                string keys0 = SettingsIO.Serialize(g);
                for (int slot = 0; slot < 2; slot++)
                {
                    Profile p = g.FindProfile(g.ActiveProfile);
                    string name = p.Name;
                    p.RecoilMaxPx = 3; p.Dirs[0].OffY = 99; p.CurveAD.DurationMs = 777; p.CurveAD.AltDampPct = 40; p.CurveWS.RevHoldOutPct = 300; p.LeanMs = 55;
                    p.SaveAsDefault("snap");
                    Profile n = g.RestoreSlot(p, slot);
                    Profile want = slot == GlobalSettings.SlotV52 ? Profile.CreateLeoDefaultV52(name) : Profile.CreateLeoDefault(name);
                    want.DefaultsSlotUsed = slot + 1; // X19b: the slot used is recorded for the settings snapshot
                    if (n.Name != name || g.FindProfile(name) != n || g.ActiveProfile != name) d += slot + " name / list; ";
                    if (n.SavedDefault == null || n.SavedDefaultAt != "snap" || n.SavedDefault.RecoilMaxPx != 3) d += slot + " snapshot lost; ";
                    if (X19Json(n) != X19Json(want)) d += slot + " not field by field; ";
                }
                GlobalSettings g2; string err;
                SettingsIO.TryParse(keys0, out g2, out err);
                if (g.Keys.Get(KeyBindings.ActionFire) != g2.Keys.Get(KeyBindings.ActionFire) || g.ResolutionScale != g2.ResolutionScale || g.TapThresholdMs != g2.TapThresholdMs) d += "globals; ";
                {
                    Profile p = g.FindProfile(g.ActiveProfile);
                    p.RecoilMaxPx = 7; p.CurveAD.TapBackPct = 60; p.SaveAsDefault("mine");
                    p.RecoilMaxPx = 1; p.CurveAD.TapBackPct = 100;
                    Profile n = g.RestoreSlot(p, GlobalSettings.SlotMine);
                    if (n.RecoilMaxPx != 7 || n.CurveAD.TapBackPct != 60 || n.SavedDefaultAt != "mine") d += "mine; ";
                    Profile none = Profile.CreateLeoDefault("none"); g.Profiles.Add(none);
                    if (g.RestoreSlot(none, GlobalSettings.SlotMine) != none) d += "mine without snapshot; ";
                }
                {
                    Profile p = g.FindProfile(g.ActiveProfile);
                    p.Style.Gap = p.Style.Gap + 1;
                    double dia = p.Style.Gap;
                    Profile n = g.RestoreSlot(p, GlobalSettings.SlotV52);
                    if (n.Style.Gap != dia) d += "外观 not kept; ";
                }
                Check("X19-8 默认方案: 「v5.2 推荐」 = frozen v5.2 profile field by field, 「最新推荐」 = CreateLeoDefault, 「我的默认」 = snapshot; name / snapshot / keys / globals / 外观 kept; fresh install = 最新推荐", d.Length == 0, d);
            }
            // X19-9 移动 page and 恢复 menu (source)
            {
                string src = System.IO.File.ReadAllText(System.IO.Path.Combine(UiSrcDir(), "SettingsForm.PageMove.cs"));
                string form = System.IO.File.ReadAllText(System.IO.Path.Combine(UiSrcDir(), "SettingsForm.cs"));
                string d = "";
                foreach (string s in new string[] { "Group(\"移动曲线\"", "Group(\"回正曲线\"", "Group(\"短按和来回快按\"", "Group(\"长按后换向\"", "Group(\"默认方案\"",
                    "Btn(\"v5.2 推荐\"", "AccentBtn(\"最新推荐\"", "Btn(\"我的默认\"", "ed.ShowPosition = true", "SpeedBoxes(", "ed.SpeedsOf", "Check(\"启用\"", "Lbl(\"回正时间\")",
                    "\"短按回去时间\"", "\"回去最快倍数\"", "\"来回快按幅度\"", "\"来回快按判定时间\"", "\"减速回去时间\"", "\"中间多停\"", "\"加速出去时间\"", "\"短按后换向：回去\"" })
                    if (src.IndexOf(s, StringComparison.Ordinal) < 0) d += s + "; ";
                int def = 0; for (int i = src.IndexOf("Btn(\"恢复默认\"", StringComparison.Ordinal); i >= 0; i = src.IndexOf("Btn(\"恢复默认\"", i + 1, StringComparison.Ordinal)) def++;
                if (def < 4) d += "恢复默认 buttons " + def + "; ";
                if (src.IndexOf("ed.Enabled = false", StringComparison.Ordinal) >= 0) d += "move curve still read-only; ";
                foreach (string s in new string[] { "恢复到最新推荐", "恢复到 v5.2 推荐", "RestoreSlotUi(GlobalSettings.SlotV52)", "G.RestoreSlot(cur, slot)" })
                    if (form.IndexOf(s, StringComparison.Ordinal) < 0) d += "form: " + s + "; ";
                Check("X19-9 移动 page: 移动曲线 (editable, 5 boxes, position line) / 回正曲线 / 短按和来回快按 / 长按后换向 with A/D + W/S and 恢复默认; 默认方案 row; 恢复 menu has 3 slots", d.Length == 0, d);
            }
            // X19-10 text
            {
                string src = UiSrcDir();
                string root = System.IO.Path.GetDirectoryName(src);
                string r1 = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "README.txt"));
                string r2 = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "说明 README.txt"));
                string help = System.IO.File.ReadAllText(System.IO.Path.Combine(src, "HelpText.cs"));
                string faq = System.IO.File.ReadAllText(System.IO.Path.Combine(src, "FaqText.cs"));
                string guide = System.IO.File.ReadAllText(System.IO.Path.Combine(src, "GuideText.cs"));
                string d = "";
                if (r1 != r2) d += "README copies differ; ";
                foreach (string s in new string[] { "回正曲线", "来回快按幅度", "长按后换向", "v5.2 推荐", "最新推荐", "我的默认" })
                {
                    if (r1.IndexOf(s, StringComparison.Ordinal) < 0) d += "README " + s + "; ";
                    if (guide.IndexOf(s, StringComparison.Ordinal) < 0) d += "guide " + s + "; ";
                }
                foreach (string s in new string[] { "回正曲线", "来回快按", "长按后换向" }) if (help.IndexOf(s, StringComparison.Ordinal) < 0) d += "help " + s + "; ";
                if (faq.IndexOf("来回快按", StringComparison.Ordinal) < 0 || faq.IndexOf("v5.2 推荐", StringComparison.Ordinal) < 0) d += "faq; ";
                Check("X19-10 README (both copies identical), 指南, help and FAQ explain 回正曲线 / 来回快按 / 长按后换向 and the three default slots", d.Length == 0, d);
            }
        }

        const ulong X19V52TextHash = 0x540c5475876d81d7UL;

        static ulong X19Fnv(string s)
        {
            ulong h = 14695981039346656037UL;
            foreach (char c in s) { h ^= (ulong)c; h *= 1099511628211UL; }
            return h;
        }
    }
}
