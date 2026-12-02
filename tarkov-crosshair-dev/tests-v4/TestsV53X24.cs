// v5.3 (X24, Leo 30 Nov 2026): app folder layout -- top level 准星 TarkovHipAimer.exe, 指南 Guide.txt, 设置数据 Settings;
// everything else in 其他 Other (错误记录 Crash logs, 准星样式 Crosshairs, licenses, the old 说明 README.txt). AppLayout.EnsureLayoutIn
// on a fresh folder, a v5.2-style folder, a second run (idempotent), name clashes (keep both), the guide file (rewritten only
// when it differs), failures (never throws), plus source checks of the callers, the READMEs and package-v53.sh.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace TarkovCrosshair.Tests
{
    static partial class Program
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void V53X24Init() { V53X24Tests(); }

        static string X24Tmp()
        {
            string d = Path.Combine(Environment.GetEnvironmentVariable("KIROCREW_SCRATCH") ?? Path.GetTempPath(), "x24-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(d);
            return d;
        }

        static void X24Put(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
        }

        /// <summary>Every file under dir as "rel=content" (sorted), plus empty folders as "rel/".</summary>
        static string X24Tree(string dir)
        {
            List<string> l = new List<string>();
            foreach (string f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                l.Add(Path.GetRelativePath(dir, f).Replace('\\', '/') + "=" + Convert.ToBase64String(File.ReadAllBytes(f)));
            foreach (string d in Directory.GetDirectories(dir, "*", SearchOption.AllDirectories))
                if (Directory.GetFileSystemEntries(d).Length == 0) l.Add(Path.GetRelativePath(dir, d).Replace('\\', '/') + "/");
            l.Sort(StringComparer.Ordinal);
            return string.Join("\n", l);
        }

        static string X24Top(string dir)
        {
            List<string> l = Directory.GetFileSystemEntries(dir).Select(p => Path.GetFileName(p)).ToList();
            l.Sort(StringComparer.Ordinal);
            return string.Join(" | ", l);
        }

        static void X24Clean(string d) { try { Directory.Delete(d, true); } catch (Exception) { } }

        const string X24Guide = "Tarkov Hip Aimer v5.3\n\n第一行\n第二行\n";

        static void V53X24Tests()
        {
            string other = AppLayout.OtherFolderName, crash = AppLayout.CrashFolderName, xh = SettingsIO.CrosshairFolderName;

            // X24-1 fresh folder: only the guide is written (exact bytes: UTF-8 BOM + CRLF); nothing else appears at the top level
            {
                string root = X24Tmp();
                File.WriteAllText(Path.Combine(root, "准星 TarkovHipAimer.exe"), "exe");
                AppLayout.Result r = AppLayout.EnsureLayoutIn(root, null, X24Guide);
                byte[] g = File.ReadAllBytes(Path.Combine(root, "指南 Guide.txt"));
                byte[] want = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(X24Guide.Replace("\n", "\r\n"))).ToArray();
                string top = X24Top(root);
                bool ok = r.GuideWritten && r.Moved == 0 && r.Errors == 0 && g.SequenceEqual(want) && top == "准星 TarkovHipAimer.exe | 指南 Guide.txt";
                Check("X24-1 fresh folder: 指南 Guide.txt written (UTF-8 BOM, CRLF), nothing moved, no error, top level = exe + guide only",
                    ok, "top [" + top + "] moved " + r.Moved + " errors " + r.Errors);
                X24Clean(root);
            }

            // X24-2 v5.2-style folder -> v5.3 layout (crash files from 数据 Data / 设置数据 Settings / top, README, licenses, crosshairs)
            {
                string root = X24Tmp();
                File.WriteAllText(Path.Combine(root, "准星 TarkovHipAimer.exe"), "exe");
                X24Put(Path.Combine(root, "说明 README.txt"), "old readme");
                X24Put(Path.Combine(root, "LICENSE-THIRD-PARTY.txt"), "lic3");
                X24Put(Path.Combine(root, other, "LICENSE-SHADEPILOT.txt"), "licS");
                X24Put(Path.Combine(root, xh, "my.png"), "png1");
                X24Put(Path.Combine(root, xh, "说明 README.txt"), "xh readme");
                X24Put(Path.Combine(root, "数据 Data", "settings.json"), "{}");
                X24Put(Path.Combine(root, "数据 Data", "filter-prefs.json"), "fp");
                X24Put(Path.Combine(root, "数据 Data", "crash.log"), "log");
                X24Put(Path.Combine(root, "数据 Data", "crash.old.log"), "oldlog");
                X24Put(Path.Combine(root, "数据 Data", "crash-pending.txt"), "pend");
                X24Put(Path.Combine(root, "crash.log.old"), "w19 leftover");
                X24Put(Path.Combine(root, "notes.txt"), "user file");
                string settings = Path.Combine(root, "设置数据 Settings");
                X24Put(Path.Combine(settings, "settings.json"), "{\"a\":1}");
                AppLayout.Result r = AppLayout.EnsureLayoutIn(root, new string[] { settings }, X24Guide);
                string c = Path.Combine(root, other, crash), x = Path.Combine(root, other, xh);
                string d = "";
                Func<string, string> rd = p => File.Exists(p) ? File.ReadAllText(p) : "<missing>";
                if (rd(Path.Combine(c, "crash.log")) != "log" || rd(Path.Combine(c, "crash.old.log")) != "oldlog"
                    || rd(Path.Combine(c, "crash-pending.txt")) != "pend" || rd(Path.Combine(c, "crash.log.old")) != "w19 leftover") d += " crash";
                if (rd(Path.Combine(root, other, "说明 README.txt")) != "old readme") d += " readme";
                if (rd(Path.Combine(root, other, "LICENSE-THIRD-PARTY.txt")) != "lic3" || rd(Path.Combine(root, other, "LICENSE-SHADEPILOT.txt")) != "licS") d += " lic";
                if (rd(Path.Combine(x, "my.png")) != "png1" || rd(Path.Combine(x, "说明 README.txt")) != "xh readme" || Directory.Exists(Path.Combine(root, xh))) d += " xh";
                if (rd(Path.Combine(root, "数据 Data", "settings.json")) != "{}" || rd(Path.Combine(root, "数据 Data", "filter-prefs.json")) != "fp"
                    || rd(Path.Combine(settings, "settings.json")) != "{\"a\":1}") d += " settings-touched";
                if (rd(Path.Combine(root, "notes.txt")) != "user file") d += " user-file";
                if (Directory.GetFiles(Path.Combine(root, "数据 Data")).Any(f => Path.GetFileName(f).StartsWith("crash"))) d += " crash-left";
                string top = X24Top(root);
                if (top != "notes.txt | 其他 Other | 准星 TarkovHipAimer.exe | 指南 Guide.txt | 数据 Data | 设置数据 Settings") d += " top[" + top + "]";
                Check("X24-2 v5.2 folder: crash.log / crash.old.log / crash-pending.txt / leftovers -> 其他 Other\\错误记录 Crash logs; 说明 README.txt, loose licenses, "
                    + "准星样式 Crosshairs -> 其他 Other; settings files and unrelated user files untouched",
                    d.Length == 0 && r.Errors == 0 && r.GuideWritten, d.Length == 0 ? "moved " + r.Moved : d + " errors " + r.Errors + " " + string.Join("; ", r.Lines));

                // X24-3 idempotent: a second run moves nothing, writes nothing, the tree is byte-identical
                string before = X24Tree(root);
                AppLayout.Result r2 = AppLayout.EnsureLayoutIn(root, new string[] { settings }, X24Guide);
                string after = X24Tree(root);
                Check("X24-3 second run: nothing moved, guide not rewritten, no error, tree unchanged",
                    r2.Moved == 0 && !r2.GuideWritten && r2.Errors == 0 && before == after, "moved " + r2.Moved + " guide " + r2.GuideWritten + " errors " + r2.Errors);
                X24Clean(root);
            }

            // X24-4 name clashes: both files kept (<stem>.old-N<ext>), crosshair folders merged, empty source folder removed
            {
                string root = X24Tmp();
                X24Put(Path.Combine(root, "说明 README.txt"), "older readme");
                X24Put(Path.Combine(root, other, "说明 README.txt"), "kept readme");
                X24Put(Path.Combine(root, other, "说明 README.old-1.txt"), "taken");
                X24Put(Path.Combine(root, xh, "a.png"), "old a");
                X24Put(Path.Combine(root, xh, "b.png"), "b");
                X24Put(Path.Combine(root, xh, "sub", "c.png"), "c");
                X24Put(Path.Combine(root, other, xh, "a.png"), "new a");
                X24Put(Path.Combine(root, "数据 Data", "crash.log"), "old log");
                X24Put(Path.Combine(root, other, crash, "crash.log"), "new log");
                AppLayout.Result r = AppLayout.EnsureLayoutIn(root, null, null);
                string o = Path.Combine(root, other), x = Path.Combine(o, xh);
                Func<string, string> rd = p => File.Exists(p) ? File.ReadAllText(p) : "<missing>";
                string d = "";
                if (rd(Path.Combine(o, "说明 README.txt")) != "kept readme" || rd(Path.Combine(o, "说明 README.old-1.txt")) != "taken"
                    || rd(Path.Combine(o, "说明 README.old-2.txt")) != "older readme") d += " readme";
                if (rd(Path.Combine(x, "a.png")) != "new a" || rd(Path.Combine(x, "a.old-1.png")) != "old a" || rd(Path.Combine(x, "b.png")) != "b"
                    || rd(Path.Combine(x, "sub", "c.png")) != "c") d += " xh";
                if (Directory.Exists(Path.Combine(root, xh))) d += " xh-src-left";
                if (rd(Path.Combine(o, crash, "crash.log")) != "new log" || rd(Path.Combine(o, crash, "crash.old-1.log")) != "old log") d += " crash";
                if (File.Exists(Path.Combine(root, "指南 Guide.txt"))) d += " guide(null)";
                Check("X24-4 clashes keep both (说明 README.old-2.txt, a.old-1.png, crash.old-1.log); crosshair folders merged with sub-folders; emptied old folder removed; null guide = no file",
                    d.Length == 0 && r.Errors == 0, d.Length == 0 ? "moved " + r.Moved : d + " " + string.Join("; ", r.Lines));
                X24Clean(root);
            }

            // X24-5 the guide file: kept when the bytes are equal (mtime unchanged), rewritten when the text differs, when it was
            // edited by hand, or when it has other line ends; FreeName / IsCrashFile rules
            {
                string root = X24Tmp();
                string gp = Path.Combine(root, "指南 Guide.txt");
                AppLayout.EnsureLayoutIn(root, null, X24Guide);
                DateTime t0 = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                File.SetLastWriteTimeUtc(gp, t0);
                AppLayout.Result same = AppLayout.EnsureLayoutIn(root, null, X24Guide);
                bool keep = !same.GuideWritten && File.GetLastWriteTimeUtc(gp) == t0;
                AppLayout.Result next = AppLayout.EnsureLayoutIn(root, null, X24Guide + "v5.3.1 新内容\n");
                bool upd = next.GuideWritten && File.ReadAllText(gp).Contains("v5.3.1 新内容");
                File.WriteAllText(gp, "用户改过");
                AppLayout.Result back = AppLayout.EnsureLayoutIn(root, null, X24Guide);
                bool restored = back.GuideWritten && File.ReadAllBytes(gp).SequenceEqual(AppLayout.GuideBytes(X24Guide));
                File.WriteAllText(gp, "\uFEFF" + X24Guide); // LF only
                AppLayout.Result lf = AppLayout.EnsureLayoutIn(root, null, X24Guide);
                bool crlf = lf.GuideWritten && File.ReadAllBytes(gp).SequenceEqual(AppLayout.GuideBytes(X24Guide));
                bool noTmp = !File.Exists(gp + ".tmp");
                bool names = AppLayout.IsCrashFile("crash.log") && AppLayout.IsCrashFile("CRASH.OLD.LOG") && AppLayout.IsCrashFile("crash.log.old-3")
                    && AppLayout.IsCrashFile("crash-pending.txt") && !AppLayout.IsCrashFile("crash.log.bak") && !AppLayout.IsCrashFile("crashes.log")
                    && !AppLayout.IsCrashFile("settings.json") && !AppLayout.IsCrashFile(null) && !AppLayout.IsCrashFile("crash.log.old-x");
                Check("X24-5 指南 Guide.txt: same bytes = untouched (mtime kept); new guide text, a hand edit or LF line ends = rewritten to the exact bytes; no .tmp left; crash-file names",
                    keep && upd && restored && crlf && noTmp && names, "keep " + keep + " upd " + upd + " restored " + restored + " crlf " + crlf + " noTmp " + noTmp + " names " + names);
                X24Clean(root);
            }

            // X24-6 never throws: root is a file, root missing, a FILE named 其他 Other blocks the folder
            {
                string root = X24Tmp();
                string asFile = Path.Combine(root, "afile"); File.WriteAllText(asFile, "x");
                bool threw = false; AppLayout.Result a = null, b = null, c = null, n = null;
                try
                {
                    a = AppLayout.EnsureLayoutIn(asFile, null, X24Guide);
                    b = AppLayout.EnsureLayoutIn(Path.Combine(root, "missing", "deeper"), null, X24Guide);
                    string r3 = Path.Combine(root, "r3"); Directory.CreateDirectory(r3);
                    File.WriteAllText(Path.Combine(r3, other), "blocker");
                    X24Put(Path.Combine(r3, "说明 README.txt"), "readme");
                    c = AppLayout.EnsureLayoutIn(r3, null, X24Guide);
                    bool readmeKept = File.ReadAllText(Path.Combine(r3, "说明 README.txt")) == "readme";
                    bool guideOk = c.GuideWritten && File.Exists(Path.Combine(r3, "指南 Guide.txt"));
                    n = AppLayout.EnsureLayoutIn(null, new string[] { null, "" }, null);
                    Check("X24-6 never throws: root is a file / missing / 其他 Other blocked by a file -> errors logged, the README stays where it was, the guide is still written",
                        a.Errors > 0 && b.Errors > 0 && c.Errors > 0 && readmeKept && guideOk && n != null,
                        "errors " + a.Errors + "/" + b.Errors + "/" + c.Errors + " readmeKept " + readmeKept + " guide " + guideOk + "; " + string.Join("; ", c.Lines));
                }
                catch (Exception ex) { threw = true; Check("X24-6 never throws", false, ex.ToString()); }
                if (threw) { }
                X24Clean(root);
            }

            // X24-7 paths + sources: crash.log / crash-pending in 其他 Other\错误记录 Crash logs, EnsureLayout first in Main and in the
            // log writer, NetHub's crash folder, crosshair folder, READMEs = GuideText = guide bytes of the package
            {
                string d = "";
                string root = AppLayout.Root();
                if (AppLayout.CrashDir() != Path.Combine(root, "其他 Other", "错误记录 Crash logs")) d += " CrashDir";
                if (AppLayout.CrosshairDir() != Path.Combine(root, "其他 Other", "准星样式 Crosshairs")) d += " CrosshairDir";
                if (AppLayout.GuidePath() != Path.Combine(root, "指南 Guide.txt")) d += " GuidePath";
                if (AppLayout.OtherDir() != Path.Combine(root, "其他 Other")) d += " OtherDir";
                string src = UiSrcDir();
                string prog = File.ReadAllText(Path.Combine(src, "Program.cs"));
                int main = prog.IndexOf("private static void Main(", StringComparison.Ordinal);
                int ens = prog.IndexOf("AppLayout.EnsureLayout();", main, StringComparison.Ordinal);
                int prof = prog.IndexOf("SetProfileRoot(", main, StringComparison.Ordinal);
                if (main < 0 || ens < 0 || prof < 0 || ens > prof) d += " Main-order";
                int loop = prog.IndexOf("private static void LogLoop()", StringComparison.Ordinal);
                int loopEns = prog.IndexOf("AppLayout.EnsureLayout()", loop, StringComparison.Ordinal);
                int rot = prog.IndexOf("LogRotation.RotateIfBig(", loop, StringComparison.Ordinal);
                if (loop < 0 || loopEns < 0 || rot < 0 || loopEns > rot || !prog.Contains("Path.Combine(AppLayout.LogDir(), \"crash.log\")")) d += " LogLoop";
                if (prog.Contains("Path.Combine(BaseDir, \"crash.log\")") || !prog.Contains("CrashStore.Save(AppLayout.LogDir(), ex, Version)")) d += " crash-path";
                string hub = File.ReadAllText(Path.Combine(src, "Net.Hub.cs"));
                foreach (string call in new[] { "CrashStore.Load(userDir)", "CrashStore.Delete(userDir)", "CrashStore.ScrubLogFile(userDir" })
                    if (hub.Contains(call)) d += " hub:" + call;
                if (!hub.Contains("AppLayout.LogDir()")) d += " hub-dir";
                string cc = File.ReadAllText(Path.Combine(src, "CustomCrosshair.cs"));
                if (!cc.Contains("return AppLayout.CrosshairDir();")) d += " custom";
                string top = Path.Combine(src, "..");
                byte[] ra = File.ReadAllBytes(Path.Combine(top, "README.txt")), rb = File.ReadAllBytes(Path.Combine(top, "说明 README.txt"));
                string rt = Encoding.UTF8.GetString(ra).TrimStart('\uFEFF').Replace("\r", "");
                if (!ra.SequenceEqual(rb)) d += " readme-differs";
                if (rt != GuideText.Text.Replace("\r", "")) d += " GuideText(gen-guide.py)";
                foreach (string must in new[] { "指南 Guide.txt", "设置数据 Settings", "其他 Other", "错误记录 Crash logs", "准星样式 Crosshairs", "crash.old.log" })
                    if (!rt.Contains(must)) d += " missing「" + must + "」";
                foreach (string bad in new[] { "数据 Data", "说明 README.txt" })
                    if (rt.Contains(bad)) d += " has「" + bad + "」";
                // package-v53.sh writes the guide as BOM + CRLF of the README text: the same bytes AppLayout writes
                byte[] pkgBytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(rt.Replace("\n", "\r\n"))).ToArray();
                if (!pkgBytes.SequenceEqual(AppLayout.GuideBytes(GuideText.Text))) d += " guide-bytes";
                string pkg = "/home/dev/tarkov-crosshair-dev/package-v53.sh";
                if (File.Exists(pkg))
                {
                    string ps = File.ReadAllText(pkg);
                    foreach (string must in new[] { "GUIDE_ZIP = \"指南 Guide.txt\"", "SETTINGS_DIR = \"设置数据 Settings/\"", "ZIP_ROOT + OTHER + XH + XH_README",
                        "sorted([EXE_ZIP, GUIDE_ZIP, SETTINGS_DIR, OTHER])" })
                        if (!ps.Contains(must)) d += " pkg「" + must + "」";
                }
                else d += " no package-v53.sh";
                Check("X24-7 paths (其他 Other\\错误记录 Crash logs, 其他 Other\\准星样式 Crosshairs, 指南 Guide.txt); EnsureLayout first in Main and before the log writer's first line; "
                    + "crash.log / crash-pending / NetHub in the crash folder; crosshair folder; README × 2 = GuideText = package guide bytes; zip layout in package-v53.sh",
                    d.Length == 0, d.Length == 0 ? "ok" : d);
            }
        }
    }
}
