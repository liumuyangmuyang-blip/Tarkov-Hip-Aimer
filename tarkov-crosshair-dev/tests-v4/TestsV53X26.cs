// v5.3 (X26, Leo 30 Nov 2026): 更新公告 (log: v4-requests/V53-X26.md). Pure rules from UpdateNotice.cs + NetPrefs.noticeSeen,
// source checks for the WinForms wiring (Program.cs, SettingsForm.PageGeneral.cs, UpdateNoticeForm.cs are not compiled here).
using System;
using System.IO;

namespace TarkovCrosshair.Tests
{
    static partial class Program
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void V53X26Init() { V53X26Tests(); }

        static string X26Src(string name) { return File.ReadAllText(Path.Combine(UiSrcDir(), name)); }

        static string X26Body(string s, string head, int len)
        {
            int a = s.IndexOf(head, StringComparison.Ordinal);
            return a < 0 ? "" : s.Substring(a, Math.Min(len, s.Length - a));
        }

        static void V53X26Tests()
        {
            string v = GlobalSettings.CurrentAppVersion;
            string prog = X26Src("Program.cs");
            // X26-1 once per version
            {
                string d = "";
                if (!UpdateNoticeLogic.ShouldShow(true, "", v)) d += "upgrade (no noticeSeen) not shown; ";
                if (!UpdateNoticeLogic.ShouldShow(true, "v5.2", v)) d += "older seen not shown; ";
                if (UpdateNoticeLogic.ShouldShow(true, v, v)) d += "same version shown again; ";
                if (UpdateNoticeLogic.ShouldShow(true, "v9.9", v)) d += "newer seen shown; ";
                string t = X26Body(prog, "private void TryShowUpdateNotice()", 1600);
                if (t.IndexOf("noticePending = false;", StringComparison.Ordinal) < 0 || t.IndexOf("MarkNoticeSeen();", StringComparison.Ordinal) < 0) d += "show does not clear pending / mark seen; ";
                Check("X26-1 更新公告 shows once per version (seen < " + v + " or none on an upgrade)", d.Length == 0, d);
            }
            // X26-2 fresh install: nothing shown, marked seen
            {
                string d = "";
                if (UpdateNoticeLogic.ShouldShow(false, "", v)) d += "fresh install shows it; ";
                string i = X26Body(prog, "private void InitUpdateNotice(", 1400);
                if (i.IndexOf("!FirstRun", StringComparison.Ordinal) < 0) d += "no FirstRun check; ";
                if (i.IndexOf("if (!settingsExisted) MarkNoticeSeen();", StringComparison.Ordinal) < 0) d += "fresh install not marked seen; ";
                int ctorInit = prog.IndexOf("InitUpdateNotice(ref loadMsg);", StringComparison.Ordinal);
                int first = prog.IndexOf("FirstRun = !File.Exists(SettingsPath);", StringComparison.Ordinal);
                if (ctorInit < 0 || first < 0 || ctorInit < first) d += "init not after the FirstRun check; ";
                Check("X26-2 fresh install (no settings.json before): no 更新公告, noticeSeen = " + v, d.Length == 0, d);
            }
            // X26-3 never over the game: deferred while it is in front, shown when it is not or the settings window opens
            {
                string d = "";
                if (UpdateNoticeLogic.CanShowNow(true, false)) d += "shows while game in front; ";
                if (!UpdateNoticeLogic.CanShowNow(true, true)) d += "not shown with settings open; ";
                if (!UpdateNoticeLogic.CanShowNow(false, false)) d += "not shown when game not in front; ";
                string t = X26Body(prog, "private void TryShowUpdateNotice()", 1600);
                if (t.IndexOf("GameWindow.IsForeground(Settings.GameWindowTitle)", StringComparison.Ordinal) < 0) d += "no game-focus check; ";
                if (t.IndexOf("noticeTimer.Start()", StringComparison.Ordinal) < 0) d += "no retry timer; ";
                string ss = X26Body(prog, "public void ShowSettings()", 2600);
                if (ss.IndexOf("TryShowUpdateNotice()", StringComparison.Ordinal) < 0) d += "settings window open does not show it; ";
                if (prog.IndexOf("ArmUpdateNotice(); // X26: after the wizard", StringComparison.Ordinal) < 0) d += "not armed after start-up; ";
                Check("X26-3 更新公告 waits while the game is in front (2 s check / settings window opens)", d.Length == 0, d);
            }
            // X26-4 「更新公告」 button reopens it
            {
                string g = X26Src("SettingsForm.PageGeneral.cs");
                string d = "";
                if (g.IndexOf("Btn(\"更新公告\", delegate { app.ShowUpdateNotice(this); })", StringComparison.Ordinal) < 0) d += "no 更新公告 button; ";
                string b = X26Body(prog, "public void ShowUpdateNotice(Form owner)", 500);
                if (b.IndexOf("UpdateNoticeForm.ShowNotice(owner, Program.Version)", StringComparison.Ordinal) < 0) d += "button does not show it; ";
                Check("X26-4 settings 「更新公告」 button reopens the announcement any time", d.Length == 0, d);
            }
            // X26-5 noticeSeen lives in net-prefs.json, not settings.json
            {
                string d = "";
                NetPrefs p = new NetPrefs();
                p.NoticeSeen = v;
                string j = p.Serialize();
                if (j.IndexOf("\"noticeSeen\": \"" + v + "\"", StringComparison.Ordinal) < 0) d += "not serialized; ";
                if (NetPrefs.Parse(j).NoticeSeen != v) d += "round trip; ";
                if (NetPrefs.Parse("{\"autoCheck\": true}").NoticeSeen != "") d += "old file not empty; ";
                if (NetPrefs.Parse(j).AutoCheck != true) d += "other prefs changed; ";
                string dir = Path.Combine(Path.GetTempPath(), "x26-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(dir);
                try
                {
                    string f = NetPrefs.PathIn(dir);
                    if (!p.Save(f) || NetPrefs.Load(f).NoticeSeen != v) d += "file save/load; ";
                }
                finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
                if (X26Src("Settings.cs").IndexOf("NoticeSeen", StringComparison.Ordinal) >= 0) d += "Settings.cs mentions NoticeSeen; ";
                string m = X26Body(prog, "private void MarkNoticeSeen()", 500);
                if (m.IndexOf("noticePrefs.Save(NoticePrefsPath())", StringComparison.Ordinal) < 0) d += "not saved to net-prefs; ";
                if (prog.IndexOf("net.Updates.Prefs : NetPrefs.Load(NoticePrefsPath())", StringComparison.Ordinal) < 0) d += "not the NetHub's prefs instance; ";
                Check("X26-5 last-seen version stored in net-prefs.json (noticeSeen), not settings.json", d.Length == 0, d);
            }
            // X26-6 the announcement replaces Settings' one-line upgrade notice
            {
                string d = "";
                string up = SettingsIO.UpgradeNotice;
                if (UpdateNoticeLogic.WithoutUpgradeLine(up, up) != null) d += "upgrade line alone not removed; ";
                if (UpdateNoticeLogic.WithoutUpgradeLine(up + "\nX", up) != "X") d += "other lines lost; ";
                if (UpdateNoticeLogic.WithoutUpgradeLine("Y", up) != "Y") d += "other message changed; ";
                if (UpdateNoticeLogic.WithoutUpgradeLine(null, up) != null) d += "null; ";
                string i = X26Body(prog, "private void InitUpdateNotice(", 1400);
                if (i.IndexOf("if (noticePending) loadMsg = UpdateNoticeLogic.WithoutUpgradeLine(loadMsg, SettingsIO.UpgradeNotice);", StringComparison.Ordinal) < 0) d += "Program does not drop it; ";
                Check("X26-6 the upgrade one-liner is not shown as well when the 更新公告 shows", d.Length == 0, d);
            }
            // X26-7 text, title, button; no network, no input
            {
                string d = "";
                if (UpdateNoticeLogic.Title(v) != "更新公告 v5.3") d += "title " + UpdateNoticeLogic.Title(v) + "; ";
                if (UpdateNoticeLogic.ButtonText != "知道了") d += "button; ";
                string[] want = { "偏移和速度换成新的推荐值", "移动加速曲线和侧头加速曲线", "移动和侧头都有短按和换向：点一下只动一点就回来；都可以在设置里关掉。", "默认任何时候都显示准星", "设置页打开更快" };
                foreach (string w in want) if (UpdateNoticeLogic.Text.IndexOf(w, StringComparison.Ordinal) < 0) d += "missing " + w + "; ";
                if (UpdateNoticeLogic.Text.IndexOf("「短按和换向」可以关掉", StringComparison.Ordinal) >= 0) d += "old 短按 line; ";
                string src = X26Src("UpdateNotice.cs") + X26Src("UpdateNoticeForm.cs");
                foreach (string bad in new[] { "Http", "WebClient", "Socket", "SendInput", "keybd_event", "mouse_event", "SetWindowsHookEx", "RegisterHotKey" })
                    if (src.IndexOf(bad, StringComparison.Ordinal) >= 0) d += "uses " + bad + "; ";
                string f = X26Src("UpdateNoticeForm.cs");
                if (f.IndexOf("UpdateNoticeLogic.Title(version)", StringComparison.Ordinal) < 0 || f.IndexOf("Theme.Apply(this)", StringComparison.Ordinal) < 0) d += "form title / theme; ";
                Check("X26-7 更新公告 v5.3 text (one const), 「知道了」, themed, no network / input", d.Length == 0, d);
            }
        }
    }
}
