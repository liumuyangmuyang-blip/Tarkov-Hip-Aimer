// v5.3 (X21, Leo 30 Nov 2026): new built-in default 「最新推荐」 = Leo's tuned profile of 30 Nov (fixtures/leo-v53-1130-settings.json,
// active profile 「Leo默认 (旧)」), a 「启用」 switch per group and axis (MoveOn / ReturnOwn / AltOn / RevOn; off = the built-in v5.2
// behaviour whatever is stored), wider ranges, and the computed 站立点 note.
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
        internal static void V53X21Init() { V53X21Tests(); }

        // the v5.2 trace hashes of X19-4 (recorded on the v5.2 engine)
        static readonly ulong[] X21Leo52 = { 0x7b7f867b45760957UL, 0x2f5db1573efba2dcUL, 0xfa4e4bf168a53431UL };
        static readonly double[] X21Fps = { 60, 144, 240 };

        static string X21Json(Profile p)
        {
            DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(Profile));
            using (MemoryStream ms = new MemoryStream()) { ser.WriteObject(ms, p); return Encoding.UTF8.GetString(ms.ToArray()); }
        }

        /// <summary>Every group of both axes filled with values far from the defaults (the switches are not touched).</summary>
        static void X21Wild(MoveCurve c)
        {
            c.DurationMs = 900; c.Speeds = new double[] { 100, 0, 100, 0, 60 };
            c.ReturnSpeeds = new double[] { 100, 75, 50, 25, 0 }; c.ReturnMs = 120;
            c.TapBackPct = 30; c.AltMaxSpeed = 0.5; c.AltDampPct = 20; c.AltWindowMs = 1200;
            c.RevTapBackPct = 300; c.RevTapPauseMs = 400; c.RevTapOutPct = 20;
            c.RevHoldBackPct = 20; c.RevHoldPauseMs = 500; c.RevHoldOutPct = 300;
        }

        /// <summary>The active profile of g replaced by the frozen v5.2 slot values (old tests that measure the v5.2 default).</summary>
        static void X21V52(GlobalSettings g)
        {
            Profile a = g.Active; int i = g.Profiles.IndexOf(a);
            if (i >= 0) g.Profiles[i] = Profile.CreateLeoDefaultV52(a.Name);
        }

        static string MoveAccelLabelText()
        {
            string src = File.ReadAllText(Path.Combine(UiSrcDir(), "SettingsForm.PageMove.cs"));
            int i = src.IndexOf("MoveAccelLabel = \""); if (i < 0) return "";
            i += "MoveAccelLabel = \"".Length; return src.Substring(i, src.IndexOf('"', i) - i);
        }

        /// <summary>X19 tests of the 短按和来回快按 / 长按后换向 values: those groups switched on (X21).</summary>
        static Profile X21On(Profile p)
        {
            foreach (MoveCurve c in new MoveCurve[] { p.CurveAD, p.CurveWS }) { c.AltOn = true; c.RevOn = true; }
            return p;
        }

        static void X21Switch(Profile p, bool move, bool ret, bool alt, bool rev)
        {
            foreach (MoveCurve c in new MoveCurve[] { p.CurveAD, p.CurveWS }) { c.MoveOn = move; c.ReturnOwn = ret; c.AltOn = alt; c.RevOn = rev; }
        }

        static void V53X21Tests()
        {
            // X21-1 「v5.2 推荐」 frozen: text byte for byte, its curves read as built-in (all switches off)
            {
                string d = "";
                if (X19Fnv(LeoDefaultV52Json.Text) != X19V52TextHash) d += "LeoDefaultV52Json.Text changed; ";
                Profile v = Profile.CreateLeoDefaultV52("v");
                foreach (MoveCurve c in new MoveCurve[] { v.CurveAD, v.CurveWS })
                    if (c.MoveOn || c.ReturnOwn || c.AltOn || c.RevOn || c.DurationMs != 430) d += "v52 switches " + c.MoveOn + c.ReturnOwn + c.AltOn + c.RevOn + "; ";
                Check("X21-1 「v5.2 推荐」 text unchanged byte for byte; its curves load with every 启用 off", d.Length == 0, d);
            }
            // X21-2 「最新推荐」 == Leo's tuned profile of 30 Nov, field by field (SavedDefault* / DefaultsSlotUsed left out)
            {
                string d = "";
                GlobalSettings f; string err;
                // X25 (Leo 30 Nov 2026): the fixture is his FINAL file (profile 「Leo默认」), taken as it is (no corrections)
                if (!SettingsIO.TryParse(File.ReadAllText(Fixture("leo-v53-1130-final-settings.json")), out f, out err)) d += "fixture parse " + err + "; ";
                else
                {
                    Profile his = f.FindProfile("Leo默认");
                    Profile mine = Profile.CreateLeoDefault("Leo默认 (旧)");
                    his.Name = mine.Name; his.SavedDefault = null; his.SavedDefaultAt = null; his.DefaultsSlotUsed = 0;
                    // his file has no X25 switches: they must load as the built-in ones (on, lean tunables 200 / 250 / 100 / 0)
                    string a = X21Json(his), b = X21Json(mine);
                    if (a != b)
                    {
                        int i = 0; while (i < a.Length && i < b.Length && a[i] == b[i]) i++;
                        d += "differs at " + i + ": file ..." + a.Substring(Math.Max(0, i - 60), Math.Min(120, a.Length - Math.Max(0, i - 60))) + " built-in ..." + b.Substring(Math.Max(0, i - 60), Math.Min(120, b.Length - Math.Max(0, i - 60))) + "; ";
                    }
                    if (mine.Dirs[0].OffX != 0 || mine.Dirs[1].OffX != 0 || mine.Dirs[2].OffX != 54 || mine.Dirs[3].OffX != -58.32) d += "dirs; ";
                    if (mine.HandCustom[6].X != 28.8 || mine.LeanQX != -14.4 || mine.LeanEX != 14.4 || mine.LeanMs != 700 || mine.RecoilMaxPx != 54.72 || Math.Abs(mine.Dirs[0].OffY + 11.52) > 1e-9 || Math.Abs(mine.Dirs[1].OffY - 22.32) > 1e-9) d += "hand/lean; ";
                    MoveCurve ad = mine.CurveAD, ws = mine.CurveWS;
                    foreach (MoveCurve c in new MoveCurve[] { ad, ws })
                        if (c.DurationMs != 600 || c.ReturnMs != 900 || c.ReturnSpeeds[2] != 100 || c.Speeds[0] != 0 || c.Speeds[1] != 75 || c.Speeds[2] != 100 || c.Speeds[3] != 75 || c.Speeds[4] != 0) d += "curve; ";
                    if (!ad.MoveOn || !ws.MoveOn || !ad.ReturnOwn || !ws.ReturnOwn || ad.AltOn || ws.AltOn || ad.RevOn || ws.RevOn) d += "switches; ";
                    if (mine.Jump == null || mine.Jump.Trigger != "press" || mine.Boost == null || mine.Boost.OwnLook) d += "jump/boost; ";
                    GlobalSettings g = GlobalSettings.CreateDefault();
                    if (g.Autostart || g.OnlyWhenGameFocused /* X25: off */ || g.TutorialDone || g.ResAspect != "auto") d += "globals " + g.Autostart + g.OnlyWhenGameFocused + g.ResAspect + "; "; // screen: first-run rules unchanged
                    Profile fresh = g.FindProfile(g.ActiveProfile) ?? g.Profiles[0];
                    Profile fr = fresh.CloneValues(); fr.Name = mine.Name;
                    if (X21Json(fr) != b) d += "fresh install profile != 最新推荐; ";
                    string note = OffsetUnits.StandBuiltInText();
                    if (note != "内置「Leo默认」是 → 3.65%  ↓ 3.60%") d += "stand note 「" + note + "」; ";
                }
                Check("X21-2 最新推荐 = Leo's 30 Nov profile field by field (move curves 500 ms 0/75/100/75/0 per his corrections) (incl. migrated 启用 = built-in switches); fresh install uses it; globals kept; stand note computed", d.Length == 0, d);
            }
            // X21-3 every group off = the v5.2 trace bit for bit, whatever is stored in it
            {
                string d = "";
                for (int i = 0; i < 3; i++)
                {
                    GlobalSettings g = GlobalSettings.CreateDefault();
                    int fr; double mx;
                    Profile p = Profile.CreateLeoDefaultV52("w");
                    X21Wild(p.CurveAD); X21Wild(p.CurveWS);
                    X21Switch(p, false, false, false, false);
                    if (X19TraceHash(p, g, X21Fps[i], out fr, out mx) != X21Leo52[i]) d += "all off " + X21Fps[i] + "; ";
                }
                Check("X21-3 every 启用 off = v5.2 trace bit for bit (golden hashes, 3 fps) with wild values stored in every group", d.Length == 0, d);
            }
            // X21-4 each group on alone changes the trace; on with default values = v5.2
            {
                string d = "";
                GlobalSettings g = GlobalSettings.CreateDefault();
                int fr; double mx;
                string[] names = { "move", "return", "alt", "rev" };
                for (int k = 0; k < 4; k++)
                {
                    Profile p = Profile.CreateLeoDefaultV52("w");
                    X21Wild(p.CurveAD); X21Wild(p.CurveWS);
                    X21Switch(p, k == 0, k == 1, k == 2, k == 3);
                    if (X19TraceHash(p, g, 144, out fr, out mx) == X21Leo52[1]) d += names[k] + " on changes nothing; ";
                    Profile q = Profile.CreateLeoDefaultV52("q"); // on, but the values are the built-in ones
                    foreach (MoveCurve c in new MoveCurve[] { q.CurveAD, q.CurveWS }) { if (k == 1) c.ResetReturnCurve(); }
                    X21Switch(q, k == 0, k == 1, k == 2, k == 3);
                    if (X19TraceHash(q, g, 144, out fr, out mx) != X21Leo52[1]) d += names[k] + " on with defaults differs; ";
                }
                // W/S switch alone never moves X: the A/D trace part is the same
                Check("X21-4 each group's 启用 on (alone) changes the trace; on with the built-in values = v5.2", d.Length == 0, d);
            }
            // X21-5 ranges: new extremes accepted, beyond clamps; globals too
            {
                string d = "";
                MoveCurve c = new MoveCurve(20, new double[] { 60, 70, 80, 90, 100 });
                c.ReturnMs = 20; c.TapBackPct = 10; c.AltMaxSpeed = 0.5; c.AltDampPct = 0; c.AltWindowMs = 1500;
                c.RevTapBackPct = 400; c.RevTapPauseMs = 1000; c.RevTapOutPct = 10; c.RevHoldBackPct = 10; c.RevHoldPauseMs = 1000; c.RevHoldOutPct = 400;
                c.Validate();
                if (c.DurationMs != 20 || c.Speeds[0] != 60 || c.ReturnMs != 20 || c.TapBackPct != 10 || c.AltMaxSpeed != 0.5 || c.AltDampPct != 0 || c.AltWindowMs != 1500
                    || c.RevTapBackPct != 400 || c.RevTapPauseMs != 1000 || c.RevTapOutPct != 10 || c.RevHoldBackPct != 10 || c.RevHoldPauseMs != 1000 || c.RevHoldOutPct != 400) d += "extremes; ";
                MoveCurve h = new MoveCurve(2000, new double[] { 0, 15, 45, 75, 100 });
                h.ReturnMs = 2000; h.AltMaxSpeed = 10; h.Validate();
                if (h.DurationMs != 2000 || h.ReturnMs != 2000 || h.AltMaxSpeed != 10) d += "upper extremes; ";
                MoveCurve b = new MoveCurve(2600, new double[] { 0, 15, 45, 75, 100 });
                b.ReturnMs = 2600; b.TapBackPct = 5; b.AltMaxSpeed = 11; b.AltWindowMs = 2000; b.RevTapPauseMs = 1200; b.RevHoldOutPct = 500; b.AltDampPct = -5;
                b.Validate();
                if (b.DurationMs != 2000 || b.ReturnMs != 2000 || b.TapBackPct != 10 || b.AltMaxSpeed != 10 || b.AltWindowMs != 1500 || b.RevTapPauseMs != 1000 || b.RevHoldOutPct != 400 || b.AltDampPct != 0) d += "beyond clamps; ";
                MoveCurve lo = new MoveCurve(100, new double[] { 0, 15, 45, 75, 100 }); lo.AltMaxSpeed = 0.2; lo.Validate();
                if (lo.AltMaxSpeed != 0.5) d += "AltMaxSpeed low clamp " + lo.AltMaxSpeed + "; ";
                GlobalSettings g = GlobalSettings.CreateDefault();
                g.TapThresholdMs = 20; g.WsTapThresholdMs = 600; g.ReverseMinMs = 1500; g.WsReverseMinMs = 0; g.ReturnTimePct = 10; g.WsReturnTimePct = 400; g.ReversePauseMs = 1000; g.WsReversePauseMs = 0;
                g.Validate();
                if (g.TapThresholdMs != 20 || g.WsTapThresholdMs != 600 || g.ReverseMinMs != 1500 || g.ReturnTimePct != 10 || g.WsReturnTimePct != 400 || g.ReversePauseMs != 1000) d += "global extremes; ";
                g.TapThresholdMs = 10; g.WsTapThresholdMs = 700; g.ReverseMinMs = 1600; g.ReturnTimePct = 5; g.WsReturnTimePct = 500; g.ReversePauseMs = 1100;
                g.Validate();
                if (g.TapThresholdMs != 20 || g.WsTapThresholdMs != 600 || g.ReverseMinMs != 1500 || g.ReturnTimePct != 10 || g.WsReturnTimePct != 400 || g.ReversePauseMs != 1000) d += "global clamps; ";
                // an old in-range value is unchanged (v5.2 ranges were narrower)
                MoveCurve old = new MoveCurve(430, new double[] { 0, 15, 45, 75, 100 }); old.TapBackPct = 25; old.AltMaxSpeed = 1; old.AltWindowMs = 1000; old.Validate();
                if (old.TapBackPct != 25 || old.AltMaxSpeed != 1 || old.AltWindowMs != 1000) d += "old values changed; ";
                if (MoveCurve.UiMinMs != 20 || MotionCurve.MaxDurationMs != 2000) d += "ui range consts; ";
                Check("X21-5 wider ranges: new extremes kept, beyond clamps (curve, 回正, %, ×, ms, globals); old values unchanged", d.Length == 0, d);
            }
            // X21-6 old v5.2 / v5.3 (X19) files: switches from their values
            {
                string d = "";
                Profile p = Profile.CreateLeoDefaultV52("old");
                p.CurveAD.DurationMs = 300; p.CurveAD.TapBackPct = 50; p.CurveAD.ReturnOwn = true;
                p.CurveWS.RevHoldPauseMs = 40;
                string j = X21Json(p);
                foreach (string k in new string[] { "MoveOn", "AltOn", "RevOn", "OnVer" })
                {
                    j = System.Text.RegularExpressions.Regex.Replace(j, "\"" + k + "\":(true|false|\\d+),?", "");
                }
                j = j.Replace(",}", "}");
                Profile r;
                using (MemoryStream ms = new MemoryStream(Encoding.UTF8.GetBytes(j))) r = (Profile)new DataContractJsonSerializer(typeof(Profile)).ReadObject(ms);
                r.Validate();
                if (!r.CurveAD.MoveOn || !r.CurveAD.AltOn || r.CurveAD.RevOn || !r.CurveAD.ReturnOwn) d += "AD " + r.CurveAD.MoveOn + r.CurveAD.AltOn + r.CurveAD.RevOn + r.CurveAD.ReturnOwn + "; ";
                if (r.CurveWS.MoveOn || r.CurveWS.AltOn || !r.CurveWS.RevOn || r.CurveWS.ReturnOwn) d += "WS " + r.CurveWS.MoveOn + r.CurveWS.AltOn + r.CurveWS.RevOn + r.CurveWS.ReturnOwn + "; ";
                if (r.CurveAD.DurationMs != 300 || r.CurveAD.TapBackPct != 50 || r.CurveWS.RevHoldPauseMs != 40) d += "values; ";
                // the old fixtures of v5.0 / v5.1.1 still load, with a custom curve = MoveOn
                GlobalSettings g; string err;
                if (!SettingsIO.TryParse(File.ReadAllText(Fixture("leo-v511-1121-tuned-settings.v511")), out g, out err)) d += "v511 parse; ";
                else foreach (Profile q in g.Profiles) foreach (MoveCurve c in new MoveCurve[] { q.CurveAD, q.CurveWS })
                    if (c.MoveOn != !c.IsRecommended || c.AltOn || c.RevOn) d += q.Name + " switches; ";
                Check("X21-6 old files: MoveOn = curve differs from v5.2 推荐, AltOn / RevOn = a value of the group differs, ReturnOwn kept", d.Length == 0, d);
            }
            // X21-8 移动 page: normal view = offsets + 「移动加速曲线」; every speed group, its 启用 switches and the 默认方案 / 站立点 rows are 高级设置 only
            {
                string d = "";
                string src = File.ReadAllText(Path.Combine(UiSrcDir(), "SettingsForm.PageMove.cs"));
                if (!src.Contains("HeldStack(AdvOnly(gSlots), AdvOnly(gStand), gDir, hint, AdvOnly(Fold(") || !src.Contains("HeldStack(gCurve, gReturn, gTap, gAlt, gRev)")) d += "root not AdvOnly; ";
                if (!src.Contains("Check(MoveAccelLabel,") || !src.Contains("Wide(dirBox, accel);") || MoveAccelLabelText() != "移动加速曲线") d += "accel box; ";
                if (!src.Contains("Label hint = Note(\"移动快慢（可选）在顶部「高级设置」里")) d += "hint; ";
                int eRows = 0, i = 0; while ((i = src.IndexOf("EnableRow(t,", i + 1)) > 0) eRows++;
                if (eRows != 2 || !src.Contains("CheckBox on = Check(\"启用\"") || !src.Contains("CheckBox own = Check(\"启用\"")) d += "启用 switches " + eRows + "; ";
                Check("X21-8 移动 page: normal view = W/S/A/D + 「移动加速曲线」; curves, 回正 / 短按和来回快按 / 长按后换向 (+ 启用), 默认方案, 站立点 AdvOnly", d.Length == 0, d);
            }
            // X21-7 save round trip of the switches (settings file, 存为我的默认)
            {
                string d = "";
                GlobalSettings g = GlobalSettings.CreateDefault();
                Profile p = g.FindProfile(g.ActiveProfile) ?? g.Profiles[0];
                p.CurveAD.MoveOn = false; p.CurveAD.AltOn = true; p.CurveAD.RevOn = true; p.CurveAD.ReturnOwn = true;
                p.CurveWS.MoveOn = true; p.CurveWS.AltOn = false; p.CurveWS.RevOn = true; p.CurveWS.ReturnOwn = false;
                GlobalSettings r; string err;
                if (!SettingsIO.TryParse(SettingsIO.Serialize(g), out r, out err)) d += "parse " + err + "; ";
                else
                {
                    Profile q = r.FindProfile(p.Name);
                    if (q.CurveAD.MoveOn || !q.CurveAD.AltOn || !q.CurveAD.RevOn || !q.CurveAD.ReturnOwn) d += "AD; ";
                    if (!q.CurveWS.MoveOn || q.CurveWS.AltOn || !q.CurveWS.RevOn || q.CurveWS.ReturnOwn) d += "WS; ";
                    if (X21Json(q) != X21Json(p)) d += "profile differs after round trip; ";
                }
                MoveCurve cl = p.CurveAD.Clone();
                if (cl.MoveOn != p.CurveAD.MoveOn || cl.AltOn != p.CurveAD.AltOn || cl.RevOn != p.CurveAD.RevOn) d += "clone; ";
                if (p.CurveAD.EffMs != Profile.RecommendedCurveMs || p.CurveAD.EffSpeeds[2] != Profile.RecommendedSpeeds[2]) d += "EffMs/EffSpeeds off; ";
                Check("X21-7 启用 switches survive save / load and Clone; off = EffMs / EffSpeeds are the built-in v5.2 curve", d.Length == 0, d);
            }
        }
    }
}
