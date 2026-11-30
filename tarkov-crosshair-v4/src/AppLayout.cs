// v5.3 (X24, Leo 30 Nov 2026): the app folder layout. The top level holds only what a user opens:
//   准星 TarkovHipAimer.exe   the program
//   指南 Guide.txt            the guide (rewritten from GuideText whenever it differs, so it follows the exe on every update)
//   设置数据 Settings          settings.json, filter / net prefs, 用户旧数据 Old settings (SettingsIO.UserDir, X21)
//   其他 Other                 everything else:
//       错误记录 Crash logs     crash.log, crash.old.log, crash-pending.txt
//       准星样式 Crosshairs     the user's uploaded crosshair PNGs
//       LICENSE-*.txt, the old 说明 README.txt of earlier versions
// EnsureLayout (once, early in Main and before the log writer's first line) moves files of older layouts here. It never
// deletes a user file: on a name clash the moved file is kept as <name>.old-N<ext>. It never throws (each step logs and goes on).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace TarkovCrosshair
{
    public static class AppLayout
    {
        public const string OtherFolderName = "其他 Other";
        public const string CrashFolderName = "错误记录 Crash logs";
        public const string GuideFileName = "指南 Guide.txt";
        /// <summary>The guide's name before v5.3 (top level); moved into 其他 Other.</summary>
        public const string OldReadmeName = "说明 README.txt";
        public static readonly string[] LicenseNames = new string[] { "LICENSE-SHADEPILOT.txt", "LICENSE-THIRD-PARTY.txt" };
        /// <summary>Runtime-file folders of earlier versions (v5.0.2-v5.2: 数据 Data) and v5.3 (设置数据 Settings).</summary>
        public static readonly string[] DataFolderNames = new string[] { "数据 Data", "设置数据 Settings" };

        private static readonly object once = new object();
        private static bool done;
        private static string logDirCache;

        /// <summary>The folder of the exe (the top level of the package).</summary>
        public static string Root()
        {
            return (AppDomain.CurrentDomain.BaseDirectory ?? "").TrimEnd('\\', '/');
        }

        public static string OtherDir() { return OtherDirIn(Root()); }
        public static string CrashDir() { return CrashDirIn(Root()); }
        public static string CrosshairDir() { return CrosshairDirIn(Root()); }
        public static string GuidePath() { return GuidePathIn(Root()); }

        public static string OtherDirIn(string root) { return Path.Combine(root ?? "", OtherFolderName); }
        public static string CrashDirIn(string root) { return Path.Combine(OtherDirIn(root), CrashFolderName); }
        public static string CrosshairDirIn(string root) { return Path.Combine(OtherDirIn(root), SettingsIO.CrosshairFolderName); }
        public static string GuidePathIn(string root) { return Path.Combine(root ?? "", GuideFileName); }

        /// <summary>Where crash.log / crash-pending.txt are written: 其他 Other\错误记录 Crash logs (created), or the settings
        /// folder when that cannot be created (read-only folder). Never throws.</summary>
        public static string LogDir()
        {
            string d = logDirCache;
            if (d != null) return d;
            try { d = CrashDir(); Directory.CreateDirectory(d); }
            catch (Exception)
            {
                try { d = SettingsIO.UserDir(); } catch (Exception) { d = Root(); }
            }
            logDirCache = d;
            return d;
        }

        /// <summary>Is 'name' one of our crash files (crash.log, crash.old.log, crash-pending.txt, and their .old / .old-N leftovers)?</summary>
        public static bool IsCrashFile(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            foreach (string b in new string[] { "crash.log", "crash.old.log", "crash-pending.txt" })
            {
                if (n == b || n == b + ".old") return true;
                if (n.StartsWith(b + ".old-", StringComparison.Ordinal) && Digits(n.Substring(b.Length + 5))) return true;
            }
            return false;
        }

        private static bool Digits(string s)
        {
            if (s.Length == 0) return false;
            foreach (char c in s) if (c < '0' || c > '9') return false;
            return true;
        }

        /// <summary>Result of one EnsureLayoutIn run (tests).</summary>
        public sealed class Result
        {
            public int Moved;
            public bool GuideWritten;
            public int Errors;
            public readonly List<string> Lines = new List<string>();
        }

        /// <summary>Once per process: SettingsIO.UserDir() first (X21's settings migration), then EnsureLayoutIn on the exe
        /// folder. Never throws.</summary>
        public static void EnsureLayout()
        {
            lock (once)
            {
                if (done) return;
                done = true;
                try
                {
                    List<string> extra = new List<string>();
                    try { extra.Add(SettingsIO.UserDir()); } catch (Exception) { }
                    try { extra.Add(SettingsIO.TopDir()); } catch (Exception) { }
                    Result r = EnsureLayoutIn(Root(), extra.ToArray(), GuideText.Text);
                    foreach (string l in r.Lines) Program.Log(l);
                }
                catch (Exception ex) { try { Program.Log("layout: " + ex.GetType().Name + ": " + ex.Message); } catch (Exception) { } }
            }
        }

        /// <summary>
        /// The layout for the exe folder 'root'. extraDirs = other folders older versions used (settings folder, the bat-layout
        /// top folder); their crash files, README, licenses and 准星样式 Crosshairs move too. guideText = GuideText.Text
        /// (written to 指南 Guide.txt as UTF-8 with BOM and CRLF, only when the bytes differ; null = no guide). Never throws.
        /// </summary>
        public static Result EnsureLayoutIn(string root, string[] extraDirs, string guideText)
        {
            Result r = new Result();
            try
            {
                root = (root ?? "").TrimEnd('\\', '/');
                List<string> tops = new List<string>();
                AddDir(tops, root);
                if (extraDirs != null) foreach (string e in extraDirs) AddDir(tops, e);
                List<string> dataDirs = new List<string>();
                foreach (string t in tops)
                {
                    AddDir(dataDirs, t);
                    foreach (string n in DataFolderNames) AddDir(dataDirs, Path.Combine(t, n));
                }
                string other = OtherDirIn(root), crash = CrashDirIn(root), xh = CrosshairDirIn(root);

                // 1. crash files -> 其他 Other\错误记录 Crash logs
                foreach (string d in dataDirs)
                {
                    if (SamePath(d, crash) || !Exists(d)) continue;
                    string[] files;
                    try { files = Directory.GetFiles(d); } catch (Exception ex) { Fail(r, "list " + d, ex); continue; }
                    foreach (string f in files)
                        if (IsCrashFile(Path.GetFileName(f))) MoveFile(r, f, crash);
                }

                // 2. old 说明 README.txt and loose licenses -> 其他 Other
                foreach (string t in tops)
                {
                    if (!Exists(t) || SamePath(t, other)) continue;
                    MoveIfThere(r, Path.Combine(t, OldReadmeName), other);
                    foreach (string lic in LicenseNames) MoveIfThere(r, Path.Combine(t, lic), other);
                }

                // 3. 准星样式 Crosshairs (top level, or next to settings.json) -> 其他 Other\准星样式 Crosshairs
                foreach (string d in dataDirs)
                {
                    string src = Path.Combine(d, SettingsIO.CrosshairFolderName);
                    if (SamePath(src, xh) || !Exists(src)) continue;
                    MoveFolder(r, src, xh);
                }

                // 4. 指南 Guide.txt = the guide of this exe
                if (guideText != null) WriteGuide(r, GuidePathIn(root), guideText);
            }
            catch (Exception ex) { Fail(r, "layout", ex); }
            return r;
        }

        /// <summary>The bytes of 指南 Guide.txt for a guide text: UTF-8 BOM, CRLF line ends (the same bytes the package writes).</summary>
        public static byte[] GuideBytes(string text)
        {
            string t = (text ?? "").Replace("\r\n", "\n").Replace("\r", "\n").TrimStart('\uFEFF').Replace("\n", "\r\n");
            byte[] body = new UTF8Encoding(false).GetBytes(t);
            byte[] all = new byte[body.Length + 3];
            all[0] = 0xEF; all[1] = 0xBB; all[2] = 0xBF;
            Buffer.BlockCopy(body, 0, all, 3, body.Length);
            return all;
        }

        private static void WriteGuide(Result r, string path, string text)
        {
            try
            {
                byte[] want = GuideBytes(text);
                if (File.Exists(path))
                {
                    byte[] have = File.ReadAllBytes(path);
                    if (SameBytes(have, want)) return;
                }
                string tmp = path + ".tmp";
                File.WriteAllBytes(tmp, want);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                r.GuideWritten = true;
                r.Lines.Add("layout: wrote " + GuideFileName);
            }
            catch (Exception ex) { Fail(r, "write " + GuideFileName, ex); }
        }

        private static void MoveIfThere(Result r, string file, string dstDir)
        {
            try { if (File.Exists(file)) MoveFile(r, file, dstDir); }
            catch (Exception ex) { Fail(r, "move " + file, ex); }
        }

        /// <summary>Moves one file into dstDir (created); a clash keeps both (the moved one becomes &lt;name&gt;.old-N&lt;ext&gt;).</summary>
        private static void MoveFile(Result r, string src, string dstDir)
        {
            try
            {
                Directory.CreateDirectory(dstDir);
                string dst = FreeName(dstDir, Path.GetFileName(src));
                File.Move(src, dst);
                r.Moved++;
                r.Lines.Add("layout: moved " + src + " -> " + dst);
            }
            catch (Exception ex) { Fail(r, "move " + src, ex); }
        }

        /// <summary>Folder move: the whole folder when the target is missing, else file by file (clash = keep both) and the
        /// emptied source folder removed (only when empty).</summary>
        private static void MoveFolder(Result r, string src, string dst)
        {
            try
            {
                if (!Directory.Exists(dst) && !File.Exists(dst))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    Directory.Move(src, dst);
                    r.Moved++;
                    r.Lines.Add("layout: moved folder " + src + " -> " + dst);
                    return;
                }
                foreach (string f in Directory.GetFiles(src)) MoveFile(r, f, dst);
                foreach (string sub in Directory.GetDirectories(src))
                {
                    string target = Path.Combine(dst, Path.GetFileName(sub));
                    if (Directory.Exists(target) || File.Exists(target)) target = FreeName(dst, Path.GetFileName(sub));
                    try { Directory.Move(sub, target); r.Moved++; r.Lines.Add("layout: moved folder " + sub + " -> " + target); }
                    catch (Exception ex) { Fail(r, "move " + sub, ex); }
                }
                try
                {
                    if (Directory.GetFileSystemEntries(src).Length == 0) Directory.Delete(src, false);
                }
                catch (Exception ex) { Fail(r, "remove empty " + src, ex); }
            }
            catch (Exception ex) { Fail(r, "move folder " + src, ex); }
        }

        /// <summary>dir\name when free, else dir\&lt;stem&gt;.old-N&lt;ext&gt; (N = 1, 2, ...).</summary>
        public static string FreeName(string dir, string name)
        {
            string p = Path.Combine(dir, name);
            if (!File.Exists(p) && !Directory.Exists(p)) return p;
            string ext = Path.GetExtension(name), stem = name.Substring(0, name.Length - ext.Length);
            for (int i = 1; i < 10000; i++)
            {
                p = Path.Combine(dir, stem + ".old-" + i + ext);
                if (!File.Exists(p) && !Directory.Exists(p)) return p;
            }
            return Path.Combine(dir, stem + ".old-" + Guid.NewGuid().ToString("N") + ext);
        }

        private static void Fail(Result r, string what, Exception ex)
        {
            r.Errors++;
            r.Lines.Add("layout: " + what + " failed: " + ex.GetType().Name + ": " + ex.Message);
        }

        private static bool Exists(string d)
        {
            try { return Directory.Exists(d); } catch (Exception) { return false; }
        }

        private static void AddDir(List<string> list, string d)
        {
            if (string.IsNullOrEmpty(d)) return;
            d = d.TrimEnd('\\', '/');
            foreach (string x in list) if (SamePath(x, d)) return;
            list.Add(d);
        }

        private static bool SamePath(string a, string b)
        {
            try
            {
                string x = Path.GetFullPath(a).TrimEnd('\\', '/'), y = Path.GetFullPath(b).TrimEnd('\\', '/');
                return string.Equals(x, y, Path.DirectorySeparatorChar == '\\' ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
            }
            catch (Exception) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        }

        private static bool SameBytes(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}
