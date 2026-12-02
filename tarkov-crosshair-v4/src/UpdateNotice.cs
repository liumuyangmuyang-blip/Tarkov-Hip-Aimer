// v5.3 (X26, Leo 30 Nov 2026): 更新公告. Pure rules (no WinForms; the tests compile this file). The dialog is UpdateNoticeForm.cs,
// the wiring (once per version, deferred while the game is in front, 「更新公告」 button) is in Program.cs (App).
// Later versions: edit Text (and nothing else); the title follows Program.Version. No network, no input of any kind.
using System;

namespace TarkovCrosshair
{
    internal static class UpdateNoticeLogic
    {
        /// <summary>The announcement of this version. One line per item; edit this for the next version.</summary>
        public const string Text =
            "· 偏移和速度换成新的推荐值，按键等其他设置保留；旧设置在「设置数据 Settings/用户旧数据」里。\n" +
            "· 新增移动加速曲线和侧头加速曲线（慢起慢到），细节在「高级设置」。\n" +
            "· 移动和侧头都有短按和换向：点一下只动一点就回来；都可以在设置里关掉。\n" +
            "· 默认任何时候都显示准星（不只在游戏前台）。\n" +
            "· 设置页打开更快；文件夹更清爽：外面只有准星、指南和设置数据。";

        public const string ButtonText = "知道了";

        public static string Title(string version) { return "更新公告 " + (version ?? ""); }

        /// <summary>Show once per version. settingsExisted = a settings.json was there before this start (an upgrade or a later
        /// start); false = fresh install (the tutorial runs instead, nothing to announce). lastSeen = net-prefs.json noticeSeen;
        /// empty on an upgrade from a version without this feature (then it is shown).</summary>
        public static bool ShouldShow(bool settingsExisted, string lastSeen, string version)
        {
            if (!settingsExisted) return false;
            if (string.IsNullOrEmpty(lastSeen)) return true;
            return NetVersion.Compare(lastSeen, version) < 0;
        }

        /// <summary>Never over the game: only when the game is not in front, or when the user has the settings window open.</summary>
        public static bool CanShowNow(bool gameForeground, bool settingsOpen)
        {
            return settingsOpen || !gameForeground;
        }

        /// <summary>The announcement replaces Settings' one-line upgrade notice (SettingsIO.UpgradeNotice) in the start message:
        /// returns loadMsg without that line, null when nothing else is left.</summary>
        public static string WithoutUpgradeLine(string loadMsg, string upgradeLine)
        {
            if (loadMsg == null || string.IsNullOrEmpty(upgradeLine)) return loadMsg;
            int i = loadMsg.IndexOf(upgradeLine, StringComparison.Ordinal);
            if (i < 0) return loadMsg;
            string rest = (loadMsg.Substring(0, i) + loadMsg.Substring(i + upgradeLine.Length)).Trim('\r', '\n', ' ');
            return rest.Length == 0 ? null : rest;
        }
    }
}
