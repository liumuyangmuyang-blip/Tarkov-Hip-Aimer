// v5.3 (X19b, Leo 30 Nov 2026): the anonymous settings snapshot "cfg" (UsageSnapshot.Build) sent with the FIRST heartbeat of
// each session only, while 发送匿名统计 is on; the exact privacy text 「为改善功能和使用体验，收集匿名数据。」 everywhere.
using System;
using System.Collections.Generic;
using System.IO;

namespace TarkovCrosshair.Tests
{
    static partial class Program
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void V53X19bInit() { V53X19bTests(); }

        static readonly string[] X19bSpecKeys = {
            "res", "aspect", "stretched", "fov", "ads", "lean", "hand_on", "boost_on", "boost_toggle", "ammo_on", "anim_preset",
            "grenade_hide", "stand_lean_custom", "stand_zero", "filter_on", "filter_preset", "perf_mode", "autostart", "only_focus",
            "jump_trigger", "ad_custom", "ws_custom", "defaults_slot", "monitor_hz", "dpi_pct", "cpu_cores" };

        static UsageEnv X19bEnv() { UsageEnv e = new UsageEnv(); e.MonitorHz = 144; e.DpiPct = 150; e.CpuCores = 16; e.FilterOn = true; e.FilterPreset = "黑夜模式"; return e; }

        static string X19bCfg(GlobalSettings g) { return UsageSnapshot.Build(g, g.FindProfile(g.ActiveProfile), X19bEnv()); }

        /// <summary>"" = every key is whitelisted, present once, and its value is coarse (bool, small int, or one fixed word).</summary>
        static string X19bShape(string json)
        {
            string d = "";
            Dictionary<string, object> o = MiniJson.Obj(MiniJson.TryParse(json));
            if (o == null) return "not a JSON object; ";
            if (o.Count != X19bSpecKeys.Length) d += "key count " + o.Count + "; ";
            foreach (string k in X19bSpecKeys) if (!o.ContainsKey(k)) d += "missing " + k + "; ";
            List<string> words = new List<string>(ViewScale.AspectIds);
            words.AddRange(GlobalSettings.AnimPresetIds);
            words.AddRange(new string[] { "custom", "hold", "toggle", "通用", "黑夜模式", "press", "release", "v52", "latest", "mine", "edited" });
            foreach (KeyValuePair<string, object> kv in o)
            {
                if (Array.IndexOf(X19bSpecKeys, kv.Key) < 0) { d += "extra key " + kv.Key + "; "; continue; }
                object v = kv.Value;
                if (v is bool) continue;
                if (v is double) { double n = (double)v; if (n != Math.Floor(n) || n < 0 || n > 20000) d += kv.Key + " not a small int; "; continue; }
                string s = v as string;
                if (s == null) { d += kv.Key + " not a scalar; "; continue; }
                if (kv.Key == "res") { if (!System.Text.RegularExpressions.Regex.IsMatch(s, @"^\d{1,5}x\d{1,5}$")) d += "res " + s + "; "; continue; }
                if (!words.Contains(s)) d += kv.Key + " free text '" + s + "'; ";
            }
            return d;
        }

        static void V53X19bTests()
        {
            // X19b-1 whitelist: exactly the 26 keys of Leo's list, every value coarse; defaults read as expected
            {
                GlobalSettings g = GlobalSettings.CreateDefault();
                string j = X19bCfg(g);
                string d = X19bShape(j);
                if (string.Join(",", UsageSnapshot.Keys) != string.Join(",", X19bSpecKeys)) d += "Keys list != spec; ";
                object o = MiniJson.Parse(j);
                if (MiniJson.Str(o, "ads") != (g.AdsMode == "toggle" ? "toggle" : "hold") || MiniJson.Str(o, "filter_preset") != "黑夜模式" || MiniJson.Num(o, "monitor_hz", 0) != 144
                    || MiniJson.Num(o, "dpi_pct", 0) != 150 || MiniJson.Num(o, "cpu_cores", 0) != 16 || !MiniJson.Bool(o, "filter_on", false)) d += "values; ";
                if (MiniJson.Bool(o, "ad_custom", true) || MiniJson.Bool(o, "ws_custom", true) || MiniJson.Str(o, "defaults_slot") != "latest") d += "fresh install not latest / not custom; ";
                Check("X19b-1 cfg: exactly the 26 whitelisted keys, coarse values (bool / int / fixed word / WxH); fresh install = defaults_slot latest, ad/ws_custom false (" + j + ")", d.Length == 0, d);
            }
            // X19b-2 fuzz: names, paths, PNG names, free text and odd numbers in the settings never reach the snapshot
            {
                string d = "";
                string[] secrets = { "C:\\Users\\dev\\Desktop\\secret", "my-crosshair.png", "D:/games/tarkov", "dev", "\"},\"x\":{\"", "配置名字" };
                Random r = new Random(19);
                for (int i = 0; i < 300; i++)
                {
                    GlobalSettings g = GlobalSettings.CreateDefault();
                    Profile p = g.FindProfile(g.ActiveProfile);
                    string s = secrets[i % secrets.Length] + i;
                    p.Name = s; g.ActiveProfile = s;
                    p.Style.PngFile = secrets[(i + 1) % secrets.Length] + ".png";
                    g.AnimPreset = i % 3 == 0 ? s : g.AnimPreset;
                    g.ResAspect = i % 4 == 0 ? s : g.ResAspect;
                    g.AdsMode = i % 5 == 0 ? s : g.AdsMode;
                    g.GameWindowTitle = s;
                    g.ResGameW = r.Next(-5, 99999) + r.NextDouble(); g.ResGameH = i % 7 == 0 ? double.NaN : r.Next(0, 5000);
                    g.ResFov = i % 6 == 0 ? double.PositiveInfinity : r.Next(-100, 300);
                    p.SaveAsDefault(s);
                    UsageEnv e = X19bEnv(); e.FilterPreset = s; e.MonitorHz = r.Next(-9, 99999); e.DpiPct = -3; e.CpuCores = 9999;
                    string j = UsageSnapshot.Build(g, p, e);
                    string sh = X19bShape(j);
                    if (sh.Length > 0) { d += i + ": " + sh; break; }
                    foreach (string bad in new string[] { "Users", "dev", "secret", ".png", "png", "games", "\\", "/", "配置名字", s })
                        if (j.IndexOf(bad, StringComparison.Ordinal) >= 0) { d += i + " leaks '" + bad + "'; "; break; }
                    if (d.Length > 0) break;
                }
                Check("X19b-2 fuzz 300 settings with path-like profile names, PNG names, free text, NaN / huge numbers: snapshot stays whitelisted and coarse, never contains a name / path / PNG / free text", d.Length == 0, d);
            }
            // X19b-3 heartbeat: cfg only on the FIRST heartbeat of each session (also a new session after sleep or 409), never on
            // end; the snapshot is built once per session
            {
                DateTime t0 = new DateTime(2026, 11, 30, 1, 0, 0, DateTimeKind.Utc);
                NetPrefs yes = new NetPrefs(); yes.UsageAsked = true; yes.UsageOptIn = true;
                FakeHttp h = new FakeHttp();
                UsageHeartbeat hb = new UsageHeartbeat(h, yes, "https://example.test", "v5.3");
                int built = 0;
                hb.ConfigSource = delegate { built++; return X19bCfg(GlobalSettings.CreateDefault()); };
                hb.Tick(t0); hb.Tick(t0.AddMinutes(15)); hb.Tick(t0.AddMinutes(30));
                hb.Tick(t0.AddMinutes(30 + 90)); // PC slept: new session
                h.PostStatuses.Enqueue(409);
                hb.Tick(t0.AddMinutes(30 + 90 + 15)); // worker closed the run: resent at once on a new session
                hb.SendEnd();
                bool[] want = { true, false, false, true, false, true, false };
                string d = "";
                if (h.Posts.Count != want.Length) d += "posts " + h.Posts.Count + "; ";
                for (int i = 0; i < Math.Min(want.Length, h.Posts.Count); i++)
                {
                    object o = MiniJson.Parse(h.Posts[i]);
                    bool has = MiniJson.Obj(o).ContainsKey("cfg");
                    if (has != want[i]) d += "post " + i + (has ? " has" : " lacks") + " cfg; ";
                    if (has && X19bShape(h.Posts[i].Substring(h.Posts[i].IndexOf("\"cfg\":", StringComparison.Ordinal) + 6, h.Posts[i].Length - 1 - (h.Posts[i].IndexOf("\"cfg\":", StringComparison.Ordinal) + 6))).Length > 0) d += "post " + i + " cfg shape; ";
                    int keys = MiniJson.Obj(o).Count;
                    if (keys != (has ? 4 : (i == want.Length - 1 ? 4 : 3))) d += "post " + i + " keys " + keys + "; ";
                }
                if (built != 3) d += "built " + built + " times; ";
                // no source = the v5.2 payload exactly
                FakeHttp h3 = new FakeHttp();
                UsageHeartbeat plain = new UsageHeartbeat(h3, yes, "https://example.test", "v5.3");
                plain.Tick(t0);
                if (h3.Posts.Count != 1 || h3.Posts[0] != UsageHeartbeat.Payload(yes.UsageId, plain.SessionId, "v5.3", false)) d += "no source changed the payload; ";
                Check("X19b-3 cfg rides only on the first heartbeat of each session (start, after a sleep, after a 409), never on later ones or the end message; built once per session; no source = v5.2 payload", d.Length == 0, d);
            }
            // X19b-4 off switch: opted out / never asked / no worker = no request and the snapshot is never even built
            {
                string d = "";
                foreach (int k in new int[] { 0, 1, 2 })
                {
                    NetPrefs p = new NetPrefs(); p.UsageAsked = k != 1; p.UsageOptIn = k == 2;
                    FakeHttp h = new FakeHttp();
                    UsageHeartbeat hb = new UsageHeartbeat(h, p, k == 2 ? "" : "https://example.test", "v5.3");
                    int built = 0;
                    hb.ConfigSource = delegate { built++; return "{}"; };
                    hb.Tick(DateTime.UtcNow); hb.SendEnd();
                    if (h.Calls.Count != 0 || built != 0) d += "case " + k + ": calls " + h.Calls.Count + " built " + built + "; ";
                }
                Check("X19b-4 stats off (opted out, not asked, no worker URL): nothing sent, snapshot never built", d.Length == 0, d);
            }
            // X19b-5 defaults_slot and ad/ws_custom follow the restore buttons and later edits; the slot survives save / load
            {
                string d = "", err;
                GlobalSettings g = GlobalSettings.CreateDefault();
                Func<string, string> slot = delegate(string k) { return MiniJson.Str(MiniJson.Parse(X19bCfg(g)), k); };
                Func<string, bool> flag = delegate(string k) { return MiniJson.Bool(MiniJson.Parse(X19bCfg(g)), k, false); };
                Profile p = g.FindProfile(g.ActiveProfile);
                if (slot("defaults_slot") != "latest") d += "fresh; ";
                p = g.RestoreSlot(p, GlobalSettings.SlotV52);
                if (slot("defaults_slot") != "v52") d += "v52; ";
                GlobalSettings rt;
                if (!SettingsIO.TryParse(SettingsIO.Serialize(g), out rt, out err) || MiniJson.Str(MiniJson.Parse(X19bCfg(rt)), "defaults_slot") != "v52") d += "v52 after save / load; ";
                p.CurveAD.AltDampPct = 60;
                if (slot("defaults_slot") != "edited" || !flag("ad_custom")) d += "edit A/D; "; // X21: the v5.2 W/S curve now differs from 最新推荐 too
                p.SaveAsDefault("t");
                p = g.RestoreSlot(p, GlobalSettings.SlotLatest);
                if (slot("defaults_slot") != "latest" || flag("ad_custom")) d += "latest; ";
                g.WsTapThresholdMs = 120;
                if (!flag("ws_custom") || flag("ad_custom")) d += "W/S global; ";
                g.WsTapThresholdMs = new GlobalSettings().WsTapThresholdMs;
                p = g.RestoreSlot(p, GlobalSettings.SlotMine);
                if (slot("defaults_slot") != "mine" || !flag("ad_custom")) d += "mine; ";
                p.RecoilMaxPx += 1;
                if (slot("defaults_slot") != "edited") d += "mine edited; ";
                // an untouched profile file is written exactly as before (DefaultsSlotUsed 0 is never written)
                if (SettingsIO.ExportProfile(Profile.CreateLeoDefault("a")).IndexOf("DefaultsSlotUsed", StringComparison.Ordinal) >= 0) d += "slot written when unused; ";
                Check("X19b-5 defaults_slot: fresh = latest, after each button v52 / latest / mine, any later change = edited, kept through save / load; ad_custom / ws_custom per axis (curve tunables and the X13 globals)", d.Length == 0, d);
            }
            // X19b-6 privacy text: exactly 「为改善功能和使用体验，收集匿名数据。」 in README (both copies), 指南, FAQ, help, the 常规 notice,
            // SafetyLine and SettingLabel; the old wording is gone
            {
                const string T = "为改善功能和使用体验，收集匿名数据。";
                string d = "";
                string src = UiSrcDir(), root = Path.GetDirectoryName(src);
                string r1 = File.ReadAllText(Path.Combine(root, "README.txt")), r2 = File.ReadAllText(Path.Combine(root, "说明 README.txt"));
                if (r1 != r2) d += "README copies differ; ";
                bool line = false; foreach (string l in r1.Replace("\r", "").Split('\n')) if (l == T) line = true;
                if (!line) d += "README line; ";
                if (GuideText.Text.IndexOf(T, StringComparison.Ordinal) < 0) d += "guide; ";
                if (UsageConfig.Notice != T || UsageConfig.SafetyLine != T || UsageConfig.SettingLabel != T) d += "UsageConfig; ";
                bool faq = false; foreach (FaqText.Entry e in FaqText.Items) if (e.A == T) faq = true;
                if (!faq) d += "FAQ; ";
                string help = File.ReadAllText(Path.Combine(src, "HelpText.cs"));
                if (help.IndexOf("\"" + T + "\"", StringComparison.Ordinal) < 0) d += "help; ";
                foreach (string old in new string[] { "随机编号、版本号、使用时长", "默认发送匿名统计" })
                    foreach (string t in new string[] { r1, GuideText.Text, help, File.ReadAllText(Path.Combine(src, "FaqText.cs")), File.ReadAllText(Path.Combine(src, "Net.Usage.cs")).Replace(UsageConfig.AskText, "") })
                        if (t.IndexOf(old, StringComparison.Ordinal) >= 0) { d += "old text '" + old + "' left; "; break; }
                string gen = File.ReadAllText(Path.Combine(src, "SettingsForm.PageGeneral.cs"));
                if (gen.IndexOf("Check(UsageConfig.SettingLabel", StringComparison.Ordinal) < 0 || gen.IndexOf("AdvOnly(Note(UsageConfig.Notice", StringComparison.Ordinal) < 0) d += "常规 checkbox / notice moved; ";
                Check("X19b-6 privacy text exactly 「" + T + "」 in README x2, 指南, FAQ, help, 常规 notice, SafetyLine, SettingLabel; old wording gone; checkbox where it was", d.Length == 0, d);
            }
        }
    }
}
