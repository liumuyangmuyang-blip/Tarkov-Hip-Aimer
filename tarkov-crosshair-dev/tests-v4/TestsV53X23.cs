// v5.3 (X23, Leo 30 Nov 2026): settings page open speed (log: v4-requests/V53-X23.md) + the X24 folder layout in the page files:
// 指南 「打开说明文件」 opens AppLayout.GuidePath(), 反馈 log-folder button opens AppLayout.LogDir(), 常规 GPU-log tip names
// 「其他 Other/错误记录 Crash logs」. Source checks (the page files are WinForms and not compiled into this test project).
using System;
using System.IO;

namespace TarkovCrosshair.Tests
{
    static partial class Program
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void V53X23Init() { V53X23Tests(); }

        static string X23Src(string name) { return File.ReadAllText(Path.Combine(UiSrcDir(), name)); }

        static void V53X23Tests()
        {
            // X23-1 指南: the guide file is AppLayout.GuidePath() (no old 说明 README.txt lookup next to the exe)
            {
                string s = X23Src("SettingsForm.PageGuide.cs");
                int a = s.IndexOf("private void OpenGuideFile()", StringComparison.Ordinal);
                string body = a < 0 ? "" : s.Substring(a, Math.Min(1400, s.Length - a));
                string d = "";
                if (a < 0) d += "OpenGuideFile missing; ";
                if (body.IndexOf("AppLayout.GuidePath()", StringComparison.Ordinal) < 0) d += "no AppLayout.GuidePath(); ";
                if (body.IndexOf("SettingsIO.TopDir()", StringComparison.Ordinal) >= 0 || body.IndexOf("\"README.txt\"", StringComparison.Ordinal) >= 0) d += "old README lookup still there; ";
                if (s.IndexOf("「\" + GuideFileName + \"」", StringComparison.Ordinal) >= 0) d += "a text still names the old 说明 README.txt; ";
                Check("X23-1 指南 「打开说明文件」 opens AppLayout.GuidePath() and names " + AppLayout.GuideFileName, d.Length == 0, d);
            }
            // X23-2 反馈: 「打开 crash.log 文件夹」 opens AppLayout.LogDir() (其他 Other/错误记录 Crash logs)
            {
                string s = X23Src("SettingsForm.PageFeedback.cs");
                int a = s.IndexOf("private void OpenLogFolder()", StringComparison.Ordinal);
                string body = a < 0 ? "" : s.Substring(a, Math.Min(1200, s.Length - a));
                string d = "";
                if (body.IndexOf("AppLayout.LogDir()", StringComparison.Ordinal) < 0) d += "no AppLayout.LogDir(); ";
                if (body.IndexOf("Program.BaseDir", StringComparison.Ordinal) >= 0) d += "still opens Program.BaseDir; ";
                if (s.IndexOf("设置文件夹", StringComparison.Ordinal) >= 0) d += "a text still says 设置文件夹; ";
                Check("X23-2 反馈 log-folder button opens AppLayout.LogDir() (" + AppLayout.OtherFolderName + "/" + AppLayout.CrashFolderName + ")", d.Length == 0, d);
            }
            // X23-3 常规: the GPU memory log tip / note say where crash.log is now
            {
                string s = X23Src("SettingsForm.PageGeneral.cs");
                string want = "「" + AppLayout.OtherFolderName + "/" + AppLayout.CrashFolderName + "」里的 crash.log";
                string d = "";
                if (s.IndexOf("Data/crash.log", StringComparison.Ordinal) >= 0) d += "Data/crash.log still there; ";
                int n = 0;
                for (int i = s.IndexOf(want, StringComparison.Ordinal); i >= 0; i = s.IndexOf(want, i + 1, StringComparison.Ordinal)) n++;
                if (n != 2) d += "want text found " + n + " times (tip + note = 2); ";
                Check("X23-3 常规 GPU-log tip + note: crash.log is in " + want, d.Length == 0, d);
            }
        }
    }
}
