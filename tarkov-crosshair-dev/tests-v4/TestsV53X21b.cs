// v5.3 (X21b, Leo 30 Nov 2026): the settings folder 「设置数据 Settings」 (moved from 数据 Data) and the once-only upgrade of an
// older settings.json (backup into 用户旧数据 Old settings, offsets + speeds -> 最新推荐, everything else kept, one notice line).
using System;
using System.Collections.Generic;
using System.IO;

namespace TarkovCrosshair.Tests
{
    static partial class Program
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void V53X21bInit() { V53X21bTests(); }

        static string X21bRoot()
        {
            string scratch = Environment.GetEnvironmentVariable("KIROCREW_SCRATCH");
            if (string.IsNullOrEmpty(scratch)) scratch = Path.GetTempPath();
            string d = Path.Combine(scratch, "x21b-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(d);
            return d;
        }

        /// <summary>An old-version settings text: the frozen v5.2 file with its own keys, look, screen and toggles changed, no AppVersion.</summary>
        static string X21bOldText(out GlobalSettings old)
        {
            GlobalSettings g; string err;
            SettingsIO.TryParse(LeoDefaultV52Json.Text, out g, out err);
            g.Keys.Toggle = 0x75; g.Keys.Jump = 0x43; g.AdsMode = "toggle"; g.Autostart = true; g.OnlyWhenGameFocused = false;
            g.ResGameW = 2560; g.ResGameH = 1440; g.ResFov = 60; g.NetUpdateCheck = false; g.NetStatsConsent = true;
            g.TapThresholdMs = 120; g.WsReversePauseMs = 50;
            foreach (Profile p in g.Profiles)
            {
                p.Color = "#123456"; p.Diameter = 22; p.Shape = "ring"; p.Boost.Diameter = 33;
                p.Dirs[2].OffX = 99; p.LeanQX = -40; p.RecoilMaxPx = 3; p.Jump.TotalMs = 1500; p.CurveAD.DurationMs = 222; p.HandSwitchMs = 10;
                p.DefaultsSlotUsed = 1;
            }
            g.Profiles[0].SaveAsDefault("x");
            g.AppVersion = null;
            old = g;
            return SettingsIO.Serialize(g);
        }

        static void V53X21bTests()
        {
            bool upOld = SettingsIO.UpgradeOnLoad;
            SettingsIO.UpgradeOnLoad = true; // as the app (Program) sets it
            try { V53X21bRun(); } finally { SettingsIO.UpgradeOnLoad = upOld; }
        }

        static void V53X21bRun()
        {
            // X21b-1 folder: 数据 Data -> 设置数据 Settings (files and sub-folders, clash kept as .old-N), empty 数据 Data removed
            {
                string d = "";
                string root = X21bRoot();
                string legacy = Path.Combine(root, SettingsIO.LegacyDataFolderName);
                Directory.CreateDirectory(Path.Combine(legacy, "sub"));
                File.WriteAllText(Path.Combine(legacy, "settings.json"), "S");
                File.WriteAllText(Path.Combine(legacy, "filter-prefs.json"), "F");
                File.WriteAllText(Path.Combine(legacy, "sub", "a.txt"), "A");
                Directory.CreateDirectory(Path.Combine(root, SettingsIO.DataFolderName));
                File.WriteAllText(Path.Combine(root, SettingsIO.DataFolderName, "net-prefs.json"), "NEW");
                File.WriteAllText(Path.Combine(legacy, "net-prefs.json"), "OLD");
                string note;
                string data = SettingsIO.DataDirFor(root, root, out note);
                if (data != Path.Combine(root, "设置数据 Settings")) d += "dir " + data + "; ";
                if (File.ReadAllText(Path.Combine(data, "settings.json")) != "S" || File.ReadAllText(Path.Combine(data, "filter-prefs.json")) != "F"
                    || File.ReadAllText(Path.Combine(data, "sub", "a.txt")) != "A") d += "moved; ";
                if (File.ReadAllText(Path.Combine(data, "net-prefs.json")) != "NEW" || File.ReadAllText(Path.Combine(data, "net-prefs.old-1.json")) != "OLD") d += "clash; ";
                if (Directory.Exists(legacy)) d += "empty 数据 Data kept; ";
                // not empty (a file it cannot move stays): never deleted
                string root2 = X21bRoot(); string leg2 = Path.Combine(root2, SettingsIO.LegacyDataFolderName); Directory.CreateDirectory(leg2);
                File.WriteAllText(Path.Combine(leg2, "x.json"), "X");
                string note2; SettingsIO.DataDirFor(root2, root2, out note2);
                if (!File.Exists(Path.Combine(root2, SettingsIO.DataFolderName, "x.json"))) d += "second; ";
                string note3; SettingsIO.DataDirFor(root, root, out note3);
                if (note3 != null) d += "again note " + note3 + "; ";
                if (Array.IndexOf(SettingsIO.RuntimeFileNames, "crash.log") >= 0) d += "crash.log still a settings file; ";
                Check("X21b-1 settings folder 「设置数据 Settings」: 数据 Data files + sub-folders moved, clash kept as .old-N, empty 数据 Data removed, second start quiet", d.Length == 0, d);
            }
            // X21b-2..5 upgrade
            {
                string d = "";
                string root = X21bRoot();
                string path = Path.Combine(root, "settings.json");
                GlobalSettings old;
                string text = X21bOldText(out old);
                File.WriteAllText(path, text);
                File.WriteAllText(Path.Combine(root, "filter-prefs.json"), "{\"f\":1}");
                File.WriteAllText(Path.Combine(root, "net-prefs.json"), "{\"n\":2}");
                File.WriteAllText(Path.Combine(root, "notes.txt"), "not ours");
                byte[] before = File.ReadAllBytes(path);
                string msg;
                GlobalSettings g = SettingsIO.Load(path, out msg);
                if (msg != SettingsIO.UpgradeNotice) d += "notice 「" + msg + "」; ";
                if (SettingsIO.UpgradeNotice != "已更新到 v5.3：偏移和速度换成新的推荐值，按键等其他设置保留。旧设置在「设置数据 Settings/用户旧数据」里。") d += "notice text; ";
                string od = Path.Combine(root, SettingsIO.OldDataFolderName);
                string[] bk = Directory.Exists(od) ? Directory.GetDirectories(od) : new string[0];
                if (bk.Length != 1) d += "backup folders " + bk.Length + "; ";
                else
                {
                    string b = bk[0], name = Path.GetFileName(b);
                    if (!System.Text.RegularExpressions.Regex.IsMatch(name, @"^v5\.3-preview_\d{8}-\d{4}$")) d += "backup name " + name + "; ";
                    byte[] copy = File.ReadAllBytes(Path.Combine(b, "settings.json"));
                    if (Convert.ToBase64String(copy) != Convert.ToBase64String(before)) d += "backup != old file; ";
                    if (File.ReadAllText(Path.Combine(b, "filter-prefs.json")) != "{\"f\":1}" || File.ReadAllText(Path.Combine(b, "net-prefs.json")) != "{\"n\":2}") d += "prefs not copied; ";
                    if (File.Exists(Path.Combine(b, "notes.txt"))) d += "foreign file copied; ";
                }
                string d2 = "";
                Profile latest = Profile.CreateLeoDefault("x");
                for (int i = 0; i < g.Profiles.Count; i++)
                {
                    Profile p = g.Profiles[i], o = old.Profiles[i];
                    if (p.Name != o.Name) d2 += "name; ";
                    if (p.Dirs[2].OffX != latest.Dirs[2].OffX || p.LeanQX != latest.LeanQX || p.RecoilMaxPx != latest.RecoilMaxPx || p.Jump.TotalMs != latest.Jump.TotalMs
                        || p.CurveAD.DurationMs != latest.CurveAD.DurationMs || p.CurveAD.MoveOn != latest.CurveAD.MoveOn || p.HandSwitchMs != latest.HandSwitchMs
                        || p.LeanCurveOn != latest.LeanCurveOn || p.StandOffsetX != latest.StandOffsetX || p.HandCustom[6].X != latest.HandCustom[6].X) d2 += p.Name + " tuning not replaced; ";
                    if (p.Color != "#123456" || p.Diameter != 22 || p.Shape != "ring" || p.Boost.Diameter != 33) d2 += p.Name + " look lost; ";
                    if (p.DefaultsSlotUsed != 1) d2 += "slot; ";
                }
                if (g.Profiles[0].SavedDefault == null || g.Profiles[0].SavedDefault.Dirs[2].OffX != 99) d2 += "saved snapshot lost; ";
                if (g.Keys.Toggle != 0x75 || g.Keys.Jump != 0x43 || g.AdsMode != "toggle") d2 += "keys lost; ";
                if (!g.Autostart || g.OnlyWhenGameFocused || g.ResGameW != 2560 || g.ResFov != 60 || g.NetUpdateCheck || g.NetStatsConsent != true) d2 += "globals lost; ";
                GlobalSettings def = new GlobalSettings();
                if (g.TapThresholdMs != def.TapThresholdMs || g.WsReversePauseMs != def.WsReversePauseMs) d2 += "short-press globals not reset; ";
                if (g.AppVersion != "v5.3" || g.ActiveProfile != old.ActiveProfile) d2 += "version/active; ";
                Check("X21b-2 upgrade: backup folder 用户旧数据 Old settings\\v5.2-or-earlier_<time> = the old settings.json byte for byte + prefs (not foreign files); one notice line; old v5.3 preview files are named v5.3-preview", d.Length == 0, d);
                Check("X21b-3 upgrade: offsets / curves / speed groups / lean / recoil / jump / 换手 = 最新推荐 in every profile; keys, look, names, slots, snapshot, screen, toggles kept; short-press globals default", d2.Length == 0, d2);
                // X21b-4 runs once: second load = no message, no new backup, values stay
                string d3 = "";
                g.Profiles[0].Dirs[2].OffX = 77; SettingsIO.Save(g, path);
                string msg2; GlobalSettings g2 = SettingsIO.Load(path, out msg2);
                if (msg2 != null) d3 += "message " + msg2 + "; ";
                if (Directory.GetDirectories(od).Length != 1) d3 += "second backup; ";
                if (g2.Profiles[0].Dirs[2].OffX != 77) d3 += "re-migrated; ";
                if (!File.ReadAllText(path).Contains("\"AppVersion\":\"v5.3\"") && !File.ReadAllText(path).Contains("\"AppVersion\": \"v5.3\"")) d3 += "AppVersion not saved; ";
                Check("X21b-4 upgrade runs once (AppVersion v5.3 saved; next start: no notice, no new backup, edits kept)", d3.Length == 0, d3);
            }
            // X21b-5 fresh install untouched; backup failure = nothing changed; 导入旧版设置 not upgraded later
            {
                string d = "";
                string root = X21bRoot(); string path = Path.Combine(root, "settings.json");
                string msg; GlobalSettings f = SettingsIO.Load(path, out msg);
                if (msg != null || Directory.Exists(Path.Combine(root, SettingsIO.OldDataFolderName)) || f.AppVersion != "v5.3") d += "fresh; ";
                string msg2; SettingsIO.Load(path, out msg2);
                if (msg2 != null || Directory.Exists(Path.Combine(root, SettingsIO.OldDataFolderName))) d += "fresh second; ";
                // backup impossible (用户旧数据 Old settings is a file): g untouched, no notice, the file not rewritten
                string r2 = X21bRoot(); string p2 = Path.Combine(r2, "settings.json");
                GlobalSettings old; File.WriteAllText(p2, X21bOldText(out old));
                File.WriteAllText(Path.Combine(r2, SettingsIO.OldDataFolderName), "blocker");
                byte[] b0 = File.ReadAllBytes(p2);
                string m3; GlobalSettings g3 = SettingsIO.Load(p2, out m3);
                if (m3 != null || g3.Profiles[0].Dirs[2].OffX != 99 || !string.IsNullOrEmpty(g3.AppVersion)) d += "backup failure changed settings; ";
                if (Convert.ToBase64String(File.ReadAllBytes(p2)) != Convert.ToBase64String(b0)) d += "file rewritten without backup; ";
                GlobalSettings legacy; string err; SettingsIO.TryParse(LeoDefaultV52Json.Text, out legacy, out err); legacy.AppVersion = null;
                int imp; GlobalSettings merged = SettingsIO.MergeLegacy(GlobalSettings.CreateDefault(), legacy, out imp);
                if (merged.AppVersion != "v5.3") d += "import would be upgraded; ";
                if (GlobalSettings.CurrentAppVersion != "v5.3") d += "version const; ";
                // a real v5.2 file (no v5.3 fields) is named v5.2-or-earlier; UpgradeOnLoad off (tools / tests) = untouched
                string r4 = X21bRoot(); string p4 = Path.Combine(r4, "settings.json"); File.WriteAllText(p4, LeoDefaultV52Json.Text);
                string m4; SettingsIO.Load(p4, out m4);
                string[] b4 = Directory.Exists(Path.Combine(r4, SettingsIO.OldDataFolderName)) ? Directory.GetDirectories(Path.Combine(r4, SettingsIO.OldDataFolderName)) : new string[0];
                if (m4 != SettingsIO.UpgradeNotice || b4.Length != 1 || !Path.GetFileName(b4[0]).StartsWith("v5.2-or-earlier_")) d += "v5.2 file label; ";
                string r5 = X21bRoot(); string p5 = Path.Combine(r5, "settings.json"); File.WriteAllText(p5, LeoDefaultV52Json.Text);
                SettingsIO.UpgradeOnLoad = false;
                string m5; try { SettingsIO.Load(p5, out m5); } finally { SettingsIO.UpgradeOnLoad = true; }
                if (m5 != null || Directory.Exists(Path.Combine(r5, SettingsIO.OldDataFolderName))) d += "UpgradeOnLoad off still upgrades; ";
                if (!File.ReadAllText(Path.Combine(UiSrcDir(), "Program.cs")).Contains("SettingsIO.UpgradeOnLoad = true;")) d += "Program does not turn it on; ";
                Check("X21b-5 fresh install: no upgrade, no backup folder, no notice; backup failure leaves the file and values alone; 导入旧版设置 result is not upgraded later", d.Length == 0, d);
            }
        }
    }
}
