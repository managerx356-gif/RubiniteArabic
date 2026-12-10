// Rubinite Arabic localization - installer / uninstaller (single EXE, .NET Framework 4.8, no admin).
// Touches only: Rubinite_Data\ScriptingAssemblies.json and Rubinite_Data\RuntimeInitializeOnLoads.json
// (one entry appended to each), adds Rubinite_Data\Managed\RubiniteArabicLoader.dll and the RubiniteArabic folder.
// Never touches save data. Command line (for testing): --install|--uninstall|--status [--game "path"] [--quiet]
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RubiniteArabicSetup
{
    static class Core
    {
        public const string Version = "1.0.29";
        const string DllName = "RubiniteArabicLoader.dll";
        const string Entry = "{\"assemblyName\":\"RubiniteArabicLoader\",\"nameSpace\":\"RubiniteArabic\",\"className\":\"Boot\",\"methodName\":\"Init\",\"loadTypes\":1,\"isUnityClass\":false}";
        static readonly string[] Jsons = { "ScriptingAssemblies.json", "RuntimeInitializeOnLoads.json" };
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
        public static readonly string LogFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RubiniteArabic", "logs", "setup.log");

        public static void Log(string m)
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(LogFile)); File.AppendAllText(LogFile, DateTime.Now.ToString("s") + " " + m + Environment.NewLine, Utf8); } catch { }
        }

        // ---------- game folder ----------
        public static bool IsGameDir(string d) =>
            !string.IsNullOrEmpty(d) && File.Exists(Path.Combine(d, "Rubinite.exe")) && Directory.Exists(Path.Combine(d, "Rubinite_Data"));

        public static string FindGame()
        {
            var libs = new List<string>();
            foreach (var (hive, key) in new[] { (Registry.CurrentUser, @"Software\Valve\Steam"), (Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam"), (Registry.LocalMachine, @"SOFTWARE\Valve\Steam") })
            {
                try
                {
                    using (var k = hive.OpenSubKey(key))
                    {
                        var p = (k?.GetValue("SteamPath") ?? k?.GetValue("InstallPath")) as string;
                        if (string.IsNullOrEmpty(p)) continue;
                        p = p.Replace('/', '\\'); libs.Add(p);
                        var vdf = Path.Combine(p, @"steamapps\libraryfolders.vdf");
                        if (File.Exists(vdf))
                            foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                                libs.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
                    }
                }
                catch { }
            }
            libs.Add(@"C:\Program Files (x86)\Steam"); libs.Add(@"C:\Program Files\Steam");
            foreach (var l in libs.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var c = Path.Combine(l, @"steamapps\common\Rubinite");
                if (IsGameDir(c)) return c;
            }
            return null;
        }

        public static bool GameRunning() => Process.GetProcessesByName("Rubinite").Length > 0;

        // ---------- JSON patching (text level, keeps the rest of the file byte-identical) ----------
        static string Read(string p) => Utf8.GetString(File.ReadAllBytes(p));
        static void Write(string p, string s) => File.WriteAllBytes(p, Utf8.GetBytes(s));

        static bool IsPatched(string name, string s) =>
            name.StartsWith("Scripting") ? s.Contains("\"" + DllName + "\"") : s.Contains(Entry);

        static string Patch(string name, string s)
        {
            if (name.StartsWith("Scripting"))
            {
                const string a = "],\"types\":[";
                int i = s.IndexOf(a);
                if (i < 0 || i != s.LastIndexOf(a)) throw new Exception("ScriptingAssemblies.json structure not recognised");
                s = s.Substring(0, i) + ",\"" + DllName + "\"" + s.Substring(i);
                int e = s.LastIndexOf("]}");
                if (e < 0) throw new Exception("ScriptingAssemblies.json end not recognised");
                return s.Insert(e, ",16");
            }
            int j = s.LastIndexOf("]}");
            if (j < 0) throw new Exception("RuntimeInitializeOnLoads.json end not recognised");
            return s.Insert(j, "," + Entry);
        }

        static string Unpatch(string name, string s)
        {
            if (name.StartsWith("Scripting"))
            {
                string tagged = ",\"" + DllName + "\"],\"types\":[";
                if (s.Contains(tagged))
                {
                    // our name is the last assembly, so its type code is the last value in "types"
                    s = s.Replace(tagged, "],\"types\":[");
                    int e = s.LastIndexOf("]}"); int c = s.LastIndexOf(',', e);
                    if (c > 0 && s.Substring(c + 1, e - c - 1).Trim() == "16") s = s.Remove(c, e - c);
                    return s;
                }
                return s.Replace(",\"" + DllName + "\"", ""); // unexpected position: drop the name only
            }
            return s.Replace("," + Entry, "");
        }

        // ---------- status ----------
        public static string Status(string game)
        {
            var data = Path.Combine(game, "Rubinite_Data");
            bool dll = File.Exists(Path.Combine(data, "Managed", DllName));
            bool j1 = IsPatched(Jsons[0], Read(Path.Combine(data, Jsons[0])));
            bool j2 = IsPatched(Jsons[1], Read(Path.Combine(data, Jsons[1])));
            var vf = Path.Combine(game, "RubiniteArabic", "VERSION.txt");
            string ver = File.Exists(vf) ? File.ReadAllText(vf).Trim() : null;
            if (dll && j1 && j2 && ver != null) return "installed " + ver;
            if (!dll && !j1 && !j2 && ver == null) return "not installed";
            return "partial (dll=" + dll + ", scripting=" + j1 + ", runtime=" + j2 + ", version=" + (ver ?? "-") + ")";
        }

        // ---------- install ----------
        public static void Install(string game)
        {
            Log("=== install " + Version + " into " + game);
            if (GameRunning()) throw new UserError("أغلق اللعبة أولًا ثم أعد المحاولة.", "Close the game first.");
            var data = Path.Combine(game, "Rubinite_Data");
            var managed = Path.Combine(data, "Managed");
            var mod = Path.Combine(game, "RubiniteArabic");
            var backup = Path.Combine(mod, "backup");

            // read + validate everything before writing anything
            var orig = new Dictionary<string, string>(); var patched = new Dictionary<string, string>();
            foreach (var n in Jsons)
            {
                var s = Read(Path.Combine(data, n));
                orig[n] = s;
                patched[n] = IsPatched(n, s) ? null : Patch(n, s);
            }

            Directory.CreateDirectory(backup);
            foreach (var n in Jsons)
                if (patched[n] != null) { Write(Path.Combine(backup, n + ".orig"), orig[n]); Log("backed up " + n); }

            var written = new List<string>();
            try
            {
                using (var z = new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip")))
                {
                    foreach (var e in z.Entries)
                    {
                        if (string.IsNullOrEmpty(e.Name)) continue;
                        string dest = e.FullName.StartsWith("Managed/") ? Path.Combine(managed, e.Name) : Path.Combine(mod, e.FullName.Substring("RubiniteArabic/".Length).Replace('/', '\\'));
                        Directory.CreateDirectory(Path.GetDirectoryName(dest));
                        e.ExtractToFile(dest, true); written.Add(dest);
                    }
                }
                foreach (var n in Jsons)
                    if (patched[n] != null) { Write(Path.Combine(data, n), patched[n]); Log("patched " + n); }
                File.WriteAllText(Path.Combine(mod, "installed.json"), "{\"version\":\"" + Version + "\",\"installed\":\"" + DateTime.Now.ToString("s") + "\"}", Utf8);
            }
            catch (Exception ex)
            {
                Log("install failed, rolling back: " + ex);
                foreach (var n in Jsons) try { Write(Path.Combine(data, n), orig[n]); } catch { }
                try { File.Delete(Path.Combine(managed, DllName)); } catch { }
                throw new UserError("فشل التثبيت وتمت إعادة ملفات اللعبة كما كانت.", ex.Message);
            }
            Log("install OK: " + Status(game));
        }

        // ---------- uninstall ----------
        public static void Uninstall(string game)
        {
            Log("=== uninstall from " + game);
            if (GameRunning()) throw new UserError("أغلق اللعبة أولًا ثم أعد المحاولة.", "Close the game first.");
            var data = Path.Combine(game, "Rubinite_Data");
            var mod = Path.Combine(game, "RubiniteArabic");
            foreach (var n in Jsons)
            {
                var f = Path.Combine(data, n); var s = Read(f);
                if (!IsPatched(n, s)) { Log(n + " already clean"); continue; }
                var b = Path.Combine(mod, "backup", n + ".orig");
                if (File.Exists(b) && Patch(n, Read(b)) == s) { File.Copy(b, f, true); Log("restored " + n + " from backup"); }
                else { Write(f, Unpatch(n, s)); Log("removed our entry from " + n); }
            }
            var dll = Path.Combine(data, "Managed", DllName);
            if (File.Exists(dll)) File.Delete(dll);
            if (Directory.Exists(mod)) Directory.Delete(mod, true);
            Log("uninstall OK: " + Status(game));
        }
    }

    class UserError : Exception
    {
        public readonly string Arabic;
        public UserError(string ar, string en) : base(en) { Arabic = ar; }
    }

    class MainForm : Form
    {
        readonly TextBox path = new TextBox();
        readonly Label status = new Label();
        readonly Button install = new Button(), uninstall = new Button(), browse = new Button();

        public MainForm()
        {
            Text = "تعريب Rubinite " + Core.Version;
            RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
            Font = new Font("Segoe UI", 10f);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(560, 270);
            BackColor = Color.FromArgb(28, 24, 30); ForeColor = Color.White;

            var title = new Label { Text = "تعريب لعبة Rubinite", Font = new Font("Segoe UI", 16f, FontStyle.Bold), AutoSize = true, Location = new Point(20, 16) };
            var sub = new Label { Text = "تعريب غير رسمي من LojiEXE · لا يلمس ملفات الحفظ", ForeColor = Color.Silver, AutoSize = true, Location = new Point(22, 54) };
            var pl = new Label { Text = "مجلد اللعبة:", AutoSize = true, Location = new Point(20, 92) };
            path.Location = new Point(20, 116); path.Width = 420; path.RightToLeft = RightToLeft.No;
            path.BackColor = Color.FromArgb(45, 40, 48); path.ForeColor = Color.White; path.BorderStyle = BorderStyle.FixedSingle;
            browse.Text = "استعراض…"; browse.Location = new Point(450, 114); browse.Size = new Size(90, 30);
            status.Location = new Point(20, 156); status.Size = new Size(520, 46);
            install.Text = "تثبيت التعريب"; install.Location = new Point(20, 212); install.Size = new Size(250, 42);
            uninstall.Text = "إزالة التعريب"; uninstall.Location = new Point(290, 212); uninstall.Size = new Size(250, 42);
            foreach (var b in new[] { install, uninstall, browse }) { b.FlatStyle = FlatStyle.Flat; b.BackColor = Color.FromArgb(60, 52, 66); b.FlatAppearance.BorderColor = Color.FromArgb(150, 40, 60); }
            install.BackColor = Color.FromArgb(150, 30, 50); install.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            Controls.AddRange(new Control[] { title, sub, pl, path, browse, status, install, uninstall });

            browse.Click += (s, e) =>
            {
                using (var d = new FolderBrowserDialog { Description = "اختر مجلد اللعبة (الذي فيه Rubinite.exe)" })
                    if (d.ShowDialog(this) == DialogResult.OK) { path.Text = d.SelectedPath; Refresh2(); }
            };
            path.TextChanged += (s, e) => Refresh2();
            install.Click += (s, e) => Run(true);
            uninstall.Click += (s, e) => Run(false);
            path.Text = Core.FindGame() ?? "";
            Refresh2();
        }

        void Refresh2()
        {
            var g = path.Text.Trim();
            if (!Core.IsGameDir(g)) { status.Text = "ما لقيت اللعبة هنا. اضغط «استعراض» واختر المجلد اللي فيه Rubinite.exe"; status.ForeColor = Color.Orange; install.Enabled = uninstall.Enabled = false; return; }
            string st; try { st = Core.Status(g); } catch (Exception ex) { st = "error: " + ex.Message; }
            install.Enabled = true;
            if (st.StartsWith("installed")) { status.Text = "التعريب مثبّت (" + st.Substring(10) + "). تقدر تعيد التثبيت للتحديث أو تزيله."; status.ForeColor = Color.LightGreen; uninstall.Enabled = true; }
            else if (st == "not installed") { status.Text = "التعريب غير مثبّت."; status.ForeColor = Color.White; uninstall.Enabled = false; }
            else { status.Text = "التعريب مثبّت بشكل ناقص. اضغط «تثبيت» لإصلاحه أو «إزالة» لحذفه."; status.ForeColor = Color.Orange; uninstall.Enabled = true; }
        }

        void Run(bool doInstall)
        {
            var g = path.Text.Trim();
            try
            {
                Cursor = Cursors.WaitCursor;
                if (doInstall) Core.Install(g); else Core.Uninstall(g);
                Cursor = Cursors.Default; Refresh2();
                Msg(doInstall
                    ? "تم تثبيت التعريب بنجاح.\n\nشغّل اللعبة → الإعدادات → اللغة، واضغط زر اللغة حتى تظهر «العربية»."
                    : "تمت إزالة التعريب ورجعت ملفات اللعبة كما كانت.\nملفات الحفظ ما تأثرت.", MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Cursor = Cursors.Default; Refresh2();
                Core.Log("ERROR " + ex);
                var ar = (ex as UserError)?.Arabic ?? "صار خطأ.";
                Msg(ar + "\n\n" + ex.Message + "\n\nالسجل: " + Core.LogFile, MessageBoxIcon.Error);
            }
        }

        void Msg(string t, MessageBoxIcon icon) =>
            MessageBox.Show(this, t, Text, MessageBoxButtons.OK, icon, MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
    }

    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length > 0)
            {
                string game = null; string act = null;
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--game" && i + 1 < args.Length) game = args[++i];
                    else if (args[i] == "--install" || args[i] == "--uninstall" || args[i] == "--status") act = args[i];
                }
                game = game ?? Core.FindGame();
                var outp = Path.Combine(Path.GetTempPath(), "RubiniteArabicSetup.out.txt");
                try
                {
                    if (!Core.IsGameDir(game)) throw new Exception("game not found: " + game);
                    if (act == "--install") Core.Install(game);
                    else if (act == "--uninstall") Core.Uninstall(game);
                    File.WriteAllText(outp, "OK " + Core.Status(game));
                    return 0;
                }
                catch (Exception ex) { File.WriteAllText(outp, "FAIL " + ex.Message); Core.Log("ERROR " + ex); return 1; }
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }
    }
}
