// PURE file: only System. Compiles under net48 (C# 5) and net8.0.
// v5.3 (X19b, Leo 30 Nov 2026): the anonymous settings snapshot "cfg" sent with the FIRST heartbeat of each session (only
// while 发送匿名统计 is on; Net.Usage.cs UsageHeartbeat). Exactly the keys of Keys, each a bool, a small int or one word
// from a fixed list. Never a name, path, profile name, PNG name, key binding or any free text from the settings.
using System;
using System.Globalization;
using System.Text;

namespace TarkovCrosshair
{
    /// <summary>Machine facts the snapshot needs that GlobalSettings does not hold (filled by the app, fakes in tests).</summary>
    internal sealed class UsageEnv
    {
        public int MonitorHz;
        public int DpiPct;
        public int CpuCores;
        public bool FilterOn;
        /// <summary>The filter's current preset name (mapped to 通用 / 黑夜模式 / custom; never sent as is).</summary>
        public string FilterPreset;
    }

    internal static class UsageSnapshot
    {
        /// <summary>Every key the snapshot may carry, in the order written.</summary>
        public static readonly string[] Keys = new string[]
        {
            "res", "aspect", "stretched", "fov", "ads", "lean", "hand_on", "boost_on", "boost_toggle", "ammo_on", "anim_preset",
            "grenade_hide", "stand_lean_custom", "stand_zero", "filter_on", "filter_preset", "perf_mode", "autostart", "only_focus",
            "jump_trigger", "ad_custom", "ws_custom", "defaults_slot", "monitor_hz", "dpi_pct", "cpu_cores"
        };

        /// <summary>The JSON object (no spaces), or null when g is null.</summary>
        public static string Build(GlobalSettings g, Profile p, UsageEnv env)
        {
            if (g == null) return null;
            if (env == null) env = new UsageEnv();
            StringBuilder b = new StringBuilder(512);
            b.Append('{');
            Str(b, "res", Int(g.ResGameW, 0, 20000) + "x" + Int(g.ResGameH, 0, 20000));
            Str(b, "aspect", OneOf(g.ResAspect, ViewScaleAspectIds(), "custom"));
            Bool(b, "stretched", g.PictureStretched);
            Num(b, "fov", Int(g.ResFov, 0, 200));
            Str(b, "ads", g.AdsMode == "toggle" ? "toggle" : "hold");
            Str(b, "lean", g.LeanMode == "toggle" ? "toggle" : "hold");
            Bool(b, "hand_on", g.HandEnabled);
            Bool(b, "boost_on", g.BoostEnabled);
            Bool(b, "boost_toggle", g.BoostToggle);
            Bool(b, "ammo_on", g.AmmoOn);
            Str(b, "anim_preset", OneOf(g.AnimPreset, GlobalSettings.AnimPresetIds, "custom"));
            Bool(b, "grenade_hide", g.GrenadeHideOn);
            Bool(b, "stand_lean_custom", p != null && !p.StandLeanSame);
            Bool(b, "stand_zero", p != null && p.StandAsZero);
            Bool(b, "filter_on", env.FilterOn);
            Str(b, "filter_preset", env.FilterPreset == "通用" ? "通用" : env.FilterPreset == "黑夜模式" ? "黑夜模式" : "custom");
            Bool(b, "perf_mode", g.PerfMode);
            Bool(b, "autostart", g.Autostart);
            Bool(b, "only_focus", g.OnlyWhenGameFocused);
            Str(b, "jump_trigger", p != null && p.Jump != null && p.Jump.OnRelease ? "release" : "press");
            Profile latest = Profile.CreateLeoDefault("x");
            GlobalSettings gd = new GlobalSettings();
            Bool(b, "ad_custom", p != null && (!SameCurve(p.CurveAD, latest.CurveAD) || g.TapThresholdMs != gd.TapThresholdMs
                || g.ReverseMinMs != gd.ReverseMinMs || g.ReturnTimePct != gd.ReturnTimePct || g.ReversePauseMs != gd.ReversePauseMs));
            Bool(b, "ws_custom", p != null && (!SameCurve(p.CurveWS, latest.CurveWS) || g.WsTapThresholdMs != gd.WsTapThresholdMs
                || g.WsReverseMinMs != gd.WsReverseMinMs || g.WsReturnTimePct != gd.WsReturnTimePct || g.WsReversePauseMs != gd.WsReversePauseMs));
            Str(b, "defaults_slot", SlotState(p));
            Num(b, "monitor_hz", Clamp(env.MonitorHz, 0, 1000));
            Num(b, "dpi_pct", Clamp(env.DpiPct, 0, 1000));
            Num(b, "cpu_cores", Clamp(env.CpuCores, 0, 1024));
            if (b[b.Length - 1] == ',') b.Length--;
            b.Append('}');
            return b.ToString();
        }

        /// <summary>"v52" / "latest" / "mine": the profile still holds exactly the values of the slot last restored (none
        /// restored = the fresh-install 最新推荐); "edited" once any value differs.</summary>
        public static string SlotState(Profile p)
        {
            if (p == null) return "edited";
            int slot = p.DefaultsSlotUsed - 1;
            if (slot < 0) return SameValues(p, Ref(p, GlobalSettings.SlotLatest)) ? "latest" : "edited";
            Profile r = Ref(p, slot);
            if (r == null || !SameValues(p, r)) return "edited";
            return slot == GlobalSettings.SlotV52 ? "v52" : slot == GlobalSettings.SlotLatest ? "latest" : "mine";
        }

        /// <summary>What a restore of that slot would give this profile (外观 kept as RestoreSlot does), or null.</summary>
        private static Profile Ref(Profile p, int slot)
        {
            Profile r;
            if (slot == GlobalSettings.SlotMine)
            {
                if (p.SavedDefault == null) return null;
                r = p.SavedDefault.CloneValues();
            }
            else
            {
                r = slot == GlobalSettings.SlotV52 ? Profile.CreateLeoDefaultV52(p.Name) : Profile.CreateLeoDefault(p.Name);
                r.CopyAppearanceFrom(p);
            }
            r.Validate();
            return r;
        }

        private static bool SameValues(Profile a, Profile b)
        {
            return Canon(a) == Canon(b);
        }

        private static string Canon(Profile p)
        {
            Profile c = p.CloneValues();
            c.Name = "";
            c.DefaultsSlotUsed = 0;
            return SettingsIO.ExportProfile(c);
        }

        private static bool SameCurve(MoveCurve a, MoveCurve b)
        {
            if (a == null || b == null) return a == b;
            if (a.DurationMs != b.DurationMs || !SameArr(a.Speeds, b.Speeds) || a.ReturnOwn != b.ReturnOwn) return false;
            if (a.MoveOn != b.MoveOn || a.AltOn != b.AltOn || a.RevOn != b.RevOn) return false; // X21: the 启用 switches
            if (a.ReturnOwn && (a.ReturnMs != b.ReturnMs || !SameArr(a.ReturnSpeeds, b.ReturnSpeeds))) return false;
            return a.TapBackPct == b.TapBackPct && a.AltMaxSpeed == b.AltMaxSpeed && a.AltDampPct == b.AltDampPct && a.AltWindowMs == b.AltWindowMs
                && a.RevTapBackPct == b.RevTapBackPct && a.RevTapPauseMs == b.RevTapPauseMs && a.RevTapOutPct == b.RevTapOutPct
                && a.RevHoldBackPct == b.RevHoldBackPct && a.RevHoldPauseMs == b.RevHoldPauseMs && a.RevHoldOutPct == b.RevHoldOutPct;
        }

        private static bool SameArr(double[] a, double[] b)
        {
            if (a == null || b == null) return a == b;
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private static string[] ViewScaleAspectIds() { return ViewScale.AspectIds; }

        private static string OneOf(string v, string[] allowed, string other)
        {
            if (v != null && allowed != null) foreach (string a in allowed) if (a == v) return a;
            return other;
        }

        private static int Int(double v, int lo, int hi)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return 0;
            return Clamp((int)Math.Round(Math.Max(-1e9, Math.Min(1e9, v))), lo, hi);
        }

        private static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }

        private static void Str(StringBuilder b, string k, string v)
        {
            // v is always one of the fixed words above (ASCII, digits, 'x', ':', or 通用 / 黑夜模式): no escaping needed
            b.Append('"').Append(k).Append("\":\"").Append(v).Append("\",");
        }

        private static void Bool(StringBuilder b, string k, bool v) { b.Append('"').Append(k).Append("\":").Append(v ? "true" : "false").Append(','); }

        private static void Num(StringBuilder b, string k, int v) { b.Append('"').Append(k).Append("\":").Append(v.ToString(CultureInfo.InvariantCulture)).Append(','); }
    }
}
