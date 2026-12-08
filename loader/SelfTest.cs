#if SELFTEST
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Febucci.UI;
using I2.Loc;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RubiniteArabic
{
    // Developer-only in-engine render/behaviour check. Active only when RubiniteArabic/selftest.flag exists (never in release build).
    public class PinPos : MonoBehaviour { Vector2 p; public void Set(Vector2 v) { p = v; } void Update() { ((RectTransform)transform).anchoredPosition = p; } }
    public class SelfTest : MonoBehaviour
    {
        static string dir; static void L(string s) { File.AppendAllText(Path.Combine(dir, "RubiniteArabic.log"), "selftest: " + s + "\n"); }
        public static void Maybe(Driver d, string d0, string langName)
        {
            if (!File.Exists(Path.Combine(d0, "selftest.flag"))) return;
            dir = d0;
            var go = new GameObject("RubiniteArabicSelfTest"); DontDestroyOnLoad(go);
            go.AddComponent<SelfTest>().StartCoroutine(Run(langName));
        }
        static IEnumerator Run(string langName)
        {
            yield return new WaitForSecondsRealtime(2f);
            if (File.ReadAllText(Path.Combine(dir, "selftest.flag")).StartsWith("@TITLE"))
            {
                yield return new WaitForSecondsRealtime(25f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "selftest.png"));
                yield return new WaitForSecondsRealtime(2f);
                L("title screenshot taken"); Application.Quit(); yield break;
            }
            if (File.ReadAllText(Path.Combine(dir, "selftest.flag")).StartsWith("@CENTER"))
            {
                var cvg = new GameObject("CC"); var cc = cvg.AddComponent<Canvas>(); cc.renderMode = RenderMode.ScreenSpaceOverlay;
                var bk = new GameObject("MainBook", typeof(RectTransform)); bk.transform.SetParent(cvg.transform, false);
                var mapc = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(Path.Combine(dir, "ar_display.json")));
                var tg = new GameObject("Title_Text"); tg.transform.SetParent(bk.transform, false);
                var tt = tg.AddComponent<TextMeshProUGUI>(); tt.fontSize = 40; tt.alignment = TextAlignmentOptions.Left;
                var rr = tt.rectTransform; rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f); rr.pivot = new Vector2(0f, 0.5f); rr.sizeDelta = new Vector2(639, 52); rr.anchoredPosition = new Vector2(-131f, 360f);
                tt.text = mapc["UI/UI_Item"];
                float want = bk.transform.TransformPoint(new Vector3(-661f, 0, 0)).x;
                yield return new WaitForSecondsRealtime(2f);
                L("center test: pivot.x=" + rr.pivot.x + " align=" + tt.alignment + " world x=" + rr.position.x + " wanted=" + want + " bold=" + tt.fontStyle);
                // semibold test: character name
                var tn = new GameObject("n"); tn.transform.SetParent(cvg.transform, false); var tnt = tn.AddComponent<TextMeshProUGUI>(); tnt.text = mapc["CharacterName/CharacterName_Wichiwi"]; tnt.fontSize = 30;
                yield return new WaitForSecondsRealtime(1.5f);
                L("name weight=" + tnt.fontWeight + " style=" + tnt.fontStyle);
                Application.Quit(); yield break;
            }
            if (File.ReadAllText(Path.Combine(dir, "selftest.flag")).StartsWith("@PAIR"))
            {
                var pc = new GameObject("PC"); var pcv = pc.AddComponent<Canvas>(); pcv.renderMode = RenderMode.ScreenSpaceOverlay; pc.AddComponent<CanvasScaler>();
                var bgp = new GameObject("bg", typeof(RectTransform), typeof(Image)); bgp.transform.SetParent(pc.transform, false);
                var bgr = bgp.GetComponent<RectTransform>(); bgr.anchorMin = Vector2.zero; bgr.anchorMax = Vector2.one; bgr.offsetMin = bgr.offsetMax = Vector2.zero; bgp.GetComponent<Image>().color = new Color(0.07f, 0.05f, 0.1f, 1f);
                var mp = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(Path.Combine(dir, "ar_display.json")));
                var row = new GameObject("Row", typeof(RectTransform)); row.transform.SetParent(pc.transform, false);
                string[] ts = { "UI/UI_花費時間_紀錄用", "UI/UI_受傷次數_紀錄用" }; string[] vs = { "<mspace=0.6em>00:44:02</mspace>", "0" };
                for (int i = 0; i < 2; i++)
                {
                    var a = new GameObject("lab" + i); a.transform.SetParent(row.transform, false); var at = a.AddComponent<TextMeshProUGUI>(); at.fontSize = 48; at.alignment = TextAlignmentOptions.Left; at.text = mp[ts[i]];
                    var ar = at.rectTransform; ar.anchorMin = ar.anchorMax = new Vector2(0.5f, 0.5f); ar.sizeDelta = new Vector2(380, 70); ar.anchoredPosition = new Vector2(-420, 120 - i * 120);
                    var b = new GameObject("val" + i); b.transform.SetParent(row.transform, false); var bt = b.AddComponent<TextMeshProUGUI>(); bt.fontSize = 64; bt.alignment = TextAlignmentOptions.Left; bt.text = vs[i];
                    var br2 = bt.rectTransform; br2.anchorMin = br2.anchorMax = new Vector2(0.5f, 0.5f); br2.sizeDelta = new Vector2(380, 80); br2.anchoredPosition = new Vector2(30, 120 - i * 120);
                    bt.text = "---";
                    a.AddComponent<PinPos>().Set(ar.anchoredPosition); b.AddComponent<PinPos>().Set(br2.anchoredPosition);   // emulate the game's animator rewriting positions every frame
                }
                var ttl = new GameObject("title"); ttl.transform.SetParent(pc.transform, false); var tlt = ttl.AddComponent<TextMeshProUGUI>(); tlt.fontSize = 56; tlt.characterSpacing = 25f; tlt.alignment = TextAlignmentOptions.Center; tlt.text = mp["UI/UI_ChallengeResult"];
                var tlr = tlt.rectTransform; tlr.sizeDelta = new Vector2(800, 90); tlr.anchoredPosition = new Vector2(0, 330);
                // save-time row built by a HorizontalLayoutGroup
                var hg = new GameObject("SaveTimeRow", typeof(RectTransform)); hg.transform.SetParent(pc.transform, false);
                var hgr = hg.GetComponent<RectTransform>(); hgr.sizeDelta = new Vector2(1000, 60); hgr.anchoredPosition = new Vector2(0, -200);
                var hl = hg.AddComponent<HorizontalLayoutGroup>(); hl.childControlWidth = true; hl.childForceExpandWidth = false; hl.spacing = 12; hl.childAlignment = TextAnchor.MiddleLeft;
                string[] parts = { mp["UI/UI_LastSaveTimeText1"], "01", mp["UI/UI_LastSaveTimeText2"], "16", mp["UI/UI_LastSaveTimeText3"] };
                foreach (var ptx in parts) { var e = new GameObject("p", typeof(RectTransform)); e.transform.SetParent(hg.transform, false); var et = e.AddComponent<TextMeshProUGUI>(); et.fontSize = 40; et.text = ptx; et.enableWordWrapping = false; }
                // tutorial line with a step counter placed at the English line end (overlapping the Arabic start)
                var tu = new GameObject("tut"); tu.transform.SetParent(pc.transform, false); var tut = tu.AddComponent<TextMeshProUGUI>(); tut.fontSize = 44; tut.alignment = TextAlignmentOptions.Right; tut.text = mp["Tutorial/Tutorial_PerfectDodge_Step3_Group2_1"];
                var tur = tut.rectTransform; tur.sizeDelta = new Vector2(560, 60); tur.anchoredPosition = new Vector2(0, -330);
                var cn = new GameObject("count"); cn.transform.SetParent(pc.transform, false); var cnt = cn.AddComponent<TextMeshProUGUI>(); cnt.fontSize = 40; cnt.text = "(1/3)"; cnt.alignment = TextAlignmentOptions.Left;
                var cnr = cnt.rectTransform; cnr.sizeDelta = new Vector2(150, 60); cnr.anchoredPosition = new Vector2(280, -330); cn.AddComponent<PinPos>().Set(cnr.anchoredPosition);
                // got-item banner: [label] [icon] [name] as designed for English
                {
                    var gt = Type.GetType("GotItemUI, Assembly-CSharp"); var rt = Type.GetType("TMPro.RubyTextMeshProUGUI, RubyTextMeshPro");
                    var gg = new GameObject("GotItemUI", typeof(RectTransform)); gg.SetActive(false); gg.transform.SetParent(pc.transform, false);
                    var gc = gg.AddComponent(gt); ((RectTransform)gg.transform).anchoredPosition = new Vector2(0, -440);
                    var ic = new GameObject("icon", typeof(RectTransform), typeof(Image)); ic.transform.SetParent(gg.transform, false); var icr = ic.GetComponent<RectTransform>(); icr.sizeDelta = new Vector2(90, 90); ic.GetComponent<Image>().color = new Color(0.8f, 0.6f, 0.3f);
                    var lb = new GameObject("label"); lb.transform.SetParent(gg.transform, false); var lbt = lb.AddComponent<TextMeshProUGUI>(); lbt.fontSize = 40; lbt.alignment = TextAlignmentOptions.Right; lbt.text = mp["UI/UI_GotItem"]; lbt.rectTransform.sizeDelta = new Vector2(400, 60); lbt.rectTransform.anchoredPosition = new Vector2(-270, 0);
                    var nm = new GameObject("name"); nm.transform.SetParent(gg.transform, false); var nmt = (TMP_Text)nm.AddComponent(rt ?? typeof(TextMeshProUGUI)); nmt.fontSize = 40; nmt.alignment = TextAlignmentOptions.Left; nmt.text = mp["Item/Item_Map_Title"]; nmt.rectTransform.sizeDelta = new Vector2(400, 60); nmt.rectTransform.anchoredPosition = new Vector2(270, 0);
                    gt.GetField("iconImage").SetValue(gc, ic.GetComponent<Image>()); gt.GetField("itemExplainText").SetValue(gc, nmt);
                    gg.SetActive(true);
                }
                // checklist row with a CheckBox and a line that wraps
                {
                    var cbt = Type.GetType("CheckBox, Assembly-CSharp");
                    var rw = new GameObject("CheckRow", typeof(RectTransform)); rw.transform.SetParent(pc.transform, false); ((RectTransform)rw.transform).anchoredPosition = new Vector2(0, -250);
                    var cb = new GameObject("box", typeof(RectTransform), typeof(Image)); cb.SetActive(false); cb.transform.SetParent(rw.transform, false); cb.GetComponent<RectTransform>().sizeDelta = new Vector2(40, 40); cb.GetComponent<RectTransform>().anchoredPosition = new Vector2(-420, 0); if (cbt != null) cb.AddComponent(cbt); cb.SetActive(true);
                    var tx = new GameObject("desc"); tx.transform.SetParent(rw.transform, false); var txt = tx.AddComponent<TextMeshProUGUI>(); txt.fontSize = 40; txt.alignment = TextAlignmentOptions.Left; txt.text = mp["Tutorial/Tutorial_DefeatDummy_Step1_Group1_1"];
                    txt.rectTransform.sizeDelta = new Vector2(250, 60); txt.rectTransform.anchoredPosition = new Vector2(-250, 0);
                }
                {
                    var lg = new GameObject("longline"); lg.transform.SetParent(pc.transform, false); var lgt = lg.AddComponent<TextMeshProUGUI>(); lgt.fontSize = 60; lgt.enableWordWrapping = false; lgt.alignment = TextAlignmentOptions.Right;
                    lgt.text = mp["Tutorial/Tutorial_CounterJumpAttack_Step2_Group1_1"] + " " + mp["Tutorial/Tutorial_CounterJumpAttack_Step2_Group1_1"];
                    lgt.rectTransform.sizeDelta = new Vector2(400, 70); lgt.rectTransform.anchoredPosition = new Vector2(-700, 470);
                }
                {
                    var cbt2 = Type.GetType("CheckBox, Assembly-CSharp");
                    var rw2 = new GameObject("CheckRow2", typeof(RectTransform)); rw2.transform.SetParent(pc.transform, false); ((RectTransform)rw2.transform).anchoredPosition = new Vector2(0, 380);
                    var cb2 = new GameObject("box", typeof(RectTransform), typeof(Image)); cb2.SetActive(false); cb2.transform.SetParent(rw2.transform, false); cb2.GetComponent<RectTransform>().sizeDelta = new Vector2(40, 40); cb2.GetComponent<RectTransform>().anchoredPosition = new Vector2(-900, 0); if (cbt2 != null) cb2.AddComponent(cbt2); cb2.SetActive(true);
                    var tx2 = new GameObject("desc"); tx2.transform.SetParent(rw2.transform, false); var tt2b = tx2.AddComponent<TextMeshProUGUI>(); tt2b.fontSize = 48; tt2b.alignment = TextAlignmentOptions.Left;
                    tt2b.text = mp["Tutorial/Tutorial_CounterJumpAttack_Step2_Group1_1"] + " " + mp["Tutorial/Tutorial_Shoot_Step2_Group1_1"];
                    tt2b.rectTransform.sizeDelta = new Vector2(900, 60); tt2b.rectTransform.anchoredPosition = new Vector2(-400, 0); tx2.AddComponent<PinPos>().Set(tt2b.rectTransform.anchoredPosition);
                    var c2 = new GameObject("count"); c2.transform.SetParent(rw2.transform, false); var c2t = c2.AddComponent<TextMeshProUGUI>(); c2t.fontSize = 44; c2t.text = "(0/5)";
                    c2t.rectTransform.sizeDelta = new Vector2(150, 60); c2t.rectTransform.anchoredPosition = new Vector2(150, 0); c2.AddComponent<PinPos>().Set(c2t.rectTransform.anchoredPosition);
                }
                {
                    var dg = new GameObject("DayGroup", typeof(RectTransform)); dg.transform.SetParent(pc.transform, false); ((RectTransform)dg.transform).anchoredPosition = new Vector2(0, -300);
                    var dn = new GameObject("num"); dn.transform.SetParent(dg.transform, false); var dnt = dn.AddComponent<TextMeshProUGUI>(); dnt.fontSize = 80; dnt.text = "9"; dnt.rectTransform.anchoredPosition = new Vector2(-150, 0);
                    var dl = new GameObject("label"); dl.transform.SetParent(dg.transform, false); var dlt = dl.AddComponent<TextMeshProUGUI>(); dlt.fontSize = 60; dlt.text = mp["Intertitle/Intertitle_FullMoon_2_Singular"]; dlt.rectTransform.anchoredPosition = new Vector2(100, 0);
                    var dn2 = new GameObject("DayGroup2", typeof(RectTransform)); dn2.transform.SetParent(pc.transform, false); ((RectTransform)dn2.transform).anchoredPosition = new Vector2(600, -300);
                    var n2 = new GameObject("num"); n2.transform.SetParent(dn2.transform, false); var n2t = n2.AddComponent<TextMeshProUGUI>(); n2t.fontSize = 80; n2t.text = "2"; n2t.rectTransform.anchoredPosition = new Vector2(-150, 0);
                    var l2 = new GameObject("label"); l2.transform.SetParent(dn2.transform, false); var l2t = l2.AddComponent<TextMeshProUGUI>(); l2t.fontSize = 60; l2t.text = mp["Intertitle/Intertitle_FullMoon_2"]; l2t.rectTransform.anchoredPosition = new Vector2(100, 0);
                }
                yield return new WaitForSecondsRealtime(1.5f);
                row.transform.Find("val0").GetComponent<TMP_Text>().text = vs[0]; row.transform.Find("val1").GetComponent<TMP_Text>().text = vs[1];
                yield return new WaitForSecondsRealtime(2f);
                L("title spacing now " + tlt.characterSpacing);
                foreach (var tt2 in row.GetComponentsInChildren<TMP_Text>()) L("pair test: " + tt2.name + " x=" + tt2.transform.position.x + " text=" + tt2.text);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "selftest.png"));
                yield return new WaitForSecondsRealtime(2f);
                Application.Quit(); yield break;
            }
            // ---- B) settings language button, as the player would press it ----
            try
            {
                var pt = Type.GetType("GameSettingPaper, Assembly-CSharp");
                var all = Resources.FindObjectsOfTypeAll(pt);
                L("GameSettingPaper objects: " + all.Length);
                foreach (var o in all)
                {
                    var c = o as Component; if (c == null || !c.gameObject.scene.IsValid()) continue;
                    var names = pt.GetField("languageNames").GetValue(o) as GameObject[];
                    var parts = new List<string>(); foreach (var g in names) parts.Add(g.name + (g.activeSelf ? "*" : ""));
                    L("paper '" + c.name + "' labels=" + names.Length + " [" + string.Join(",", parts) + "]");
                    var tr = c.transform; while (tr != null) { tr.gameObject.SetActive(true); tr = tr.parent; }
                    var m = pt.GetMethod("ChangeLanguage");
                    LocalizationManager.CurrentLanguage = LocalizationManager.GetAllLanguages()[0];
                    pt.GetField("languageIndex", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(o, 0);
                    L("start language: " + LocalizationManager.CurrentLanguage + " ; total languages=" + LocalizationManager.GetAllLanguages().Count);
                    for (int i = 0; i < 14 && LocalizationManager.CurrentLanguage != langName; i++)
                    {
                        try { m.Invoke(o, null); } catch (Exception e) { L("ChangeLanguage threw " + (e.InnerException ?? e).Message); break; }
                        L("  press " + (i + 1) + " -> " + (LocalizationManager.CurrentLanguage.Length > 12 ? LocalizationManager.CurrentLanguage.Substring(0, 12) : LocalizationManager.CurrentLanguage));
                    }
                    for (int i = 0; i < names.Length; i++) if (names[i].activeSelf) L("  active label #" + i + " '" + names[i].name + "' text='" + names[i].GetComponentInChildren<TMP_Text>(true).text + "'");
                    break;
                }
            }
            catch (Exception e) { L("settings test failed: " + e); }
            if (LocalizationManager.CurrentLanguage != langName) LocalizationManager.CurrentLanguage = langName;
            yield return new WaitForSecondsRealtime(1f);
            // ---- D) game fonts survey ----
            var fonts = new List<TMP_FontAsset>();
            foreach (var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (f == null || f.name.StartsWith("RubiniteArabic")) continue;
                string sh = f.material != null && f.material.shader != null ? f.material.shader.name : "?";
                L("font '" + f.name + "' mode=" + f.atlasPopulationMode + " render=" + f.atlasRenderMode + " shader=" + sh);
                if (f.atlasPopulationMode == AtlasPopulationMode.Static || true) fonts.Add(f);
            }
            // ---- canvas ----
            var cgo = new GameObject("ARTestCanvas"); DontDestroyOnLoad(cgo);
            var cv = cgo.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 32000;
            cgo.AddComponent<CanvasScaler>();
            var bg = new GameObject("bg", typeof(RectTransform), typeof(Image)); bg.transform.SetParent(cgo.transform, false);
            var br = bg.GetComponent<RectTransform>(); br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.07f, 0.05f, 0.1f, 1f);
            var map = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(Path.Combine(dir, "ar_display.json")));
            if (File.ReadAllText(Path.Combine(dir, "selftest.flag")).StartsWith("@LOWRES"))
            {
                // emulate the game's pixel-perfect UI: render at 480x270 then upscale with point filtering
                var rtex = new RenderTexture(480, 270, 0) { filterMode = FilterMode.Point };
                var camGO = new GameObject("lowcam"); DontDestroyOnLoad(camGO);
                var cam = camGO.AddComponent<Camera>(); cam.targetTexture = rtex; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.16f, 0.14f, 0.15f);
                cam.cullingMask = 1 << 31; cam.orthographic = true; cam.depth = -50;
                var lc = new GameObject("LowCanvas"); lc.layer = 31; DontDestroyOnLoad(lc);
                var lcv = lc.AddComponent<Canvas>(); lcv.renderMode = RenderMode.ScreenSpaceCamera; lcv.worldCamera = cam; lcv.planeDistance = 1;
                var lterms = new List<string>();
                foreach (var l0 in File.ReadAllLines(Path.Combine(dir, "selftest.flag"))) { var l1 = l0.Trim(); if (l1.Length > 0 && map.ContainsKey(l1)) lterms.Add(l1); }
                int[] lsizes = { 10, 12, 14, 16 };
                for (int c = 0; c < lsizes.Length; c++)
                {
                    float yy = -6;
                    foreach (var term in lterms)
                    {
                        var g = new GameObject("t"); g.layer = 31; g.transform.SetParent(lc.transform, false);
                        var tx = g.AddComponent<TextMeshProUGUI>(); tx.fontSize = lsizes[c]; tx.color = Color.white; tx.alignment = TextAlignmentOptions.TopLeft; tx.enableWordWrapping = false;
                        var r = tx.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(110, 20); r.anchoredPosition = new Vector2(4 + c * 118, yy);
                        tx.text = map[term]; yy -= lsizes[c] + 5;
                    }
                }
                var ov = new GameObject("LowView"); ov.transform.SetParent(cgo.transform, false);
                var ri = ov.AddComponent<RawImage>(); ri.texture = rtex; var rr = ri.rectTransform; rr.anchorMin = rr.anchorMax = new Vector2(0, 1); rr.pivot = new Vector2(0, 1); rr.sizeDelta = new Vector2(1920, 1080); rr.anchoredPosition = Vector2.zero;
                yield return new WaitForSecondsRealtime(2f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "selftest.png"));
                yield return new WaitForSecondsRealtime(2f);
                L("lowres done"); Application.Quit(); yield break;
            }
            float y = -10;
            Func<TMP_FontAsset, string, float, TMP_Text> line = (fa, s, w) =>
            {
                var tgo = new GameObject("t"); tgo.transform.SetParent(cgo.transform, false);
                var t = tgo.AddComponent<TextMeshProUGUI>(); if (fa != null) t.font = fa;
                t.fontSize = 22; t.color = new Color(0.95f, 0.9f, 0.8f); t.enableWordWrapping = true; t.alignment = TextAlignmentOptions.TopLeft;
                var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
                rt.sizeDelta = new Vector2(w, 60); rt.anchoredPosition = new Vector2(30, y);
                t.text = s; t.ForceMeshUpdate(); float h = Mathf.Max(40, t.preferredHeight); rt.sizeDelta = new Vector2(w, h); y -= h + 8; return t;
            };
            // ---- small-size legibility grid: same short terms at the sizes the game UI really uses ----
            var terms = new List<string>();
            foreach (var term0 in File.ReadAllLines(Path.Combine(dir, "selftest.flag"))) { var term = term0.Trim(); if (term.Length > 0 && map.ContainsKey(term)) terms.Add(term); }
            int[] sizes = { 14, 16, 18, 22 };
            float baseY = y;
            for (int c = 0; c < sizes.Length; c++)
            {
                float yy = baseY;
                foreach (var term in terms)
                {
                    var tgo = new GameObject("t"); tgo.transform.SetParent(cgo.transform, false);
                    var tt = tgo.AddComponent<TextMeshProUGUI>(); tt.fontSize = sizes[c]; tt.color = new Color(0.95f, 0.9f, 0.8f); tt.alignment = TextAlignmentOptions.TopLeft; tt.enableWordWrapping = false;
                    var rt = tt.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
                    rt.sizeDelta = new Vector2(360, 40); rt.anchoredPosition = new Vector2(30 + c * 380, yy);
                    tt.text = map[term]; yy -= sizes[c] + 22;
                }
            }
            y = baseY - terms.Count * 40 - 20;
            // ---- A) dialogue-style TextAnimator typewriter (real tagged line) ----
            var dgo = new GameObject("dlg"); dgo.transform.SetParent(cgo.transform, false);
            var dt = dgo.AddComponent<TextMeshProUGUI>(); dt.fontSize = 34; dt.color = Color.white; dt.enableWordWrapping = true; dt.alignment = TextAlignmentOptions.TopLeft; dt.richText = true;
            var drt = dt.rectTransform; drt.anchorMin = drt.anchorMax = new Vector2(0, 1); drt.pivot = new Vector2(0, 1); drt.sizeDelta = new Vector2(900, 200); drt.anchoredPosition = new Vector2(30, y);
            dgo.AddComponent<TextAnimator>(); var player = dgo.AddComponent<TextAnimatorPlayer>();
            string dlg = map["DialogueMira/Dialogue_Mira_D3_Library_MiraGetBook_1_05"] + " " + map["DialogueMira/Dialogue_Mira_D4_Library_ReadBookWithMira_1_01"];
            player.ShowText(dlg);
            L("typewriter started: rtl(at start)=" + dt.isRightToLeftText);
            yield return new WaitForSecondsRealtime(0.9f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "selftest_mid.png"));
            L("mid: rtl=" + dt.isRightToLeftText + " visible=" + dt.maxVisibleCharacters + "/" + dt.textInfo.characterCount);
            yield return new WaitForSecondsRealtime(9f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "selftest.png"));
            yield return new WaitForSecondsRealtime(1.5f);
            L("end: rtl=" + dt.isRightToLeftText + " worst sweep ms=" + Driver.WorstSweepMs.ToString("F2"));
            L("done");
            Application.Quit();
        }
    }
}
#endif
