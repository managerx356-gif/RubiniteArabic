using System;
using System.Collections.Generic;
using System.IO;
using I2.Loc;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace RubiniteArabic
{
    // Entry point, registered in RuntimeInitializeOnLoads.json (BeforeSceneLoad).
    public static class Boot
    {
        public const string Version = "1.0.0";
        public static string Dir;
        static bool done;

        public static void Init()
        {
            if (done) return; done = true;
            try
            {
                Dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "RubiniteArabic");
                Log.Open(Dir);
                Log.Info("RubiniteArabic loader " + Version + " starting");
                Tuning.Load(Dir);
                var map = LoadMap(Path.Combine(Dir, "ar_display.json"));
                if (map == null) return;
                int slot = Slots.Claim(map, out string name);
                if (slot < 0) return;
                var go = new GameObject("RubiniteArabicDriver");
                UnityEngine.Object.DontDestroyOnLoad(go);
                go.hideFlags = HideFlags.HideAndDontSave;
                var drv = go.AddComponent<Driver>();
                drv.SetLogoPath(Path.Combine(Dir, "logo_ar.png"));
                drv.SetBold(BoldTerms.Load(Dir, map));
                drv.Setup(name, Path.Combine(Dir, "ArabicFont.ttf"), map.TryGetValue("@@LanguageLabel", out var lbl) ? lbl : name);
#if SELFTEST
                SelfTest.Maybe(drv, Dir, name);
#endif
                Log.Info("Init complete; language slot " + slot + " name='" + name + "'");
            }
            catch (Exception e) { Log.Error("Init failed: " + e); }
        }

        static Dictionary<string, string> LoadMap(string path)
        {
            if (!File.Exists(path)) { Log.Error("Missing " + path); return null; }
            var m = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(path, System.Text.Encoding.UTF8));
            Log.Info("Loaded " + m.Count + " display strings");
            return m;
        }
    }

    // Optional RubiniteArabic/tuning.json: {"glyphScale":1.15,"shortScale":1.1,"boldMaxChars":36}
    static class Tuning
    {
        public static int Sampling = 34;          // atlas rasterisation size only (does not change on-screen size)
        public static float GlyphScale = 1.0f;    // on-screen size of Arabic glyphs relative to the game's own fonts
        public static float ShortScale = 1.0f;    // extra font-size multiplier for short Arabic labels (titles, names, buttons)
        public static float TitleCenterX = -661f;   // x (book units) of the red ribbon centre where page titles are centred
        public static int BoldMaxChars = 0;   // 0 = no bold (default); e.g. 36 = bold for short labels      // short text up to this length uses the bold face
        public static void Load(string dir)
        {
            try
            {
                var p = Path.Combine(dir, "tuning.json");
                if (!File.Exists(p)) return;
                var d = JsonConvert.DeserializeObject<Dictionary<string, double>>(File.ReadAllText(p));
                if (d.TryGetValue("glyphScale", out var g)) GlyphScale = (float)Math.Max(0.6, Math.Min(2.0, g));
                if (d.TryGetValue("sampling", out var a)) Sampling = Math.Max(16, Math.Min(64, (int)a));
                if (d.TryGetValue("shortScale", out var b)) ShortScale = (float)Math.Max(0.6, Math.Min(2.0, b));
                if (d.TryGetValue("boldMaxChars", out var c)) BoldMaxChars = (int)c;
                if (d.TryGetValue("titleCenterX", out var tcx)) TitleCenterX = (float)tcx;
                Log.Info("tuning: glyphScale=" + GlyphScale + " sampling=" + Sampling + " shortScale=" + ShortScale + " boldMaxChars=" + BoldMaxChars);
            }
            catch (Exception e) { Log.Error("tuning.json ignored: " + e.Message); }
        }
    }

    // Term lists from RubiniteArabic/bold_terms.txt: [bold], [semibold], [center]; matched by exact display string.
    public class TermSets { public HashSet<string> Bold = new HashSet<string>(), Semi = new HashSet<string>(), Center = new HashSet<string>(), Flip = new HashSet<string>(), Row = new HashSet<string>(); }
    static class BoldTerms
    {
        public static TermSets Load(string dir, Dictionary<string, string> map)
        {
            var ts = new TermSets();
            try
            {
                var p = Path.Combine(dir, "bold_terms.txt");
                if (!File.Exists(p)) return ts;
                var cur = ts.Bold;
                foreach (var raw in File.ReadAllLines(p, System.Text.Encoding.UTF8))
                {
                    var l = raw.Trim(); if (l.Length == 0 || l[0] == '#') continue;
                    if (l[0] == '[') { var n = l.ToLowerInvariant(); cur = n == "[semibold]" ? ts.Semi : n == "[center]" ? ts.Center : n == "[pairflip]" ? ts.Flip : n == "[rowflip]" ? ts.Row : ts.Bold; continue; }
                    if (l.Contains("*"))
                    {
                        int star = l.IndexOf('*'); string pre = l.Substring(0, star), suf = l.Substring(star + 1);
                        foreach (var kv in map) if (kv.Key.StartsWith(pre, StringComparison.Ordinal) && kv.Key.EndsWith(suf, StringComparison.Ordinal)) cur.Add(kv.Value);
                    }
                    else if (map.TryGetValue(l, out var v)) cur.Add(v);
                }
                Log.Info("term lists: bold=" + ts.Bold.Count + " semibold=" + ts.Semi.Count + " center=" + ts.Center.Count + " pairflip=" + ts.Flip.Count + " rowflip=" + ts.Row.Count);
            }
            catch (Exception e) { Log.Error("bold_terms.txt: " + e.Message); }
            return ts;
        }
    }

    static class Log
    {
        static string file;
        public static void Open(string dir)
        {
            try { Directory.CreateDirectory(dir); file = Path.Combine(dir, "RubiniteArabic.log"); 
                  if (File.Exists(file) && new FileInfo(file).Length > 200000) File.Delete(file); } catch { }
        }
        static void W(string lvl, string s)
        {
            try { if (file != null) File.AppendAllText(file, DateTime.Now.ToString("s") + " [" + lvl + "] " + s + "\n"); } catch { }
            if (lvl == "ERROR") Debug.LogError("[RubiniteArabic] " + s); else Debug.Log("[RubiniteArabic] " + s);
        }
        public static void Info(string s) { W("INFO", s); }
        public static void Error(string s) { W("ERROR", s); }
    }

    static class Slots
    {
        const string LangName = "العربية"; // العربية
        const string LangCode = "arx"; // deliberately not an I2 RTL code: RTL is handled by Driver, not I2
        // Adds Arabic as a NEW (13th) language. Never reuses an existing language column.
        public static int Claim(Dictionary<string, string> map, out string name)
        {
            name = LangName;
            LocalizationManager.UpdateSources();
            int claimed = -1;
            Log.Info("I2 sources: " + LocalizationManager.Sources.Count);
            foreach (var src in LocalizationManager.Sources)
            {
                int slot = src.mLanguages.FindIndex(l => l.Code == LangCode);
                if (slot < 0)
                {
                    if (src.mLanguages.Count < 3 || src.mLanguages.FindIndex(l => l.Code == "en-US") < 0) { Log.Error("Unexpected language table; skipping source"); continue; }
                    src.mLanguages.Add(new LanguageData { Name = LangName, Code = LangCode, Flags = 0 });
                    slot = src.mLanguages.Count - 1;
                }
                int en = src.mLanguages.FindIndex(l => l.Code == "en-US");
                int filled = 0, fallback = 0;
                foreach (var t in src.mTerms)
                {
                    if (t.Languages.Length <= slot) { var a = t.Languages; Array.Resize(ref a, slot + 1); t.Languages = a; }
                    if (t.Flags != null && t.Flags.Length <= slot) { var f = t.Flags; Array.Resize(ref f, slot + 1); t.Flags = f; }
                    if (map.TryGetValue(t.Term, out var v) && !string.IsNullOrEmpty(v)) { t.Languages[slot] = v; filled++; }
                    else if (string.IsNullOrEmpty(t.Languages[slot]) && en < t.Languages.Length) { t.Languages[slot] = t.Languages[en]; fallback++; }
                }
                Log.Info("Arabic added at column " + slot + ": " + filled + " Arabic terms, " + fallback + " English fallbacks, " + src.mTerms.Count + " terms total");
                claimed = slot;
            }
            return claimed;
        }
    }

    public class Driver : MonoBehaviour
    {
        string langName, fontPath, labelText;
        TMP_FontAsset font;
        bool active, prevActive;
        float nextPoll, nextSelectorCheck;
        readonly Dictionary<int, TMP_Text> flipped = new Dictionary<int, TMP_Text>();
        readonly Dictionary<int, TextAlignmentOptions> origAlign = new Dictionary<int, TextAlignmentOptions>();
        readonly Dictionary<int, bool> isAnimated = new Dictionary<int, bool>();
        Type animType; bool animResolved;
        public static double WorstSweepMs;
        readonly Dictionary<int, FontStyles> origStyle = new Dictionary<int, FontStyles>();
        readonly Dictionary<int, float> origSize = new Dictionary<int, float>();
        readonly Dictionary<int, bool> mirrored = new Dictionary<int, bool>();
        readonly List<TMP_Text> pendingRefresh = new List<TMP_Text>();

        public void Setup(string name, string path, string label) { langName = name; fontPath = path; labelText = label; try { BuildFont(); } catch (Exception e) { Log.Error("Font: " + e); } }

        void BuildFont()
        {
            if (!File.Exists(fontPath)) { Log.Error("Missing font " + fontPath); return; }
            font = TMP_FontAsset.CreateFontAsset(fontPath, 0, Tuning.Sampling, 6, GlyphRenderMode.SDFAA, 1024, 1024);
            if (font == null) { Log.Error("CreateFontAsset returned null"); return; }
            font.name = "RubiniteArabic Handjet";
            { var fi = font.faceInfo; fi.scale = Tuning.GlyphScale; font.faceInfo = fi; }
            font.isMultiAtlasTexturesEnabled = true;
            var list = TMP_Settings.fallbackFontAssets;
            if (list != null && !list.Contains(font)) list.Add(font);
            // Real bold face for short, important text (FontStyles.Bold resolves through the weight table)
            try
            {
                string boldPath = Path.Combine(Path.GetDirectoryName(fontPath), "ArabicFontBold.ttf");
                if (File.Exists(boldPath))
                {
                    var bold = TMP_FontAsset.CreateFontAsset(boldPath, 0, Tuning.Sampling, 6, GlyphRenderMode.SDFAA, 1024, 1024);
                    if (bold != null)
                    {
                        bold.name = "RubiniteArabic Handjet Bold"; bold.isMultiAtlasTexturesEnabled = true;
                        { var fb = bold.faceInfo; fb.scale = Tuning.GlyphScale; bold.faceInfo = fb; }
                        font.fontWeightTable[7].regularTypeface = bold;
                        font.fontWeightTable[8].regularTypeface = bold;
                        Log.Info("Arabic bold face ready");
                        string semiPath = Path.Combine(Path.GetDirectoryName(fontPath), "ArabicFontSemi.ttf");
                        if (File.Exists(semiPath))
                        {
                            var semi = TMP_FontAsset.CreateFontAsset(semiPath, 0, Tuning.Sampling, 6, GlyphRenderMode.SDFAA, 1024, 1024);
                            if (semi != null) { semi.name = "RubiniteArabic Handjet Semi"; semi.isMultiAtlasTexturesEnabled = true; font.fontWeightTable[6].regularTypeface = semi; Log.Info("Arabic semibold face ready"); }
                        }
                    }
                }
            }
            catch (Exception e) { Log.Error("Bold face: " + e); }
            Log.Info("Arabic font ready: " + font.name);
        }

        void OnEnable() { SceneManager.sceneLoaded += OnScene; TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged); }
        void OnDisable() { SceneManager.sceneLoaded -= OnScene; TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged); }
        void OnScene(Scene s, LoadSceneMode m) { SafeExtend(); if (active) { Sweep(); SwapLogos(true); } }

        void SafeExtend() { try { ExtendLanguageSelectors(); } catch (Exception e) { Log.Error("Selector: " + e); } }

        float nextLogoCheck, nextStat = 60f; int statN; double statSum, statMax, statSweepMax;
        void Update()
        {
            // Texts whose direction flag changed while TMP was already generating their mesh must be rebuilt next frame.
            if (pendingRefresh.Count > 0)
            {
                foreach (var pt in pendingRefresh) if (pt != null) { pt.havePropertiesChanged = true; pt.SetAllDirty(); }
                pendingRefresh.Clear();
            }
            float now = Time.unscaledTime;
            if (now >= nextSelectorCheck) { nextSelectorCheck = now + 2f; SafeExtend(); }
            if (now < nextPoll) return;
            nextPoll = now + 0.25f;
            active = LocalizationManager.CurrentLanguage == langName;
            if (active != prevActive) { prevActive = active; Log.Info("Language active: " + active); if (!active) RestoreAll(); }
            if (active)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                Sweep();
                double ms1 = sw.Elapsed.TotalMilliseconds;
                // the logo only lives in menu screens: scanning every Image is cheap enough every 2 s, SpriteRenderers only on scene load
                if (now >= nextLogoCheck) { nextLogoCheck = now + 2f; SwapLogos(true, false); }
                double ms = sw.Elapsed.TotalMilliseconds;
                statN++; statSum += ms; if (ms > statMax) statMax = ms; if (ms1 > statSweepMax) statSweepMax = ms1;
                if (now >= nextStat) { if (statN > 0) Log.Info("perf: periodic work avg " + (statSum / statN).ToString("F2") + " ms, max " + statMax.ToString("F2") + " ms (sweep max " + statSweepMax.ToString("F2") + " ms) over " + statN + " runs; tracked texts " + flipped.Count); nextStat = now + 60f; statN = 0; statSum = statMax = statSweepMax = 0; }
            }
            else if (logoUsers.Count > 0) SwapLogos(false);
        }

        static Type paperType; static System.Reflection.FieldInfo namesField; static bool paperResolved;

        // GameSettingPaper cycles through languageNames[] (one label object per language). Append an Arabic label.
        void ExtendLanguageSelectors()
        {
            if (!paperResolved)
            {
                paperResolved = true;
                paperType = Type.GetType("GameSettingPaper, Assembly-CSharp");
                namesField = paperType != null ? paperType.GetField("languageNames") : null;
                if (namesField == null) Log.Error("GameSettingPaper.languageNames not found: language button not extended");
            }
            if (namesField == null) return;
            int need = LocalizationManager.GetAllLanguages().Count;
            foreach (var o in Resources.FindObjectsOfTypeAll(paperType))
            {
                var comp = o as Component; if (comp == null || !comp.gameObject.scene.IsValid()) continue;
                var arr = namesField.GetValue(o) as GameObject[];
                if (arr == null || arr.Length == 0 || arr.Length >= need) continue;
                var last = arr[arr.Length - 1]; if (last == null) continue;
                var clone = UnityEngine.Object.Instantiate(last, last.transform.parent, false);
                clone.name = "arx"; clone.SetActive(false);
                var tx = clone.GetComponentInChildren<TMP_Text>(true);
                if (tx != null) { tx.text = labelText; tx.isRightToLeftText = true; }
                var na = new GameObject[arr.Length + 1]; Array.Copy(arr, na, arr.Length); na[arr.Length] = clone;
                namesField.SetValue(o, na);
                Log.Info("Language selector extended: " + arr.Length + " -> " + na.Length);
            }
        }

        // ---- title-screen logo: swap the Latin RUBINITE logo sprite for logo_ar.png while Arabic is active ----
        Sprite arLogo; bool logoTried; string logoPath;
        readonly Dictionary<int, Sprite> origLogo = new Dictionary<int, Sprite>();
        readonly Dictionary<int, UnityEngine.Object> logoUsers = new Dictionary<int, UnityEngine.Object>();
        public void SetLogoPath(string p) { logoPath = p; }
        TermSets sets = new TermSets();
        public void SetBold(TermSets t) { sets = t ?? new TermSets(); }
        readonly Dictionary<int, FontWeight> origWeight = new Dictionary<int, FontWeight>();
        readonly Dictionary<int, float> origSpacing = new Dictionary<int, float>();
        readonly Dictionary<int, Vector2> origPivot = new Dictionary<int, Vector2>();
        readonly Dictionary<int, Vector3> origPos = new Dictionary<int, Vector3>();
        readonly Dictionary<int, TextAlignmentOptions> origAlignCenter = new Dictionary<int, TextAlignmentOptions>();

        Sprite LoadLogo(Sprite like)
        {
            if (arLogo != null || logoTried) return arLogo;
            logoTried = true;
            try
            {
                if (logoPath == null || !File.Exists(logoPath)) return null;
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(logoPath), true)) { Log.Error("logo_ar.png could not be decoded"); return null; }
                tex.filterMode = FilterMode.Bilinear; tex.wrapMode = TextureWrapMode.Clamp;
                if (tex.width == like.texture.width && tex.height == like.texture.height)
                {
                    // same atlas layout as the original: identical rect/pivot/scale, so the game's flare mask lines up
                    var pv = new Vector2(like.pivot.x / like.rect.width, like.pivot.y / like.rect.height);
                    arLogo = Sprite.Create(tex, like.rect, pv, like.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                }
                else
                {
                    float ppu = like.pixelsPerUnit * (tex.width / like.rect.width);
                    arLogo = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
                }
                arLogo.name = "LOGO_ar";
                Log.Info("Arabic logo loaded " + tex.width + "x" + tex.height);
            }
            catch (Exception e) { Log.Error("logo: " + e); }
            return arLogo;
        }

        void SwapLogos(bool toArabic) { SwapLogos(toArabic, true); }
        void SwapLogos(bool toArabic, bool sprites)
        {
            try
            {
                if (toArabic)
                {
                    foreach (var img in Resources.FindObjectsOfTypeAll<UnityEngine.UI.Image>())
                    {
                        if (img == null || !img.gameObject.scene.IsValid() || img.sprite == null || img.sprite.name != "LOGO_v2_0") continue;
                        var ar = LoadLogo(img.sprite); if (ar == null) return;
                        int id = img.GetInstanceID(); if (!origLogo.ContainsKey(id)) Log.Info("logo swapped on Image '" + img.name + "'"); origLogo[id] = img.sprite; logoUsers[id] = img; img.sprite = ar;
                    }
                    if (sprites) foreach (var sr in Resources.FindObjectsOfTypeAll<SpriteRenderer>())
                    {
                        if (sr == null || !sr.gameObject.scene.IsValid() || sr.sprite == null || sr.sprite.name != "LOGO_v2_0") continue;
                        var ar = LoadLogo(sr.sprite); if (ar == null) return;
                        int id = sr.GetInstanceID(); if (!origLogo.ContainsKey(id)) Log.Info("logo swapped on SpriteRenderer '" + sr.name + "'"); origLogo[id] = sr.sprite; logoUsers[id] = sr; sr.sprite = ar;
                    }
                }
                else
                {
                    foreach (var kv in new List<KeyValuePair<int, UnityEngine.Object>>(logoUsers))
                    {
                        var o = kv.Value; if (o == null) continue;
                        var sp = origLogo[kv.Key];
                        var im = o as UnityEngine.UI.Image; if (im != null) im.sprite = sp;
                        var rr = o as SpriteRenderer; if (rr != null) rr.sprite = sp;
                    }
                    logoUsers.Clear(); origLogo.Clear();
                }
            }
            catch (Exception e) { Log.Error("SwapLogos: " + e); }
        }

        static bool HasArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if ((c >= 0x0600 && c <= 0x06FF) || (c >= 0xFB50 && c <= 0xFDFF) || (c >= 0xFE70 && c <= 0xFEFF)) return true;
            return false;
        }

        void OnTextChanged(UnityEngine.Object o) { if (!active) return; var t = o as TMP_Text; if (t != null) Apply(t); }

        struct Sig
        {
            public string Text; public bool Rtl, Wrap, Spacing, Active; public float Size; public int Seen;
            public bool Same(Sig o) { return ReferenceEquals(Text, o.Text) && Rtl == o.Rtl && Wrap == o.Wrap && Spacing == o.Spacing && Active == o.Active && Size == o.Size; }
        }
        readonly Dictionary<int, Sig> sigs = new Dictionary<int, Sig>();
        void Sweep()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            foreach (var t in Resources.FindObjectsOfTypeAll<TMP_Text>())
            {
                if (t == null || !t.gameObject.scene.IsValid()) continue;
                // skip texts whose state has not changed since the last pass (most of them): this was the 10-20 ms hitch
                int sid = t.GetInstanceID();
                var sig = new Sig { Text = t.text, Rtl = t.isRightToLeftText, Wrap = t.enableWordWrapping, Spacing = t.characterSpacing > 0.001f, Active = t.isActiveAndEnabled, Size = t.fontSize };
                // a text is skipped only after its state stayed the same for 3 passes (layout, fitting and moves get time to settle)
                if (sigs.TryGetValue(sid, out var old) && old.Same(sig)) { if (old.Seen >= 3) continue; sig.Seen = old.Seen + 1; }
                Apply(t);
                if (t.isActiveAndEnabled && t.text != null && t.text.Length < 16 && Counter.IsMatch(t.text)) RegisterCounter(t);
                // Apply may have changed the text object; store the state it left behind
                var after = new Sig { Text = t.text, Rtl = t.isRightToLeftText, Wrap = t.enableWordWrapping, Spacing = t.characterSpacing > 0.001f, Active = t.isActiveAndEnabled, Size = t.fontSize };
                after.Seen = (after.Same(sig) && !fitWait.Contains(sid)) ? sig.Seen : 0;
                sigs[sid] = after;
            }
            CollectGotItem();
            double ms = sw.Elapsed.TotalMilliseconds; if (ms > WorstSweepMs) WorstSweepMs = ms;
        }

        bool IsAnimated(TMP_Text t)
        {
            if (!animResolved) { animResolved = true; animType = Type.GetType("Febucci.UI.TextAnimator, Febucci.TextAnimator.Runtime"); }
            if (animType == null) return false;
            int id = t.GetInstanceID();
            if (!isAnimated.TryGetValue(id, out bool b)) { b = t.GetComponent(animType) != null; isAnimated[id] = b; }
            return b;
        }

        const int LongText = 30;      // paragraphs: mirror alignment to the right
        

        void Apply(TMP_Text t)
        {
            // Dialogue boxes (TextAnimator) are pre-flagged so their first line already lays out right-to-left.
            string txt = t.text;
            bool want = HasArabic(txt) || IsAnimated(t);
            int id = t.GetInstanceID();
            bool isFlipped = flipped.ContainsKey(id);
            if (want && !isFlipped)
            {
                t.isRightToLeftText = true;
                flipped[id] = t;
                pendingRefresh.Add(t);
                isFlipped = true;
            }
            else if (!want && isFlipped) { Unflip(id, t); return; }
            if (want && isFlipped && !t.isRightToLeftText)
            {
                t.isRightToLeftText = true; pendingRefresh.Add(t);
                if (!rtlWatch.Contains(t)) rtlWatch.Add(t);
                if (resetLogged.Add(id)) Log.Info("RTL flag was reset by the game on '" + t.name + "' (" + t.GetType().Name + ", parent '" + (t.transform.parent ? t.transform.parent.name : "-") + "'); re-applied");
            }
            if (!isFlipped) return;
            // alignment: only long (wrapping) texts are mirrored; short labels keep the designer's placement
            int len = txt == null ? 0 : txt.Length;
            bool wantMirror = len >= LongText || (txt != null && txt.IndexOf((char)10) >= 0);
            mirrored.TryGetValue(id, out bool isMirrored);
            if (wantMirror != isMirrored)
            {
                if (wantMirror) { var a = t.alignment; var m = MirrorAlign(a); if (m != a) { origAlign[id] = a; t.alignment = m; } }
                else if (origAlign.TryGetValue(id, out var a0)) { t.alignment = a0; origAlign.Remove(id); }
                mirrored[id] = wantMirror;
            }
            // heavier faces only for the listed terms (boss names, main titles, character names); dialogue is never in the lists
            bool wantBold = txt != null && sets.Bold.Contains(txt);
            bool wantSemi = !wantBold && txt != null && sets.Semi.Contains(txt);
            bool isBold = origStyle.ContainsKey(id);
            if (wantBold && !isBold) { origStyle[id] = t.fontStyle; t.fontStyle = t.fontStyle | FontStyles.Bold; pendingRefresh.Add(t); }
            else if (!wantBold && isBold) { t.fontStyle = origStyle[id]; origStyle.Remove(id); pendingRefresh.Add(t); }
            bool isSemi = origWeight.ContainsKey(id);
            if (wantSemi && !isSemi) { origWeight[id] = t.fontWeight; t.fontWeight = FontWeight.SemiBold; pendingRefresh.Add(t); }
            else if (!wantSemi && isSemi) { t.fontWeight = origWeight[id]; origWeight.Remove(id); pendingRefresh.Add(t); }
            // letter-spacing (used by the game's pixel-font titles) breaks Arabic joins: remove positive spacing on Arabic text
            if (t.characterSpacing > 0.001f && !origSpacing.ContainsKey(id)) { origSpacing[id] = t.characterSpacing; t.characterSpacing = 0f; pendingRefresh.Add(t); }
            // page titles: centre on the red ribbon (font untouched)
            if (txt != null && sets.Center.Contains(txt)) CenterTitle(t, id);
            // "label: value" rows: the value (a number/time) sits to the label's right in the English layout; mirror the pair
            if (txt != null && sets.Flip.Contains(txt)) RegisterPair(t, id);
            if (txt != null && sets.Row.Contains(txt)) ReverseGroup(t.transform, txt);
            if (IsCheckRow(t)) RegisterCheckRow(t, id);
            if (!dayLabels.ContainsKey(id) && IsDayWord(Tags.Replace(txt, "").Trim())) { dayLabels[id] = t; Log.Info("day label registered under '" + (t.transform.parent ? t.transform.parent.name : "-") + "'"); }
            // tutorial/mission lines start with <line-height=0>: a wrapped second line is drawn on top of the first -> keep them on one line (shrunk by FitOnScreen)
            if (t.enableWordWrapping && t.text.StartsWith("<line-height=0>") && t.text.IndexOf((char)10) < 0) { t.enableWordWrapping = false; noWrap.Add(t); pendingRefresh.Add(t); Log.Info("nowrap line-height=0: " + id); }
            if (!t.enableWordWrapping && t.isActiveAndEnabled && !checkRows.ContainsKey(id)) FitOnScreen(t, id);
            if (Tuning.ShortScale != 1.0f && !t.enableAutoSizing)
            {
                bool scaled = origSize.ContainsKey(id);
                if (wantBold && !scaled) { origSize[id] = t.fontSize; t.fontSize = t.fontSize * Tuning.ShortScale; }
                else if (!wantBold && scaled) { t.fontSize = origSize[id]; origSize.Remove(id); }
            }
        }

        static Transform FindAncestor(Transform tr, string name)
        {
            while (tr != null) { if (tr.name == name) return tr; tr = tr.parent; }
            return null;
        }

        static TextAlignmentOptions ToCenter(TextAlignmentOptions a)
        {
            switch (a)
            {
                case TextAlignmentOptions.TopLeft: case TextAlignmentOptions.TopRight: return TextAlignmentOptions.Top;
                case TextAlignmentOptions.Left: case TextAlignmentOptions.Right: return TextAlignmentOptions.Center;
                case TextAlignmentOptions.BottomLeft: case TextAlignmentOptions.BottomRight: return TextAlignmentOptions.Bottom;
                case TextAlignmentOptions.BaselineLeft: case TextAlignmentOptions.BaselineRight: return TextAlignmentOptions.Baseline;
                case TextAlignmentOptions.MidlineLeft: case TextAlignmentOptions.MidlineRight: return TextAlignmentOptions.Midline;
                case TextAlignmentOptions.CaplineLeft: case TextAlignmentOptions.CaplineRight: return TextAlignmentOptions.Capline;
                default: return a;
            }
        }

        void CenterTitle(TMP_Text t, int id)
        {
            var book = FindAncestor(t.transform, "MainBook"); if (book == null) return;
            var rt = t.rectTransform;
            if (!origPivot.ContainsKey(id)) { origPivot[id] = rt.pivot; origPos[id] = rt.position; origAlignCenter[id] = t.alignment; }
            if (Mathf.Abs(rt.pivot.x - 0.5f) > 0.001f) rt.pivot = new Vector2(0.5f, rt.pivot.y);
            var ca = ToCenter(t.alignment); if (ca != t.alignment) t.alignment = ca;
            float x = book.TransformPoint(new Vector3(Tuning.TitleCenterX, 0f, 0f)).x;
            var p = rt.position; if (Mathf.Abs(p.x - x) > 0.01f) { p.x = x; rt.position = p; }
        }

        // "label: value" rows (challenge result): the game animates these rows every frame, so the mirror is re-applied in LateUpdate.
        sealed class PairInfo { public TMP_Text TA, TB; public float Gap = -1f; public float RowLeftLocal = float.NaN; public RectTransform Box; }
        readonly Dictionary<int, PairInfo> pairs = new Dictionary<int, PairInfo>();
        readonly HashSet<int> pairMiss = new HashSet<int>();
        static readonly System.Text.RegularExpressions.Regex NumLike = new System.Text.RegularExpressions.Regex(@"^[\s0-9:.,/%x×+\-]+$");
        static bool WorldX(TMP_Text t, out float lo, out float hi)
        {
            lo = float.MaxValue; hi = float.MinValue;
            var ti = t.textInfo; if (ti == null || ti.characterCount == 0) return false;   // mesh not generated yet
            for (int i = 0; i < ti.characterCount && i < ti.characterInfo.Length; i++)
            {
                var ci = ti.characterInfo[i]; if (!ci.isVisible) continue;
                float x1 = t.transform.TransformPoint(ci.bottomLeft).x, x2 = t.transform.TransformPoint(ci.topRight).x;
                lo = Mathf.Min(lo, Mathf.Min(x1, x2)); hi = Mathf.Max(hi, Mathf.Max(x1, x2));
            }
            return hi > lo;
        }
        static readonly System.Text.RegularExpressions.Regex Tags = new System.Text.RegularExpressions.Regex("<[^>]*>");
        TMP_Text FindValue(TMP_Text label)
        {
            Vector3 lp = label.transform.position;
            float lh = Mathf.Max(label.rectTransform.rect.height * Mathf.Abs(label.transform.lossyScale.y), 1f);
            for (var par = label.transform.parent; par != null; par = par.parent)
            {
                TMP_Text best = null; float bestScore = float.MaxValue;
                foreach (var c in par.GetComponentsInChildren<TMP_Text>(false))
                {
                    if (c == label || c.text == null) continue;
                    string plain = Tags.Replace(c.text, "");
                    if (plain.Length == 0 || !NumLike.IsMatch(plain)) continue;
                    float ch = Mathf.Max(c.rectTransform.rect.height * Mathf.Abs(c.transform.lossyScale.y), 1f);
                    float dy = Mathf.Abs(c.transform.position.y - lp.y);
                    if (dy > Mathf.Max(lh, ch) * 0.8f) continue;                     // same row only
                    float score = dy * 4f + Mathf.Abs(c.transform.position.x - lp.x);  // nearest on the row
                    if (c.name.IndexOf("Value", StringComparison.OrdinalIgnoreCase) >= 0) score *= 0.25f;   // TimeValue / HitValue
                    if (c.name.IndexOf("Rank", StringComparison.OrdinalIgnoreCase) >= 0) score *= 4f;
                    if (score < bestScore) { bestScore = score; best = c; }
                }
                if (best != null) return best;
                if (par.name.Contains("Canvas")) break;
            }
            return null;
        }
        void RegisterPair(TMP_Text label, int id)
        {
            if (pairs.TryGetValue(id, out var old) && old.TB != null && old.TB.isActiveAndEnabled) return;
            var v = FindValue(label);
            if (v == null) { if (pairMiss.Add(id)) Log.Info("pair: no value found yet for '" + label.text + "' under '" + (label.transform.parent ? label.transform.parent.name : "-") + "'"); return; }
            if (old != null && old.TB == v) return;
            pairs[id] = new PairInfo { TA = label, TB = v };
            Log.Info("pair registered: '" + label.text + "' / '" + v.text + "' (" + v.name + ")");
        }
        // rows built by a HorizontalLayoutGroup (e.g. "last save was [m] mins and [s] secs ago"): reverse the child order
        readonly List<UnityEngine.UI.HorizontalLayoutGroup> reversedGroups = new List<UnityEngine.UI.HorizontalLayoutGroup>();
        readonly HashSet<int> groupMiss = new HashSet<int>();
        void ReverseGroup(Transform tr, string what)
        {
            UnityEngine.UI.HorizontalLayoutGroup g = null; var p = tr.parent;
            for (int i = 0; i < 3 && p != null && g == null; i++, p = p.parent) g = p.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            if (g == null) { if (groupMiss.Add(tr.GetInstanceID())) Log.Info("row: no layout group above '" + what + "' (" + tr.name + ")"); return; }
            if (g.reverseArrangement || reversedGroups.Contains(g)) return;
            g.reverseArrangement = true; reversedGroups.Add(g);
            UnityEngine.UI.LayoutRebuilder.MarkLayoutForRebuild((RectTransform)g.transform);
            Log.Info("row reversed: '" + g.name + "' for '" + what + "'");
        }
        // tutorial step counters "(n/m)": placed after the end of the English line; for Arabic they belong left of the text
        static readonly System.Text.RegularExpressions.Regex Counter = new System.Text.RegularExpressions.Regex(@"^\s*\(\s*\d+\s*/\s*\d+\s*\)\s*$");
        readonly Dictionary<int, PairInfo> counters = new Dictionary<int, PairInfo>();
        readonly List<TMP_Text> noWrap = new List<TMP_Text>();
        void RegisterCounter(TMP_Text c)
        {
            int id = c.GetInstanceID();
            if (counters.TryGetValue(id, out var old) && old.TA != null && old.TA.isActiveAndEnabled && HasArabic(old.TA.text)) return;
            float cy = c.transform.position.y, ch = Mathf.Max(c.rectTransform.rect.height * Mathf.Abs(c.transform.lossyScale.y), 1f);
            TMP_Text best = null; float bd = float.MaxValue;
            for (var par = c.transform.parent; par != null && best == null; par = par.parent)
            {
                foreach (var o in par.GetComponentsInChildren<TMP_Text>(false))
                {
                    if (o == c || !HasArabic(o.text)) continue;
                    float oh = Mathf.Max(o.rectTransform.rect.height * Mathf.Abs(o.transform.lossyScale.y), 1f);
                    float dy = Mathf.Abs(o.transform.position.y - cy); if (dy > Mathf.Max(oh, ch) * 0.8f) continue;
                    float d = dy * 4f + Mathf.Abs(o.transform.position.x - c.transform.position.x); if (d < bd) { bd = d; best = o; }
                }
                if (par.name.Contains("Canvas")) break;
            }
            if (best == null) return;
            var info = new PairInfo { TA = best, TB = c };
            // where the English line starts (right of the checkbox): the counter goes there, the Arabic line right after it
            var corners = new Vector3[4]; best.rectTransform.GetWorldCorners(corners);
            float rl = Mathf.Min(corners[0].x, corners[2].x);
            if (best.transform.parent != null) info.RowLeftLocal = best.transform.parent.InverseTransformPoint(new Vector3(rl, corners[0].y, corners[0].z)).x;
            counters[id] = info;
            // the line wraps when the game sizes it from a too-small preferred width; the wrapped word was drawn over the first one
            if (best.enableWordWrapping && best.text.IndexOf((char)10) < 0) { best.enableWordWrapping = false; noWrap.Add(best); pendingRefresh.Add(best); UnityEngine.UI.LayoutRebuilder.MarkLayoutForRebuild(best.rectTransform); }
            Log.Info("counter registered: '" + c.text + "' left of '" + (best.text.Length > 20 ? best.text.Substring(0, 20) : best.text) + "'");
        }

        // ---- checklist rows (tutorial steps, objectives): a CheckBox next to the text ----
        static Type checkBoxType; static bool checkBoxResolved;
        readonly Dictionary<int, bool> checkRowCache = new Dictionary<int, bool>();
        readonly Dictionary<int, PairInfo> checkRows = new Dictionary<int, PairInfo>();
        bool IsCheckRow(TMP_Text t)
        {
            int id = t.GetInstanceID();
            if (checkRowCache.TryGetValue(id, out bool b)) return b;
            if (!checkBoxResolved) { checkBoxResolved = true; checkBoxType = Type.GetType("CheckBox, Assembly-CSharp"); }
            b = false;
            if (checkBoxType != null)
            {
                // only a CheckBox that is a sibling of the text (or inside a sibling): the row itself, never a whole panel
                var p = t.transform.parent;
                if (p != null && p.GetComponent<Canvas>() == null)
                    for (int i = 0; i < p.childCount && !b; i++) { var ch = p.GetChild(i); if (ch != t.transform) b = ch.GetComponentInChildren(checkBoxType, true) != null; }
            }
            checkRowCache[id] = b; return b;
        }
        void RegisterCheckRow(TMP_Text t, int id)
        {
            if (checkRows.ContainsKey(id)) return;
            var info = new PairInfo { TA = t };
            var corners = new Vector3[4]; t.rectTransform.GetWorldCorners(corners);
            float rl = Mathf.Min(corners[0].x, corners[2].x);
            if (t.transform.parent != null) info.RowLeftLocal = t.transform.parent.InverseTransformPoint(new Vector3(rl, corners[0].y, corners[0].z)).x;
            var par0 = t.transform.parent;
            if (par0 != null) for (int i = 0; i < par0.childCount && info.Box == null; i++) { var ch = par0.GetChild(i); if (ch == t.transform) continue; var cb = ch.GetComponentInChildren(checkBoxType, true) as Component; if (cb != null) info.Box = cb.transform as RectTransform; }
            checkRows[id] = info;
            // the game sizes these rows from a too-small preferred width: the wrapped last word was drawn over the first one
            if (t.enableWordWrapping && t.text.IndexOf((char)10) < 0) { t.enableWordWrapping = false; noWrap.Add(t); pendingRefresh.Add(t); }
            Log.Info("check row: '" + (t.text.Length > 20 ? t.text.Substring(0, 20) : t.text) + "'");
        }

        // ---- "Obtained [icon] Item name" banner: label right of the icon, item name left of it ----
        static Type gotItemType; static bool gotItemResolved;
        readonly List<Component> gotItemUIs = new List<Component>();
        sealed class GotInfo { public float Gap = -1f; }
        readonly Dictionary<int, GotInfo> gotInfo = new Dictionary<int, GotInfo>();
        void CollectGotItem()
        {
            if (!gotItemResolved) { gotItemResolved = true; gotItemType = Type.GetType("GotItemUI, Assembly-CSharp"); }
            if (gotItemType == null) return;
            gotItemUIs.Clear();
            foreach (var o in UnityEngine.Object.FindObjectsOfType(gotItemType)) { var c = o as Component; if (c != null) gotItemUIs.Add(c); }
        }
        void LayoutGotItem(Component g)
        {
            var icon = gotItemType.GetField("iconImage").GetValue(g) as UnityEngine.UI.Image;
            var name = gotItemType.GetField("itemExplainText").GetValue(g) as TMP_Text;
            if (icon == null || name == null || !name.isActiveAndEnabled || !HasArabic(name.text)) return;
            TMP_Text label = null;
            foreach (var t in g.GetComponentsInChildren<TMP_Text>(false)) if (t != name && HasArabic(t.text)) { label = t; break; }
            if (label == null) return;
            if (!WorldX(label, out float l0, out float l1) || !WorldX(name, out float n0, out float n1)) return;
            var c = new Vector3[4]; icon.rectTransform.GetWorldCorners(c);
            float iL = Mathf.Min(c[0].x, c[2].x), iR = Mathf.Max(c[0].x, c[2].x);
            int id = g.GetInstanceID(); if (!gotInfo.TryGetValue(id, out var gi)) gotInfo[id] = gi = new GotInfo();
            if (l1 <= iL + 0.5f) gi.Gap = Mathf.Max(iL - l1, 0f);          // designer layout: label left of the icon
            if (gi.Gap < 0f) gi.Gap = Mathf.Abs(label.fontSize * label.transform.lossyScale.x) * 0.5f;
            MoveX(label.transform, (iR + gi.Gap) - l0);   // label just right of the icon
            MoveX(name.transform, (iL - gi.Gap) - n1);    // item name just left of the icon
        }

        // single-line Arabic that runs off the screen (longer than the English line): shrink it and keep it on screen
        readonly HashSet<int> resetLogged = new HashSet<int>();
        readonly Dictionary<int, float> origFit = new Dictionary<int, float>();
        readonly HashSet<int> fitWait = new HashSet<int>();
        readonly HashSet<int> fitLogged = new HashSet<int>();
        void FitOnScreen(TMP_Text t, int id)
        {
            try
            {
                if (fitWait.Remove(id)) return;   // font just changed: let TMP re-layout before measuring again
                if (!WorldX(t, out float lo, out float hi)) return;
                if (!ScreenRange(t, out float cL, out float cR)) return;
                float m = (cR - cL) * 0.02f;
                if (lo >= cL + m && hi <= cR - m) return;
                float w = hi - lo, avail = (cR - cL) - 2f * m;
                if (w > avail && t.fontSize > 1f)
                {
                    if (!origFit.ContainsKey(id)) origFit[id] = t.fontSize;
                    t.fontSize = t.fontSize * (avail / w) * 0.98f; pendingRefresh.Add(t); fitWait.Add(id);
                    Log.Info("fit: '" + (t.text.Length > 20 ? t.text.Substring(0, 20) : t.text) + "' font " + origFit[id] + " -> " + t.fontSize);
                    return;   // re-measure next sweep
                }
                if (lo < cL + m) MoveX(t.transform, (cL + m) - lo);
                else if (hi > cR - m) MoveX(t.transform, (cR - m) - hi);
            }
            catch (Exception e) { Log.Error("fit: " + e.Message); }
        }

        // visible horizontal range (world x) for a UI element: root canvas rect clipped by the camera view
        static bool ScreenRange(TMP_Text t, out float L, out float R)
        {
            L = float.MinValue; R = float.MaxValue;
            var cv = t.canvas; if (cv == null) return false; cv = cv.rootCanvas;
            var c = new Vector3[4]; ((RectTransform)cv.transform).GetWorldCorners(c);
            L = Mathf.Min(c[0].x, c[2].x); R = Mathf.Max(c[0].x, c[2].x);
            var cam = cv.renderMode == RenderMode.ScreenSpaceOverlay ? null : (cv.worldCamera != null ? cv.worldCamera : Camera.main);
            if (cam != null)
            {
                float z = cam.WorldToScreenPoint(t.transform.position).z;
                if (z > 0f)
                {
                    float vl = cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, z)).x, vr = cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, z)).x;
                    L = Mathf.Max(L, Mathf.Min(vl, vr)); R = Mathf.Min(R, Mathf.Max(vl, vr));
                }
            }
            else { L = Mathf.Max(L, 0f); R = Mathf.Min(R, Screen.width); }
            return R > L;
        }

        static void MoveX(Transform tr, float d) { if (Mathf.Abs(d) < 0.01f) return; var p = tr.position; p.x += d; tr.position = p; }
        // Arabic number agreement for the moon countdown label ("9 days"): 1 يوم, 2 يومان, 3-10 أيام, 11+ يومًا
        static readonly string DayOne = "ﻳﻮﻡ", DayTwo = "ﻳﻮﻣﺎﻥ", DayFew = "ﺃﻳﺎﻡ", DayMany = "ﻳﻮﻣﺎ";
        static bool IsDayWord(string s) { return s == DayOne || s == DayTwo || s == DayFew || s == DayMany; }
        static string DayWord(int n) { int r = n % 100; return n == 1 ? DayOne : n == 2 ? DayTwo : (r >= 3 && r <= 10) ? DayFew : DayMany; }
        readonly Dictionary<int, TMP_Text> dayLabels = new Dictionary<int, TMP_Text>();
        static readonly System.Text.RegularExpressions.Regex DigitsOnly = new System.Text.RegularExpressions.Regex(@"^\s*(\d+)\s*$");
        readonly Dictionary<int, TMP_Text> dayNumbers = new Dictionary<int, TMP_Text>();
        float dayNextSearch;
        void UpdateDayLabels()
        {
            List<int> dead = null;
            bool searchAllowed = Time.unscaledTime >= dayNextSearch;
            foreach (var kv in dayLabels)
            {
                var t = kv.Value;
                if (t == null) { (dead ?? (dead = new List<int>())).Add(kv.Key); continue; }
                if (!t.isActiveAndEnabled) continue;
                var cur = Tags.Replace(t.text, "").Trim();
                if (!IsDayWord(cur)) continue;          // game put another language/text there
                dayNumbers.TryGetValue(kv.Key, out var numT);
                if (numT == null || !numT.isActiveAndEnabled)
                {
                    // look for the number only in the label's parent and grandparent, at most 4 times a second (no per-frame allocations)
                    if (!searchAllowed) continue;
                    numT = null;
                    var p = t.transform.parent;
                    for (int lvl = 0; lvl < 2 && p != null && numT == null; lvl++, p = p.parent)
                        foreach (var o in p.GetComponentsInChildren<TMP_Text>(false))
                            if (o != t && DigitsOnly.IsMatch(Tags.Replace(o.text, ""))) { numT = o; break; }
                    if (numT == null) continue;
                    dayNumbers[kv.Key] = numT;
                }
                var m = DigitsOnly.Match(Tags.Replace(numT.text, ""));
                if (!m.Success || !int.TryParse(m.Groups[1].Value, out int n)) continue;
                var want = DayWord(n);
                if (cur != want) t.text = t.text.Replace(cur, want);
            }
            if (searchAllowed) dayNextSearch = Time.unscaledTime + 0.25f;
            if (dead != null) foreach (var k in dead) { dayLabels.Remove(k); dayNumbers.Remove(k); }
        }

        readonly List<TMP_Text> rtlWatch = new List<TMP_Text>();
        void LateUpdate()
        {
            if (!active) return;
            for (int i = rtlWatch.Count - 1; i >= 0; i--)
            {
                var w = rtlWatch[i];
                if (w == null) { rtlWatch.RemoveAt(i); continue; }
                if (w.isActiveAndEnabled && !w.isRightToLeftText && flipped.ContainsKey(w.GetInstanceID())) { w.isRightToLeftText = true; w.havePropertiesChanged = true; w.SetAllDirty(); }
            }
            if (dayLabels.Count > 0) { try { UpdateDayLabels(); } catch (Exception e) { Log.Error("day labels: " + e.Message); dayLabels.Clear(); } }
            if (counters.Count > 0)
            {
                try
                {
                    foreach (var pi in counters.Values)
                    {
                        if (pi.TA == null || pi.TB == null || !pi.TA.isActiveAndEnabled || !pi.TB.isActiveAndEnabled) continue;
                        if (checkRows.ContainsKey(pi.TA.GetInstanceID())) continue;
                        if (!WorldX(pi.TA, out float l0, out float l1) || !WorldX(pi.TB, out float v0, out float v1)) continue;
                        float gap = Mathf.Abs(pi.TA.fontSize * pi.TA.transform.lossyScale.x) * 0.35f;
                        var par = pi.TA.transform.parent;
                        if (float.IsNaN(pi.RowLeftLocal) || par == null) { MoveX(pi.TB.transform, (l0 - gap) - v1); continue; }
                        float rowL = par.TransformPoint(new Vector3(pi.RowLeftLocal, 0f, 0f)).x;
                        MoveX(pi.TB.transform, rowL - v0);                          // counter at the start of the row
                        MoveX(pi.TA.transform, (rowL + (v1 - v0) + gap) - l0);      // Arabic line just after it
                    }
                }
                catch (Exception e) { Log.Error("counters: " + e.Message); counters.Clear(); }
            }
            if (checkRows.Count > 0)
            {
                try
                {
                    var counterOf = new Dictionary<TMP_Text, TMP_Text>(); foreach (var ci in counters.Values) if (ci.TA != null && ci.TB != null && ci.TB.isActiveAndEnabled) counterOf[ci.TA] = ci.TB;
                    var dead = new List<int>();
                    foreach (var kv in checkRows)
                    {
                        var pi = kv.Value; if (pi.TA == null) { dead.Add(kv.Key); continue; }
                        var t = pi.TA; int tid = kv.Key;
                        if (!t.isActiveAndEnabled || t.transform.parent == null) continue;
                        if (fitWait.Remove(tid)) continue;                       // font just changed: measure next frame
                        if (!WorldX(t, out float l0, out float l1)) continue;
                        counterOf.TryGetValue(t, out var cnt);
                        float v0 = 0f, v1 = 0f; bool hasCnt = cnt != null && WorldX(cnt, out v0, out v1);
                        float gap = Mathf.Abs(t.fontSize * t.transform.lossyScale.x) * 0.35f;
                        // row start: just right of the checkbox (fallback: left edge of the text rect)
                        float start;
                        if (pi.Box != null && pi.Box.gameObject.activeInHierarchy) { var bc = new Vector3[4]; pi.Box.GetWorldCorners(bc); start = Mathf.Max(bc[0].x, bc[2].x) + gap; }
                        else if (!float.IsNaN(pi.RowLeftLocal)) start = t.transform.parent.TransformPoint(new Vector3(pi.RowLeftLocal, 0f, 0f)).x;
                        else continue;
                        float cw = hasCnt ? (v1 - v0) + gap : 0f, tw = l1 - l0;
                        // keep the whole row on screen: shrink text (and counter) if it would run past the right edge
                        if (ScreenRange(t, out float sL, out float sR))
                        {
                            float limit = sR - (sR - sL) * 0.02f, avail = limit - start;
                            if (avail > 1f && cw + tw > avail && t.fontSize > 4f)
                            {
                                float k = avail / (cw + tw) * 0.97f;
                                if (!origFit.ContainsKey(tid)) origFit[tid] = t.fontSize;
                                t.fontSize *= k; pendingRefresh.Add(t); fitWait.Add(tid);
                                if (hasCnt) { int cid = cnt.GetInstanceID(); if (!origFit.ContainsKey(cid)) origFit[cid] = cnt.fontSize; cnt.fontSize *= k; pendingRefresh.Add(cnt); }
                                if (fitLogged.Add(tid)) Log.Info("row fit: '" + (t.text.Length > 20 ? t.text.Substring(0, 20) : t.text) + "' x" + k.ToString("0.00"));
                                continue;
                            }
                        }
                        if (hasCnt) { MoveX(cnt.transform, start - v0); start += cw; }
                        MoveX(t.transform, start - l0);
                    }
                    foreach (var k in dead) checkRows.Remove(k);
                }
                catch (Exception e) { Log.Error("check rows: " + e.Message); checkRows.Clear(); }
            }
            if (gotItemUIs.Count > 0)
            {
                try { foreach (var g in gotItemUIs) if (g != null && g.gameObject.activeInHierarchy) LayoutGotItem(g); }
                catch (Exception e) { Log.Error("got item: " + e.Message); gotItemUIs.Clear(); gotItemType = null; }
            }
            if (pairs.Count == 0) return;
            try
            {
                var rows = new List<PairInfo>(); var dead = new List<int>();
                foreach (var kv in pairs)
                {
                    var pi = kv.Value;
                    if (pi.TA == null || pi.TB == null) { dead.Add(kv.Key); continue; }
                    if (!pi.TA.isActiveAndEnabled || !pi.TB.isActiveAndEnabled) continue;
                    if (!WorldX(pi.TA, out float l0, out float l1) || !WorldX(pi.TB, out float v0, out float v1)) continue;
                    if (v0 >= l1 - 0.5f)
                    {
                        // designer layout (value right of label), freshly written by the game: mirror it
                        pi.Gap = Mathf.Max(v0 - l1, 0f);
                        float d = v1 - l1; MoveX(pi.TA.transform, d);       // label takes the right end
                        MoveX(pi.TB.transform, (l0 + d - pi.Gap) - v1);     // value just left of the label
                    }
                    else if (pi.Gap >= 0f) MoveX(pi.TB.transform, (l0 - pi.Gap) - v1);   // keep adjacency when the value text changes
                    rows.Add(pi);
                }
                foreach (var k in dead) pairs.Remove(k);
                // rows of one panel share the label's right edge
                var groups = new Dictionary<Transform, List<PairInfo>>();
                foreach (var pi in rows) { var k = pi.TA.transform.parent; if (k == null) continue; if (!groups.TryGetValue(k, out var l)) groups[k] = l = new List<PairInfo>(); l.Add(pi); }
                foreach (var g in groups.Values)
                {
                    if (g.Count < 2) continue;
                    float maxR = float.MinValue; var his = new float[g.Count];
                    for (int i = 0; i < g.Count; i++) { his[i] = WorldX(g[i].TA, out float lo, out float hi) ? hi : float.NaN; if (!float.IsNaN(his[i]) && his[i] > maxR) maxR = his[i]; }
                    for (int i = 0; i < g.Count; i++) { if (float.IsNaN(his[i])) continue; float d = maxR - his[i]; if (d > 0.5f) { MoveX(g[i].TA.transform, d); MoveX(g[i].TB.transform, d); } }
                }
            }
            catch (Exception e) { Log.Error("pairs: " + e.Message); pairs.Clear(); }
        }

        void Unflip(int id, TMP_Text t)
        {
            pairs.Remove(id);
            if (t != null)
            {
                t.isRightToLeftText = false;
                if (origAlign.TryGetValue(id, out var a0)) t.alignment = a0;
                if (origStyle.TryGetValue(id, out var st)) t.fontStyle = st;
                if (origSize.TryGetValue(id, out var sz)) t.fontSize = sz;
                if (origWeight.TryGetValue(id, out var ow)) t.fontWeight = ow;
                if (origSpacing.TryGetValue(id, out var osp)) t.characterSpacing = osp;
                if (origFit.TryGetValue(id, out var ofs)) t.fontSize = ofs;
                if (origPivot.TryGetValue(id, out var opv)) { t.rectTransform.pivot = opv; t.rectTransform.position = origPos[id]; }
                if (origAlignCenter.TryGetValue(id, out var oac)) t.alignment = oac;
                pendingRefresh.Add(t);
            }
            origAlign.Remove(id); origStyle.Remove(id); origSize.Remove(id); origWeight.Remove(id); origSpacing.Remove(id); origFit.Remove(id); origPivot.Remove(id); origPos.Remove(id); origAlignCenter.Remove(id); mirrored.Remove(id); flipped.Remove(id); sigs.Remove(id);
        }

        void RestoreAll()
        {
            foreach (var g in reversedGroups) if (g != null) { g.reverseArrangement = false; UnityEngine.UI.LayoutRebuilder.MarkLayoutForRebuild((RectTransform)g.transform); }
            foreach (var ci in counters.Values) if (ci.TB != null && origFit.TryGetValue(ci.TB.GetInstanceID(), out var cfs)) ci.TB.fontSize = cfs;
            dayLabels.Clear(); dayNumbers.Clear(); sigs.Clear(); rtlWatch.Clear();
            reversedGroups.Clear(); counters.Clear(); checkRows.Clear(); checkRowCache.Clear(); gotItemUIs.Clear();
            foreach (var w in noWrap) if (w != null) w.enableWordWrapping = true; noWrap.Clear();
            foreach (var kv in new List<KeyValuePair<int, TMP_Text>>(flipped)) Unflip(kv.Key, kv.Value);
            isAnimated.Clear();
        }

        static TextAlignmentOptions MirrorAlign(TextAlignmentOptions a)
        {
            switch (a)
            {
                case TextAlignmentOptions.TopLeft: return TextAlignmentOptions.TopRight;
                case TextAlignmentOptions.Left: return TextAlignmentOptions.Right;
                case TextAlignmentOptions.BottomLeft: return TextAlignmentOptions.BottomRight;
                case TextAlignmentOptions.BaselineLeft: return TextAlignmentOptions.BaselineRight;
                case TextAlignmentOptions.MidlineLeft: return TextAlignmentOptions.MidlineRight;
                case TextAlignmentOptions.CaplineLeft: return TextAlignmentOptions.CaplineRight;
                default: return a;
            }
        }
    }
}
