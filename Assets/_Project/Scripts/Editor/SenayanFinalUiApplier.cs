using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Senayan.EditorTools
{
    /// <summary>
    /// Menerapkan seluruh 10 layar FINAL ACC Hi-Fi UI (Opsi A + Reveal Asimetris + Buku Utang)
    /// ke Canvas di Main.unity. HANYA menyentuh UI di dalam Canvas (0 perubahan ke karakter/background/audio).
    /// </summary>
    public static class SenayanFinalUiApplier
    {
        private static readonly Color ColCream     = Hex("#F6EFE2");
        private static readonly Color ColCreamDark = Hex("#EADEC9");
        private static readonly Color ColNavy      = Hex("#243248");
        private static readonly Color ColNavyDeep  = Hex("#172234");
        private static readonly Color ColOrange    = Hex("#E8743B");
        private static readonly Color ColBrown     = Hex("#3B2B23");
        private static readonly Color ColYellow    = Hex("#F6C96E");
        private static readonly Color ColOcean     = Hex("#235D8A");
        private static readonly Color ColRed       = Hex("#DF4C41");
        private static readonly Color ColScrim     = new Color(0.09f, 0.133f, 0.204f, 0.78f);

        private const string FontDisplayPath = "Assets/_Project/Fonts/Silkscreen-Bold.ttf";
        private const string FontDisplayRegPath = "Assets/_Project/Fonts/Silkscreen-Regular.ttf";
        private const string FontBodyPath = "Assets/_Project/Fonts/PixelifySans.ttf";

        [MenuItem("Senayan/Fase 2 - Apply FINAL ACC Hi-Fi UI (10 Layar, UI Only)", false, 25)]
        public static void ApplyFinalAccUi()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Senayan Final UI", "Matikan Play Mode dulu (klik ▶) sebelum menjalankan applier.", "OK");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            Canvas canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            if (!scene.IsValid() || canvas == null)
            {
                EditorUtility.DisplayDialog("Senayan Final UI", "Pastikan scene Main.unity terbuka dan memiliki Canvas.", "OK");
                return;
            }

            Font fontDisplay = AssetDatabase.LoadAssetAtPath<Font>(FontDisplayPath)
                               ?? AssetDatabase.LoadAssetAtPath<Font>(FontDisplayRegPath);
            Font fontBody = AssetDatabase.LoadAssetAtPath<Font>(FontBodyPath) ?? fontDisplay;
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Senayan - Apply FINAL ACC Hi-Fi UI (UI Only)");
            int undoGroup = Undo.GetCurrentGroup();

            Transform c = canvas.transform;

            // 1. S-02 TitlePanel
            StyleTitlePanel(c, fontDisplay, fontBody, uiSprite);

            // 2. S-03 SettingsPanel & S-04 PauseOverlay
            StyleSettingsAndPause(c, fontDisplay, fontBody, uiSprite);

            // 3. S-06a HUD Mancing (DayHud, PauseButton, Hud, BaitHud, BoxWedge, GoDock, Zone) + TutorialPanel
            StyleHudS06AndTutorial(c, fontDisplay, fontBody, uiSprite);

            // 4. S-06b Minigame Panels (Depth, Reel, Rhythm) + Asymmetrical Catch Reveal (CatchPopup)
            StyleMinigamesAndAsymmetricalCatchPopup(c, fontDisplay, fontBody, uiSprite);

            // 5. S-07 IceBoxPanel
            StyleIceBoxPanel(c, fontDisplay, fontBody, uiSprite);

            // 6. S-08 NotaPanel
            StyleNotaPanel(c, fontDisplay, fontBody, uiSprite);

            // 7. S-09 / S-11 DockPanel (TabGroup 2-Tab)
            ApplyDockPanelTabGroup(c, fontDisplay, fontBody, uiSprite);

            // 8. S-10 SetoranPanel (Buku Utang 2-Page Spread)
            StyleSetoranBukuUtang(c, fontDisplay, fontBody, uiSprite);

            // 9. S-12 EndPanel
            StyleEndPanel(c, fontDisplay, fontBody, uiSprite);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);

            Debug.Log("[SenayanFinalUiApplier] Semua 10 layar FINAL ACC Hi-Fi UI berhasil diterapkan ke Canvas (0 perubahan ke karakter/background).");
            EditorUtility.DisplayDialog(
                "FINAL ACC Hi-Fi UI Selesai!",
                "Seluruh 10 layar UI di Canvas sudah di-upgrade mengikuti FINAL ACC Figma (tanpa menyentuh karakter & background):\n" +
                "• S-02 Menu Utama, S-03 Pengaturan, S-04 Pause\n" +
                "• S-06a HUD Mancing (0 overlap PauseButton) + TutorialPanel\n" +
                "• S-06b Minigame + Reveal Ikan Asimetris (dengan sprite ikan!)\n" +
                "• S-07 Box Es, S-08 Nota, S-09/11 Warung Dermaga (2-Tab)\n" +
                "• S-10 Setoran Buku Utang (2 halaman), S-12 Hasil Akhir\n\n" +
                "Tekan Ctrl+S untuk menyimpan scene, lalu klik Play (▶) untuk review!",
                "Siap!");
        }

        // =====================================================================
        // 1. S-02 TITLE PANEL — 100% MENGIKUTI FIGMA FINAL 01 / S-02 MENU UTAMA
        // =====================================================================
        private static void StyleTitlePanel(Transform c, Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            Transform titleTf = c.Find("TitlePanel");
            if (titleTf == null) return;

            TitleUI titleUI = titleTf.GetComponent<TitleUI>();

            // Matikan Button fullscreen di root TitlePanel supaya klik tidak nyangkut di seluruh layar
            Button rootBtn = titleTf.GetComponent<Button>();
            if (rootBtn != null)
            {
                Undo.RecordObject(rootBtn, "Disable root TitlePanel Button");
                rootBtn.enabled = false;
            }

            // Root transparan tipis agar background scene tetap terlihat di sisi kanan
            Image bg = titleTf.GetComponent<Image>();
            if (bg != null)
            {
                Undo.RecordObject(bg, "Style TitlePanel Bg");
                bg.color = new Color(ColNavyDeep.r, ColNavyDeep.g, ColNavyDeep.b, 0.25f);
            }

            // Selamatkan anak bawaan sebelum membersihkan dekorasi lama
            Transform titleTxt = FindDeep(titleTf, "TitleText");
            Transform hintTxt  = FindDeep(titleTf, "HintText");
            Transform setBtn   = FindDeep(titleTf, "SettingsButton");
            Transform quitBtn  = FindDeep(titleTf, "QuitButton");

            foreach (Transform t in new[] { titleTxt, hintTxt, setBtn, quitBtn })
            {
                if (t != null && t.parent != titleTf) Undo.SetTransformParent(t, titleTf, "Rescue " + t.name);
            }

            DestroyChild(titleTf, "LeftScrim");
            DestroyChild(titleTf, "SubtitlePill");
            DestroyChild(titleTf, "TaglineText");
            DestroyChild(titleTf, "StartButton");

            // Scrim gelap sisi kiri (width 940, anchor left-stretch) sesuai Figma S-02
            GameObject leftScrim = CreateAnchoredBox("LeftScrim", titleTf, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(940f, 0f), new Color(ColNavyDeep.r, ColNavyDeep.g, ColNavyDeep.b, 0.86f), null);
            leftScrim.GetComponent<Image>().raycastTarget = false;
            leftScrim.transform.SetAsFirstSibling();

            // 1) Orange Subtitle Pill ("3 HARI MELUNASI UTANG JURAGAN") — x=140, y=+275
            GameObject pill = CreateLeftAnchoredBox("SubtitlePill", titleTf, new Vector2(140f, 275f), new Vector2(440f, 44f), ColOrange, uiSprite);
            EnsureOutlineAndShadow(pill, ColBrown, 3f, 4f);
            pill.GetComponent<Image>().raycastTarget = false;
            Text pillTxt = CreateFullText("Text", pill.transform, "3 HARI MELUNASI UTANG JURAGAN", fontBody, 19, ColCream, TextAnchor.MiddleCenter);
            pillTxt.raycastTarget = false;

            // 2) Judul Besar "SENAYAN" — kiri x=140, y=+175
            if (titleTxt != null)
            {
                RectTransform rt = (RectTransform)titleTxt;
                Undo.RecordObject(rt, "Layout TitleText");
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(140f, 175f);
                rt.sizeDelta = new Vector2(760f, 130f);
                Text t = titleTxt.GetComponent<Text>();
                if (t != null)
                {
                    t.text = "SENAYAN";
                    StyleText(t, fontDisplay, 102, ColCream, TextAnchor.MiddleLeft);
                    t.raycastTarget = false;
                }
                EnsureOutlineAndShadow(titleTxt.gameObject, ColBrown, 3f, 8f);
                titleTxt.SetAsLastSibling();
            }

            // 3) Tagline — kiri x=140, y=+72
            GameObject tagGo = new GameObject("TaglineText", typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(tagGo, "Create TaglineText");
            tagGo.transform.SetParent(titleTf, false);
            RectTransform tagRt = (RectTransform)tagGo.transform;
            tagRt.anchorMin = tagRt.anchorMax = new Vector2(0f, 0.5f);
            tagRt.pivot = new Vector2(0f, 0.5f);
            tagRt.anchoredPosition = new Vector2(140f, 72f);
            tagRt.sizeDelta = new Vector2(680f, 74f);
            Text tagTxt = tagGo.GetComponent<Text>();
            tagTxt.text = "Lempar kail sebelum magrib tiba. Tata hasil tangkapanmu di box es.";
            StyleText(tagTxt, fontBody, 24, ColCreamDark, TextAnchor.UpperLeft);
            tagTxt.raycastTarget = false;

            // 4) Primary StartButton ("MULAI MELAUT") — oranye 420x80 di x=140, y=-48
            GameObject startGo = CreateLeftAnchoredBox("StartButton", titleTf, new Vector2(140f, -48f), new Vector2(420f, 80f), ColOrange, uiSprite);
            Button startBtn = startGo.AddComponent<Button>();
            startBtn.targetGraphic = startGo.GetComponent<Image>();
            EnsureOutlineAndShadow(startGo, ColBrown, 4f, 6f);
            Text startTxt = CreateFullText("Text", startGo.transform, "MULAI MELAUT", fontDisplay, 28, ColCream, TextAnchor.MiddleCenter);
            startTxt.raycastTarget = false;

            if (titleUI != null) WireRef(titleUI, "startButton", startBtn);

            // 5) Secondary Buttons ("PENGATURAN" & "KELUAR") — x=140 & x=388, y=-138
            if (setBtn != null)
            {
                RectTransform rt = (RectTransform)setBtn;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(140f, -138f);
                rt.sizeDelta = new Vector2(232f, 60f);
                StyleButton(setBtn.gameObject, ColCream, ColNavy, fontDisplay, 19, uiSprite);
                setBtn.SetAsLastSibling();
            }

            if (quitBtn != null)
            {
                RectTransform rt = (RectTransform)quitBtn;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(388f, -138f);
                rt.sizeDelta = new Vector2(172f, 60f);
                StyleButton(quitBtn.gameObject, ColNavy, ColCream, fontDisplay, 19, uiSprite);
                quitBtn.SetAsLastSibling();
            }

            // 6) HintText — kiri bawah x=140, y=-206
            if (hintTxt != null)
            {
                RectTransform rt = (RectTransform)hintTxt;
                Undo.RecordObject(rt, "Layout HintText");
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(140f, -206f);
                rt.sizeDelta = new Vector2(680f, 40f);
                Text t = hintTxt.GetComponent<Text>();
                if (t != null)
                {
                    t.text = "Klik tombol Mulai Melaut untuk masuk ke Dermaga";
                    StyleText(t, fontBody, 20, ColYellow, TextAnchor.MiddleLeft);
                    t.raycastTarget = false;
                }
                hintTxt.SetAsLastSibling();
            }
        }

        private static GameObject CreateLeftAnchoredBox(string name, Transform parent, Vector2 pos, Vector2 size, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            SetImage(go, color, sprite);
            return go;
        }

        // =====================================================================
        // 2. S-03 SETTINGS & S-04 PAUSE
        // =====================================================================
        private static void StyleSettingsAndPause(Transform c, Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            Transform settings = c.Find("SettingsPanel");
            if (settings != null)
            {
                Transform card = settings.Find("Card");
                if (card != null)
                {
                    SetImage(card.gameObject, ColCream, uiSprite);
                    EnsureOutlineAndShadow(card.gameObject, ColBrown, 5f, 9f);
                }
            }

            Transform pauseOverlay = c.Find("PauseOverlay");
            if (pauseOverlay != null)
            {
                foreach (string sub in new[] { "PausePanel", "ControlsPanel", "ConfirmPanel" })
                {
                    Transform p = pauseOverlay.Find(sub);
                    if (p != null)
                    {
                        SetImage(p.gameObject, ColCream, uiSprite);
                        EnsureOutlineAndShadow(p.gameObject, ColBrown, 5f, 9f);
                    }
                }
            }
        }

        // =====================================================================
        // 3. S-06a HUD MANCING + TUTORIAL PANEL
        // =====================================================================
        private static void StyleHudS06AndTutorial(Transform c, Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            // DayHud (kiri atas: 24, -24, 440x114) — 100% FIGMA + JAM WAKTU BERPUTAR (RADIAL) DI KANAN!
            Transform dayHud = c.Find("DayHud");
            if (dayHud != null)
            {
                DayHudUI dayHudUI = dayHud.GetComponent<DayHudUI>();
                Sprite knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

                Transform dayTf = FindDeep(dayHud, "DayText");
                if (dayTf != null && dayTf.parent != dayHud) Undo.SetTransformParent(dayTf, dayHud, "Rescue DayText");

                DestroyChild(dayHud, "DayTagBg");
                DestroyChild(dayHud, "ClockDialRoot");

                RectTransform rt = (RectTransform)dayHud;
                Undo.RecordObject(rt, "Layout DayHud");
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(24f, -24f);
                rt.sizeDelta = new Vector2(440f, 114f);
                SetImage(dayHud.gameObject, ColNavy, uiSprite);
                EnsureOutlineAndShadow(dayHud.gameObject, ColBrown, 4f, 6f);

                Transform accent = dayHud.Find("Accent");
                if (accent != null)
                {
                    RectTransform art = (RectTransform)accent;
                    art.anchorMin = new Vector2(0f, 0f); art.anchorMax = new Vector2(1f, 0f);
                    art.pivot = new Vector2(0.5f, 0f);
                    art.anchoredPosition = Vector2.zero; art.sizeDelta = new Vector2(0f, 5f);
                    SetImage(accent.gameObject, ColOrange, null);
                }

                // Kiri atas: Jam besar "14.30" (Silkscreen Bold 34px)
                Transform clockTf = dayHud.Find("ClockText");
                if (clockTf != null)
                {
                    RectTransform crt = (RectTransform)clockTf;
                    crt.anchorMin = crt.anchorMax = new Vector2(0f, 1f);
                    crt.pivot = new Vector2(0f, 1f);
                    crt.anchoredPosition = new Vector2(20f, -12f);
                    crt.sizeDelta = new Vector2(158f, 46f);
                    StyleText(clockTf.GetComponent<Text>(), fontDisplay, 34, ColCream, TextAnchor.MiddleLeft);
                }

                // Pill oranye "HARI 1/3" tepat di kanan jam (sesuai Figma S-06a!)
                GameObject dayTag = new GameObject("DayTagBg", typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(dayTag, "Create DayTagBg");
                dayTag.transform.SetParent(dayHud, false);
                RectTransform dtagRt = (RectTransform)dayTag.transform;
                dtagRt.anchorMin = dtagRt.anchorMax = new Vector2(0f, 1f);
                dtagRt.pivot = new Vector2(0f, 1f);
                dtagRt.anchoredPosition = new Vector2(186f, -16f);
                dtagRt.sizeDelta = new Vector2(132f, 36f);
                SetImage(dayTag, ColOrange, uiSprite);
                EnsureOutlineAndShadow(dayTag, ColBrown, 2f, 0f);
                dayTag.GetComponent<Image>().raycastTarget = false;

                if (dayTf != null)
                {
                    Undo.SetTransformParent(dayTf, dayTag.transform, "Move DayText");
                    RectTransform drt = (RectTransform)dayTf;
                    drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one;
                    drt.offsetMin = drt.offsetMax = Vector2.zero;
                    StyleText(dayTf.GetComponent<Text>(), fontBody, 18, ColCream, TextAnchor.MiddleCenter);
                }

                // Baris kedua: Utang Rp300.000
                Transform debtLbl = dayHud.Find("DebtLabel");
                if (debtLbl != null)
                {
                    RectTransform dlrt = (RectTransform)debtLbl;
                    dlrt.anchorMin = dlrt.anchorMax = new Vector2(0f, 1f);
                    dlrt.pivot = new Vector2(0f, 1f);
                    dlrt.anchoredPosition = new Vector2(20f, -66f);
                    dlrt.sizeDelta = new Vector2(80f, 28f);
                    StyleText(debtLbl.GetComponent<Text>(), fontBody, 19, ColCreamDark, TextAnchor.MiddleLeft);
                }

                Transform debtTxt = dayHud.Find("DebtText");
                if (debtTxt != null)
                {
                    RectTransform dtrt = (RectTransform)debtTxt;
                    dtrt.anchorMin = dtrt.anchorMax = new Vector2(0f, 1f);
                    dtrt.pivot = new Vector2(0f, 1f);
                    dtrt.anchoredPosition = new Vector2(104f, -66f);
                    dtrt.sizeDelta = new Vector2(218f, 28f);
                    StyleText(debtTxt.GetComponent<Text>(), fontBody, 21, ColYellow, TextAnchor.MiddleLeft);
                }

                // Matikan TimeBar horizontal lama (yang bocor keluar)
                Transform oldTimeBar = dayHud.Find("TimeBar");
                if (oldTimeBar != null) oldTimeBar.gameObject.SetActive(false);

                // JAM WAKTU BERPUTAR (RADIAL 360) di sisi kanan DayHud (78x78)
                GameObject dialRoot = new GameObject("ClockDialRoot", typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(dialRoot, "Create ClockDialRoot");
                dialRoot.transform.SetParent(dayHud, false);
                RectTransform dialRt = (RectTransform)dialRoot.transform;
                dialRt.anchorMin = dialRt.anchorMax = new Vector2(1f, 0.5f);
                dialRt.pivot = new Vector2(1f, 0.5f);
                dialRt.anchoredPosition = new Vector2(-18f, 2f);
                dialRt.sizeDelta = new Vector2(78f, 78f);
                Image ringImg = dialRoot.GetComponent<Image>();
                ringImg.sprite = knobSprite;
                ringImg.color = ColBrown;
                ringImg.raycastTarget = false;
                EnsureOutlineAndShadow(dialRoot, ColCreamDark, 2f, 0f);

                // Inner dark face
                GameObject dialBg = new GameObject("ClockDialBg", typeof(RectTransform), typeof(Image));
                dialBg.transform.SetParent(dialRoot.transform, false);
                RectTransform dbgRt = (RectTransform)dialBg.transform;
                dbgRt.anchorMin = dbgRt.anchorMax = new Vector2(0.5f, 0.5f);
                dbgRt.sizeDelta = new Vector2(66f, 66f);
                Image dbgImg = dialBg.GetComponent<Image>();
                dbgImg.sprite = knobSprite;
                dbgImg.color = ColNavyDeep;
                dbgImg.raycastTarget = false;

                // Radial360 Fill (berputar searah jarum jam dari 12:00)
                GameObject dialFill = new GameObject("ClockDialFill", typeof(RectTransform), typeof(Image));
                dialFill.transform.SetParent(dialRoot.transform, false);
                RectTransform dfRt = (RectTransform)dialFill.transform;
                dfRt.anchorMin = dfRt.anchorMax = new Vector2(0.5f, 0.5f);
                dfRt.sizeDelta = new Vector2(64f, 64f);
                Image dfImg = dialFill.GetComponent<Image>();
                dfImg.sprite = knobSprite;
                dfImg.color = ColYellow;
                dfImg.type = Image.Type.Filled;
                dfImg.fillMethod = Image.FillMethod.Radial360;
                dfImg.fillOrigin = (int)Image.Origin360.Top;
                dfImg.fillClockwise = true;
                dfImg.fillAmount = 0f;
                dfImg.raycastTarget = false;

                // Jarum jam berputar (Pivot bawah tengah = poros putar di tengah jam!)
                GameObject handGo = new GameObject("ClockHand", typeof(RectTransform), typeof(Image));
                handGo.transform.SetParent(dialRoot.transform, false);
                RectTransform hRt = (RectTransform)handGo.transform;
                hRt.anchorMin = hRt.anchorMax = new Vector2(0.5f, 0.5f);
                hRt.pivot = new Vector2(0.5f, 0f);
                hRt.anchoredPosition = Vector2.zero;
                hRt.sizeDelta = new Vector2(4f, 26f);
                Image hImg = handGo.GetComponent<Image>();
                hImg.color = ColCream;
                hImg.raycastTarget = false;

                // Titik tengah jam
                GameObject dotGo = new GameObject("ClockCenterDot", typeof(RectTransform), typeof(Image));
                dotGo.transform.SetParent(dialRoot.transform, false);
                RectTransform dotRt = (RectTransform)dotGo.transform;
                dotRt.anchorMin = dotRt.anchorMax = new Vector2(0.5f, 0.5f);
                dotRt.sizeDelta = new Vector2(10f, 10f);
                Image dotImg = dotGo.GetComponent<Image>();
                dotImg.sprite = knobSprite;
                dotImg.color = ColCream;
                dotImg.raycastTarget = false;

                if (dayHudUI != null)
                {
                    WireRef(dayHudUI, "timeFill", null);
                    WireRef(dayHudUI, "timeFillImage", null);
                    WireRef(dayHudUI, "clockDialFill", dfImg);
                    WireRef(dayHudUI, "clockHand", hRt);
                }
            }

            // HAPUS tombol [Esc] Pause di kiri atas sesuai instruksi user!
            DestroyChild(c, "PauseButton");
            PauseMenuUI pauseUI = Object.FindFirstObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
            if (pauseUI != null) WireRef(pauseUI, "hudPauseButton", null);

            // Hud (kanan atas: -24, -24, 380x92)
            Transform hud = c.Find("Hud");
            if (hud != null)
            {
                RectTransform rt = (RectTransform)hud;
                Undo.RecordObject(rt, "Layout Hud");
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-24f, -24f);
                rt.sizeDelta = new Vector2(380f, 92f);
                SetImage(hud.gameObject, ColNavy, uiSprite);
                EnsureOutlineAndShadow(hud.gameObject, ColBrown, 4f, 6f);

                Transform accent = hud.Find("Accent");
                if (accent != null)
                {
                    RectTransform art = (RectTransform)accent;
                    art.anchorMin = new Vector2(0f, 0f); art.anchorMax = new Vector2(1f, 0f);
                    art.pivot = new Vector2(0.5f, 0f);
                    art.anchoredPosition = Vector2.zero; art.sizeDelta = new Vector2(0f, 5f);
                    SetImage(accent.gameObject, ColOrange, null);
                }

                Transform moneyTxt = hud.Find("MoneyText");
                if (moneyTxt != null)
                {
                    RectTransform mrt = (RectTransform)moneyTxt;
                    mrt.anchorMin = Vector2.zero; mrt.anchorMax = Vector2.one;
                    mrt.offsetMin = new Vector2(20f, 12f); mrt.offsetMax = new Vector2(-20f, -10f);
                    StyleText(moneyTxt.GetComponent<Text>(), fontDisplay, 32, ColCream, TextAnchor.MiddleRight);
                }
            }

            // BaitHud (kiri bawah: 24, 24, 764x78) — TATA ULANG SEMUA ANAK (0% overlap!)
            Transform baitHud = c.Find("BaitHud");
            if (baitHud != null)
            {
                RectTransform rt = (RectTransform)baitHud;
                Undo.RecordObject(rt, "Layout BaitHud");
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(24f, 24f);
                rt.sizeDelta = new Vector2(764f, 78f);
                SetImage(baitHud.gameObject, ColNavy, uiSprite);
                EnsureOutlineAndShadow(baitHud.gameObject, ColBrown, 4f, 6f);

                Transform accent = baitHud.Find("Accent");
                if (accent != null)
                {
                    RectTransform art = (RectTransform)accent;
                    art.anchorMin = new Vector2(0f, 1f); art.anchorMax = new Vector2(1f, 1f);
                    art.pivot = new Vector2(0.5f, 1f);
                    art.anchoredPosition = Vector2.zero; art.sizeDelta = new Vector2(0f, 5f);
                    SetImage(accent.gameObject, ColYellow, null);
                }

                // Perkecil selectedScale BaitHudUI ke 1.06 supaya tidak menabrak tombol sebelah saat dipilih
                BaitHudUI baitUI = baitHud.GetComponent<BaitHudUI>();
                if (baitUI != null)
                {
                    SerializedObject bso = new SerializedObject(baitUI);
                    SerializedProperty sp = bso.FindProperty("selectedScale");
                    if (sp != null) { sp.floatValue = 1.06f; bso.ApplyModifiedProperties(); EditorUtility.SetDirty(baitUI); }
                }

                // TackleText di zona kiri [16..234] dengan background pill gelap
                Transform tackleTxt = FindDeep(baitHud, "TackleText");
                if (tackleTxt != null) Undo.SetTransformParent(tackleTxt, baitHud, "Rescue TackleText");
                DestroyChild(baitHud, "TacklePillBg");

                GameObject pillBg = CreateAnchoredBox("TacklePillBg", baitHud, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(16f, -24f), new Vector2(236f, 22f), ColBrown, uiSprite);
                pillBg.GetComponent<Image>().raycastTarget = false;

                if (tackleTxt != null)
                {
                    Undo.SetTransformParent(tackleTxt, pillBg.transform, "Move TackleText");
                    RectTransform trt = (RectTransform)tackleTxt;
                    trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
                    trt.offsetMin = new Vector2(10f, 0f); trt.offsetMax = new Vector2(-10f, 0f);
                    StyleText(tackleTxt.GetComponent<Text>(), fontDisplay, 16, ColYellow, TextAnchor.MiddleCenter);
                }

                // 3 tombol umpan berjejer rapi di kanan TacklePillBg (x=252, 418, 588) — 0% overlap!
                (string name, float x, float w, Color bg, Color fg)[] baitSpecs =
                {
                    ("BaitButton_0", 252f, 150f, ColCream, ColBrown),
                    ("BaitButton_1", 418f, 156f, ColOrange, ColCream),
                    ("BaitButton_2", 590f, 156f, ColYellow, ColBrown),
                };
                foreach (var (bName, bx, bw, bBg, bFg) in baitSpecs)
                {
                    Transform bTf = baitHud.Find(bName);
                    if (bTf == null) continue;
                    RectTransform brt = (RectTransform)bTf;
                    Undo.RecordObject(brt, "Layout " + bName);
                    brt.anchorMin = brt.anchorMax = new Vector2(0f, 0.5f);
                    brt.pivot = new Vector2(0.5f, 0.5f);
                    brt.anchoredPosition = new Vector2(bx + bw * 0.5f, -2f);
                    brt.sizeDelta = new Vector2(bw, 48f);
                    brt.localScale = Vector3.one;
                    StyleButton(bTf.gameObject, bBg, bFg, fontBody, 18, uiSprite);
                }
            }

            // BoxWedge (kanan bawah: -24, 24, 360x78) — TATA ULANG SEMUA ANAK (0% overlap!)
            Transform boxWedge = c.Find("BoxWedge");
            if (boxWedge != null)
            {
                RectTransform rt = (RectTransform)boxWedge;
                Undo.RecordObject(rt, "Layout BoxWedge");
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-24f, 24f);
                rt.sizeDelta = new Vector2(360f, 78f);
                SetImage(boxWedge.gameObject, ColOcean, uiSprite);
                EnsureOutlineAndShadow(boxWedge.gameObject, ColBrown, 4f, 6f);

                Transform accent = boxWedge.Find("Accent");
                if (accent != null)
                {
                    RectTransform art = (RectTransform)accent;
                    art.anchorMin = new Vector2(0f, 1f); art.anchorMax = new Vector2(1f, 1f);
                    art.pivot = new Vector2(0.5f, 1f);
                    art.anchoredPosition = Vector2.zero; art.sizeDelta = new Vector2(0f, 5f);
                    SetImage(accent.gameObject, ColYellow, null);
                }

                // Kiri atas: Label "BOX ES"
                Transform lbl = boxWedge.Find("Label");
                if (lbl != null)
                {
                    RectTransform lrt = (RectTransform)lbl;
                    Undo.RecordObject(lrt, "Layout BoxWedge Label");
                    lrt.anchorMin = lrt.anchorMax = new Vector2(0f, 1f);
                    lrt.pivot = new Vector2(0f, 1f);
                    lrt.anchoredPosition = new Vector2(18f, -12f);
                    lrt.sizeDelta = new Vector2(165f, 24f);
                    StyleText(lbl.GetComponent<Text>(), fontDisplay, 16, ColCream, TextAnchor.MiddleLeft);
                }

                // Kiri bawah: BoxText "0/12"
                Transform boxTxt = boxWedge.Find("BoxText");
                if (boxTxt != null)
                {
                    RectTransform btrt = (RectTransform)boxTxt;
                    Undo.RecordObject(btrt, "Layout BoxWedge BoxText");
                    btrt.anchorMin = btrt.anchorMax = new Vector2(0f, 0f);
                    btrt.pivot = new Vector2(0f, 0f);
                    btrt.anchoredPosition = new Vector2(18f, 10f);
                    btrt.sizeDelta = new Vector2(165f, 28f);
                    StyleText(boxTxt.GetComponent<Text>(), fontDisplay, 20, ColYellow, TextAnchor.MiddleLeft);
                }

                // Kanan: BoxOpenButton ("Buka [I]") — terpisah total dari teks kiri!
                Transform openBtn = boxWedge.Find("BoxOpenButton");
                if (openBtn != null)
                {
                    RectTransform ort = (RectTransform)openBtn;
                    Undo.RecordObject(ort, "Layout BoxOpenButton");
                    ort.anchorMin = ort.anchorMax = new Vector2(1f, 0.5f);
                    ort.pivot = new Vector2(1f, 0.5f);
                    ort.anchoredPosition = new Vector2(-14f, -2f);
                    ort.sizeDelta = new Vector2(154f, 48f);
                    StyleButton(openBtn.gameObject, ColOrange, ColCream, fontBody, 19, uiSprite);
                }
            }

            // GoDockButton & ZoneButton (stacked cleanly above BoxWedge, lebar 290 agar teks tidak sempit)
            Transform goDock = c.Find("GoDockButton");
            if (goDock != null)
            {
                RectTransform rt = (RectTransform)goDock;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-24f, 116f);
                rt.sizeDelta = new Vector2(290f, 52f);
                StyleButton(goDock.gameObject, ColOrange, ColCream, fontDisplay, 18, uiSprite);
            }

            Transform zoneBtn = c.Find("ZoneButton");
            if (zoneBtn != null)
            {
                RectTransform rt = (RectTransform)zoneBtn;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-24f, 180f);
                rt.sizeDelta = new Vector2(290f, 48f);
                StyleButton(zoneBtn.gameObject, ColNavy, ColCream, fontBody, 18, uiSprite);
            }

            // TutorialPanel (CoachMark cream card, 780x186, semua anak ditata ulang 0% overlap!)
            Transform tutPanel = c.Find("TutorialPanel");
            if (tutPanel != null)
            {
                RectTransform trt = (RectTransform)tutPanel;
                Undo.RecordObject(trt, "Layout TutorialPanel");
                trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0f);
                trt.pivot = new Vector2(0.5f, 0f);
                trt.anchoredPosition = new Vector2(0f, 124f);
                trt.sizeDelta = new Vector2(780f, 186f);
                SetImage(tutPanel.gameObject, ColCream, uiSprite);
                EnsureOutlineAndShadow(tutPanel.gameObject, ColBrown, 4f, 7f);

                DestroyChild(tutPanel, "TutorialHeader");
                GameObject tutHead = CreateTopBar("TutorialHeader", tutPanel, 40f, 0f, 0f, ColNavy, null);
                Text thTxt = CreateFullText("HeaderLabel", tutHead.transform, "PANDUAN MEMANCING", fontDisplay, 18, ColYellow, TextAnchor.MiddleLeft);
                thTxt.rectTransform.offsetMin = new Vector2(22f, 0f);
                thTxt.raycastTarget = false;

                Transform msg = tutPanel.Find("MessageText");
                if (msg != null)
                {
                    RectTransform mrt = (RectTransform)msg;
                    Undo.RecordObject(mrt, "Layout Tutorial MessageText");
                    mrt.anchorMin = Vector2.zero; mrt.anchorMax = Vector2.one;
                    mrt.offsetMin = new Vector2(24f, 60f);
                    mrt.offsetMax = new Vector2(-24f, -48f);
                    StyleText(msg.GetComponent<Text>(), fontBody, 22, ColBrown, TextAnchor.UpperLeft);
                }

                Transform skipBtn = tutPanel.Find("SkipButton");
                if (skipBtn != null)
                {
                    RectTransform srt = (RectTransform)skipBtn;
                    srt.anchorMin = srt.anchorMax = new Vector2(1f, 0f);
                    srt.pivot = new Vector2(1f, 0f);
                    srt.anchoredPosition = new Vector2(-190f, 12f);
                    srt.sizeDelta = new Vector2(138f, 42f);
                    StyleButton(skipBtn.gameObject, ColCreamDark, ColBrown, fontBody, 18, uiSprite);
                }

                Transform nextBtn = tutPanel.Find("NextButton");
                if (nextBtn != null)
                {
                    RectTransform nrt = (RectTransform)nextBtn;
                    nrt.anchorMin = nrt.anchorMax = new Vector2(1f, 0f);
                    nrt.pivot = new Vector2(1f, 0f);
                    nrt.anchoredPosition = new Vector2(-22f, 12f);
                    nrt.sizeDelta = new Vector2(154f, 42f);
                    StyleButton(nextBtn.gameObject, ColOrange, ColCream, fontDisplay, 17, uiSprite);
                }
            }
        }

        // =====================================================================
        // 4. S-06b MINIGAMES (SLIM REEL PANEL) + ATOMIC CATCH REVEAL + SMALL ALERT
        // =====================================================================
        private static void StyleMinigamesAndAsymmetricalCatchPopup(Transform c, Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            foreach (string panelName in new[] { "DepthPanel", "ReelPanel", "RhythmPanel" })
            {
                Transform p = c.Find(panelName);
                if (p == null) continue;
                SetImage(p.gameObject, ColNavy, uiSprite);
                EnsureOutlineAndShadow(p.gameObject, ColBrown, 4f, 7f);
            }

            // SLIM REEL PANEL (ramping 236x500 & posisi persis menggantikan DepthPanel di kanan: -200, 40!)
            Transform reelTf = c.Find("ReelPanel");
            if (reelTf != null)
            {
                RectTransform rrt = (RectTransform)reelTf;
                Undo.RecordObject(rrt, "Slim & Align ReelPanel");
                rrt.anchorMin = rrt.anchorMax = new Vector2(1f, 0.5f);
                rrt.pivot = new Vector2(0.5f, 0.5f);
                rrt.anchoredPosition = new Vector2(-200f, 40f);
                rrt.sizeDelta = new Vector2(236f, 500f);

                Transform titleTf = reelTf.Find("TitleText");
                if (titleTf != null)
                {
                    RectTransform trt = (RectTransform)titleTf;
                    trt.anchorMin = trt.anchorMax = new Vector2(0f, 1f);
                    trt.pivot = new Vector2(0f, 1f);
                    trt.anchoredPosition = new Vector2(18f, -14f);
                    trt.sizeDelta = new Vector2(200f, 32f);
                    StyleText(titleTf.GetComponent<Text>(), fontDisplay, 18, ColCream, TextAnchor.MiddleLeft);
                }

                // 4 TierPips rapi di bawah TitleText
                for (int i = 1; i <= 4; i++)
                {
                    Transform pip = reelTf.Find("TierPip" + i);
                    if (pip == null) continue;
                    RectTransform prt = (RectTransform)pip;
                    prt.anchorMin = prt.anchorMax = new Vector2(0f, 1f);
                    prt.pivot = new Vector2(0f, 1f);
                    prt.anchoredPosition = new Vector2(18f + (i - 1) * 26f, -50f);
                    prt.sizeDelta = new Vector2(20f, 10f);
                }

                // CatchBar ramping (16x316) — JAGA Pivot Y = 0 pada Fill!
                Transform catchBar = reelTf.Find("CatchBar");
                if (catchBar != null)
                {
                    RectTransform cbrt = (RectTransform)catchBar;
                    cbrt.anchorMin = cbrt.anchorMax = new Vector2(0f, 0f);
                    cbrt.pivot = new Vector2(0f, 0f);
                    cbrt.anchoredPosition = new Vector2(20f, 92f);
                    cbrt.sizeDelta = new Vector2(16f, 316f);

                    Transform fill = catchBar.Find("Fill");
                    if (fill != null)
                    {
                        RectTransform cbFillRt = (RectTransform)fill;
                        cbFillRt.anchorMin = Vector2.zero; cbFillRt.anchorMax = Vector2.one;
                        cbFillRt.pivot = new Vector2(0.5f, 0f);
                        cbFillRt.offsetMin = cbFillRt.offsetMax = Vector2.zero;
                    }
                }

                // Track ramping (158x316, turun dari 280px!)
                Transform track = reelTf.Find("Track");
                if (track != null)
                {
                    RectTransform tkrt = (RectTransform)track;
                    tkrt.anchorMin = tkrt.anchorMax = new Vector2(0f, 0f);
                    tkrt.pivot = new Vector2(0f, 0f);
                    tkrt.anchoredPosition = new Vector2(54f, 92f);
                    tkrt.sizeDelta = new Vector2(158f, 316f);
                }

                // TensionLabel + TensionBar ramping (192x14) — JAGA Pivot X = 0 pada Fill!
                Transform tensLbl = reelTf.Find("TensionLabel");
                if (tensLbl != null)
                {
                    RectTransform tlrt = (RectTransform)tensLbl;
                    tlrt.anchorMin = tlrt.anchorMax = new Vector2(0f, 0f);
                    tlrt.pivot = new Vector2(0f, 0f);
                    tlrt.anchoredPosition = new Vector2(20f, 62f);
                    tlrt.sizeDelta = new Vector2(196f, 22f);
                    StyleText(tensLbl.GetComponent<Text>(), fontBody, 15, ColYellow, TextAnchor.MiddleLeft);
                }

                Transform tensBar = reelTf.Find("TensionBar");
                if (tensBar != null)
                {
                    RectTransform tbrt = (RectTransform)tensBar;
                    tbrt.anchorMin = tbrt.anchorMax = new Vector2(0f, 0f);
                    tbrt.pivot = new Vector2(0f, 0f);
                    tbrt.anchoredPosition = new Vector2(20f, 42f);
                    tbrt.sizeDelta = new Vector2(192f, 14f);

                    Transform fill = tensBar.Find("Fill");
                    if (fill != null)
                    {
                        RectTransform tbFillRt = (RectTransform)fill;
                        tbFillRt.anchorMin = Vector2.zero; tbFillRt.anchorMax = Vector2.one;
                        tbFillRt.pivot = new Vector2(0f, 0.5f);
                        tbFillRt.offsetMin = tbFillRt.offsetMax = Vector2.zero;
                    }
                }

                Transform hintTf = reelTf.Find("HintText");
                if (hintTf != null)
                {
                    RectTransform hrt = (RectTransform)hintTf;
                    hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0f);
                    hrt.pivot = new Vector2(0.5f, 0f);
                    hrt.anchoredPosition = new Vector2(0f, 12f);
                    hrt.sizeDelta = new Vector2(212f, 24f);
                    StyleText(hintTf.GetComponent<Text>(), fontBody, 15, ColCreamDark, TextAnchor.MiddleCenter);
                }
            }

            // Asymmetrical Diagonal Slash Cut-In on CatchPopup (KHUSUS DAPAT IKAN, FADEOUT 1 KOMPONEN)!
            Transform catchTf = c.Find("CatchPopup");
            if (catchTf == null) return;

            CatchPopupUI catchUI = catchTf.GetComponent<CatchPopupUI>();
            Transform msgTf = FindDeep(catchTf, "MessageText");
            Transform newBadgeTf = FindDeep(catchTf, "NewBadge");

            if (msgTf != null) Undo.SetTransformParent(msgTf, catchTf, "Rescue MessageText");
            if (newBadgeTf != null) Undo.SetTransformParent(newBadgeTf, catchTf, "Rescue NewBadge");

            DestroyChild(catchTf, "SlashCream");
            DestroyChild(catchTf, "SlashOrange");
            DestroyChild(catchTf, "SlashYellow");
            DestroyChild(catchTf, "CutInNavyBody");
            DestroyChild(catchTf, "FishIconFrame");
            DestroyChild(catchTf, "CatchSavedTag");

            RectTransform crt = (RectTransform)catchTf;
            Undo.RecordObject(crt, "Layout Asymmetrical CatchPopup");
            crt.anchorMin = new Vector2(1f, 0f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(1f, 0.5f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(780f, 0f);

            Image rootImg = catchTf.GetComponent<Image>();
            if (rootImg != null)
            {
                Undo.RecordObject(rootImg, "Clear CatchPopup Root Fill");
                rootImg.color = new Color(0f, 0f, 0f, 0f);
                rootImg.raycastTarget = false;
            }

            // Pastikan CatchPopup punya CanvasGroup aktif (fadeout 1 komponen bersamaan!)
            CanvasGroup catchCg = catchTf.GetComponent<CanvasGroup>();
            if (catchCg == null) catchCg = Undo.AddComponent<CanvasGroup>(catchTf.gameObject);
            catchCg.ignoreParentGroups = false;

            // 3 garis slash miring asimetris (-8 derajat) + navy body — semuanya anak langsung CatchPopup
            CreateAngledSlash("SlashCream",    catchTf, -780f, 130f, ColCream,  -8f);
            CreateAngledSlash("SlashOrange",   catchTf, -736f, 110f, ColOrange, -8f);
            CreateAngledSlash("SlashYellow",   catchTf, -708f,  90f, ColYellow, -8f);
            CreateAngledSlash("CutInNavyBody", catchTf, -694f, 920f, ColNavy,   -8f);

            if (newBadgeTf != null)
            {
                RectTransform nrt = (RectTransform)newBadgeTf;
                Undo.RecordObject(nrt, "Layout NewBadge");
                nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0.5f);
                nrt.pivot = new Vector2(0.5f, 0.5f);
                nrt.anchoredPosition = new Vector2(45f, 220f);
                nrt.sizeDelta = new Vector2(170f, 52f);
                newBadgeTf.SetAsLastSibling();
                newBadgeTf.gameObject.SetActive(true);

                // Sinkronkan delay NewBadgeUI dengan timing masuk kapal (1.3s)
                NewBadgeUI nbUI = newBadgeTf.GetComponent<NewBadgeUI>();
                if (nbUI != null)
                {
                    SerializedObject nbSo = new SerializedObject(nbUI);
                    SerializedProperty dProp = nbSo.FindProperty("revealDelay");
                    if (dProp != null) dProp.floatValue = 1.3f;
                    SerializedProperty sProp = nbSo.FindProperty("showDuration");
                    if (sProp != null) sProp.floatValue = 2.2f;
                    nbSo.ApplyModifiedProperties();
                    EditorUtility.SetDirty(nbUI);
                }
            }

            // FishIconFrame + FishIcon
            GameObject frameGo = new GameObject("FishIconFrame", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(frameGo, "Create FishIconFrame");
            frameGo.transform.SetParent(catchTf, false);
            RectTransform frt = (RectTransform)frameGo.transform;
            frt.anchorMin = frt.anchorMax = new Vector2(0.5f, 0.5f);
            frt.pivot = new Vector2(0.5f, 0.5f);
            frt.anchoredPosition = new Vector2(45f, 50f);
            frt.sizeDelta = new Vector2(480f, 220f);
            Image fImg = frameGo.GetComponent<Image>();
            fImg.sprite = uiSprite;
            fImg.type = Image.Type.Sliced;
            fImg.color = ColCream;
            fImg.raycastTarget = false;
            EnsureOutlineAndShadow(frameGo, ColYellow, 4f, 6f);

            GameObject iconGo = new GameObject("FishIcon", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(iconGo, "Create FishIcon");
            iconGo.transform.SetParent(frameGo.transform, false);
            RectTransform irt = (RectTransform)iconGo.transform;
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(28f, 20f); irt.offsetMax = new Vector2(-28f, -20f);
            Image iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconImg.enabled = false;

            if (msgTf != null)
            {
                RectTransform mrt = (RectTransform)msgTf;
                Undo.RecordObject(mrt, "Layout CatchPopup MessageText");
                mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 0.5f);
                mrt.pivot = new Vector2(0.5f, 0.5f);
                mrt.anchoredPosition = new Vector2(45f, -135f);
                mrt.sizeDelta = new Vector2(560f, 120f);
                Text t = msgTf.GetComponent<Text>();
                if (t != null)
                {
                    StyleText(t, fontDisplay, 28, ColCream, TextAnchor.MiddleCenter);
                    t.raycastTarget = false;
                }
                msgTf.SetAsLastSibling();
            }

            // Label kecil "Tersimpan otomatis ke Box Es"
            GameObject savedTag = CreatePanel("CatchSavedTag", catchTf, new Vector2(360f, 44f), new Vector2(45f, -225f), ColNavyDeep, uiSprite);
            savedTag.GetComponent<Image>().raycastTarget = false;
            EnsureOutlineAndShadow(savedTag, ColOrange, 2f, 0f);
            Text stTxt = CreateFullText("Text", savedTag.transform, "Tersimpan otomatis ke Box Es", fontBody, 18, ColCream, TextAnchor.MiddleCenter);
            stTxt.raycastTarget = false;

            // SMALL ALERT TOAST TERPISAH (untuk ikan lepas / putus / terlambat / sampah / umpan hidup)
            DestroyChild(c, "SmallAlertToast");
            GameObject alertGo = new GameObject("SmallAlertToast", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            Undo.RegisterCreatedObjectUndo(alertGo, "Create SmallAlertToast");
            alertGo.transform.SetParent(c, false);
            RectTransform artAlert = (RectTransform)alertGo.transform;
            artAlert.anchorMin = artAlert.anchorMax = new Vector2(0.5f, 1f);
            artAlert.pivot = new Vector2(0.5f, 1f);
            artAlert.anchoredPosition = new Vector2(0f, -32f);
            artAlert.sizeDelta = new Vector2(580f, 60f);
            Image alertImg = alertGo.GetComponent<Image>();
            alertImg.sprite = uiSprite;
            alertImg.type = Image.Type.Sliced;
            alertImg.color = ColNavy;
            alertImg.raycastTarget = false;
            EnsureOutlineAndShadow(alertGo, ColOrange, 3f, 5f);

            CanvasGroup alertCg = alertGo.GetComponent<CanvasGroup>();
            alertCg.alpha = 0f;
            alertCg.interactable = false;
            alertCg.blocksRaycasts = false;

            Text alertTxt = CreateFullText("SmallAlertText", alertGo.transform, "", fontBody, 22, ColCream, TextAnchor.MiddleCenter);
            alertTxt.rectTransform.offsetMin = new Vector2(20f, 6f);
            alertTxt.rectTransform.offsetMax = new Vector2(-20f, -6f);
            alertTxt.raycastTarget = false;

            // Letakkan SmallAlertToast tepat setelah CatchPopup di Hierarchy
            alertGo.transform.SetSiblingIndex(catchTf.GetSiblingIndex() + 1);

            if (catchUI != null)
            {
                WireRef(catchUI, "group", catchCg);
                WireRef(catchUI, "fishIcon", iconImg);
                WireRef(catchUI, "fishIconFrame", frameGo);
                WireRef(catchUI, "smallAlertGroup", alertCg);
                WireRef(catchUI, "smallAlertText", alertTxt);

                SerializedObject cso = new SerializedObject(catchUI);
                SerializedProperty rd = cso.FindProperty("revealDelay");
                if (rd != null) rd.floatValue = 1.3f;
                cso.ApplyModifiedProperties();
                EditorUtility.SetDirty(catchUI);
            }
        }

        private static void CreateAngledSlash(string name, Transform parent, float leftFromRightEdge, float width, Color color, float angleDeg)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(leftFromRightEdge, 0f);
            rt.sizeDelta = new Vector2(width, 1400f);
            rt.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        // =====================================================================
        // 5. S-07 ICE BOX PANEL (FULL REBUILD INNER LAYOUT — 0% OVERLAP)
        // =====================================================================
        private static void StyleIceBoxPanel(Transform c, Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            Transform boxTf = c.Find("IceBoxPanel");
            if (boxTf == null) return;

            // Selamatkan semua anak yang di-wire IceBoxUI sebelum rebuild header
            Transform titleTxt   = FindDeep(boxTf, "TitleText");
            Transform valTxt     = FindDeep(boxTf, "ValueText");
            Transform fillStatus = FindDeep(boxTf, "FillStatus");
            Transform grid       = FindDeep(boxTf, "Grid");
            Transform pendTitle  = FindDeep(boxTf, "PendingTitle");
            Transform pendArea   = FindDeep(boxTf, "PendingArea");
            Transform hintTxt    = FindDeep(boxTf, "HintText");
            Transform autoBtn    = FindDeep(boxTf, "AutoButton");
            Transform discBtn    = FindDeep(boxTf, "DiscardButton");
            Transform closeBtn   = FindDeep(boxTf, "CloseButton");
            Transform tooltip    = FindDeep(boxTf, "Tooltip");

            foreach (Transform t in new[] { titleTxt, valTxt, fillStatus, grid, pendTitle, pendArea, hintTxt, autoBtn, discBtn, closeBtn, tooltip })
            {
                if (t != null && t.parent != boxTf) Undo.SetTransformParent(t, boxTf, "Rescue " + t.name);
            }
            DestroyChild(boxTf, "IceBoxHeader");
            DestroyChild(boxTf, "GridBackdrop");

            RectTransform brt = (RectTransform)boxTf;
            Undo.RecordObject(brt, "Layout IceBoxPanel");
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = Vector2.zero;
            brt.sizeDelta = new Vector2(1280f, 700f);
            SetImage(boxTf.gameObject, ColCream, uiSprite);
            EnsureOutlineAndShadow(boxTf.gameObject, ColBrown, 5f, 10f);

            // Header Navy (top 0..74)
            GameObject header = CreateTopBar("IceBoxHeader", boxTf, 74f, 0f, 0f, ColNavy, null);
            EnsureOutlineAndShadow(header, ColBrown, 3f, 0f);

            if (titleTxt != null)
            {
                Undo.SetTransformParent(titleTxt, header.transform, "Place TitleText");
                RectTransform rt = (RectTransform)titleTxt;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(28f, 0f);
                rt.sizeDelta = new Vector2(360f, 44f);
                StyleText(titleTxt.GetComponent<Text>(), fontDisplay, 26, ColCream, TextAnchor.MiddleLeft);
            }

            if (fillStatus != null)
            {
                Undo.SetTransformParent(fillStatus, header.transform, "Place FillStatus");
                RectTransform rt = (RectTransform)fillStatus;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(280f, 36f);
                Transform pct = fillStatus.Find("FillPercentText");
                if (pct != null) StyleText(pct.GetComponent<Text>(), fontDisplay, 20, ColYellow, TextAnchor.MiddleRight);
            }

            if (valTxt != null)
            {
                Undo.SetTransformParent(valTxt, header.transform, "Place ValueText");
                RectTransform rt = (RectTransform)valTxt;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-28f, 0f);
                rt.sizeDelta = new Vector2(380f, 44f);
                StyleText(valTxt.GetComponent<Text>(), fontBody, 23, ColYellow, TextAnchor.MiddleRight);
            }

            // Left Backdrop + Grid (JAGA Anchor & Pivot (0, 1) pada Grid!)
            GameObject gridBg = CreateAnchoredBox("GridBackdrop", boxTf, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(28f, 28f), new Vector2(676f, -96f), ColNavy, uiSprite);
            gridBg.GetComponent<Image>().raycastTarget = false;
            EnsureOutlineAndShadow(gridBg, ColBrown, 3f, 0f);

            if (grid != null)
            {
                RectTransform grt = (RectTransform)grid;
                Undo.RecordObject(grt, "Layout Grid");
                grt.anchorMin = grt.anchorMax = grt.pivot = new Vector2(0f, 1f);
                grt.anchoredPosition = new Vector2(52f, -120f);
                grid.SetAsLastSibling();
            }

            // Right Column (x=704..1252 -> width 548)
            if (pendTitle != null)
            {
                RectTransform rt = (RectTransform)pendTitle;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(704f, -104f);
                rt.sizeDelta = new Vector2(548f, 36f);
                StyleText(pendTitle.GetComponent<Text>(), fontDisplay, 19, ColOrange, TextAnchor.MiddleLeft);
            }

            if (pendArea != null)
            {
                RectTransform rt = (RectTransform)pendArea;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(704f, -148f);
                rt.sizeDelta = new Vector2(548f, 220f);
                SetImage(pendArea.gameObject, ColCreamDark, uiSprite);
                EnsureOutlineAndShadow(pendArea.gameObject, ColBrown, 3f, 0f);
            }

            if (hintTxt != null)
            {
                RectTransform rt = (RectTransform)hintTxt;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(704f, -388f);
                rt.sizeDelta = new Vector2(548f, 96f);
                StyleText(hintTxt.GetComponent<Text>(), fontBody, 19, ColBrown, TextAnchor.UpperLeft);
            }

            // 3 Tombol Aksi sejajar rapi di kanan bawah (y=32, 0% overlap!)
            if (autoBtn != null)
            {
                RectTransform rt = (RectTransform)autoBtn;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(704f, 32f);
                rt.sizeDelta = new Vector2(216f, 58f);
                StyleButton(autoBtn.gameObject, ColOrange, ColCream, fontDisplay, 17, uiSprite);
            }

            if (discBtn != null)
            {
                RectTransform rt = (RectTransform)discBtn;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(936f, 32f);
                rt.sizeDelta = new Vector2(148f, 58f);
                StyleButton(discBtn.gameObject, ColRed, ColCream, fontDisplay, 17, uiSprite);
            }

            if (closeBtn != null)
            {
                RectTransform rt = (RectTransform)closeBtn;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(1100f, 32f);
                rt.sizeDelta = new Vector2(152f, 58f);
                StyleButton(closeBtn.gameObject, ColNavy, ColCream, fontDisplay, 17, uiSprite);
            }

            if (tooltip != null) tooltip.SetAsLastSibling();
        }

        // =====================================================================
        // 6. S-08 NOTA PANEL
        // =====================================================================
        private static void StyleNotaPanel(Transform c, Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            Transform nota = c.Find("NotaPanel");
            if (nota == null) return;
            Transform card = nota.Find("NotaCard");
            if (card != null)
            {
                SetImage(card.gameObject, ColCream, uiSprite);
                EnsureOutlineAndShadow(card.gameObject, ColBrown, 5f, 10f);
            }
        }

        // =====================================================================
        // 7. S-09 / S-11 DOCK PANEL (2-TAB WARUNG DERMAGA)
        // =====================================================================
        private static void ApplyDockPanelTabGroup(Transform c, Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            // Panggil ulang builder DockPanel TabGroup yang sudah terverifikasi 0% overlap
            Transform dockTf = c.Find("DockPanel");
            if (dockTf != null && dockTf.Find("ShopTabRoot") == null)
            {
                SenayanUiBuilder.RunFase2SetupDockTabGroup();
            }
        }

        // =====================================================================
        // 8. S-10 SETORAN PANEL (BUKU UTANG 2-PAGE SPREAD)
        // =====================================================================
        private static void StyleSetoranBukuUtang(Transform c, Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            SetoranUI setUI = Object.FindFirstObjectByType<SetoranUI>(FindObjectsInactive.Include);
            if (setUI == null) return;

            Transform root = setUI.transform;
            SerializedObject so = new SerializedObject(setUI);
            Text infoText = so.FindProperty("infoText")?.objectReferenceValue as Text;
            Text amountText = so.FindProperty("amountText")?.objectReferenceValue as Text;
            Button minusBtn = so.FindProperty("minusButton")?.objectReferenceValue as Button;
            Button plusBtn = so.FindProperty("plusButton")?.objectReferenceValue as Button;
            Button minBtn = so.FindProperty("minButton")?.objectReferenceValue as Button;
            Button maxBtn = so.FindProperty("maxButton")?.objectReferenceValue as Button;
            Button payBtn = so.FindProperty("payButton")?.objectReferenceValue as Button;

            // Selamatkan semua komponen yang di-wire SetoranUI ke root dulu
            Component[] keep = { infoText, amountText, minusBtn, plusBtn, minBtn, maxBtn, payBtn };
            foreach (Component comp in keep)
            {
                if (comp != null && comp.transform.parent != root)
                {
                    Undo.SetTransformParent(comp.transform, root, "Rescue " + comp.name);
                }
            }

            // Matikan Box lama & hapus BukuUtang lama jika re-run
            Transform oldBox = root.Find("Box");
            if (oldBox != null) oldBox.gameObject.SetActive(false);
            DestroyChild(root, "BukuUtangCover");

            Image scrimImg = root.GetComponent<Image>();
            if (scrimImg != null)
            {
                Undo.RecordObject(scrimImg, "Setoran Scrim");
                scrimImg.color = ColScrim;
            }

            // Outer Book Cover (1320 x 720, Dark Brown #3B2B23 + Orange border)
            GameObject cover = CreatePanel("BukuUtangCover", root, new Vector2(1320f, 720f), Vector2.zero, ColBrown, uiSprite);
            EnsureOutlineAndShadow(cover, ColOrange, 5f, 10f);

            // Top Navy Banner ("BUKU UTANG JURAGAN")
            GameObject banner = CreateTopBar("SetoranBanner", cover.transform, 78f, 20f, 28f, ColNavy, uiSprite);
            EnsureOutlineAndShadow(banner, ColYellow, 3f, 0f);
            Text bTitle = CreateFullText("Title", banner.transform, "BUKU UTANG JURAGAN", fontDisplay, 30, ColCream, TextAnchor.MiddleLeft);
            bTitle.rectTransform.offsetMin = new Vector2(28f, 0f);
            bTitle.rectTransform.offsetMax = new Vector2(-28f, 0f);
            bTitle.raycastTarget = false;

            // Left Page (Catatan Utang: x=28..648, y=116..692 -> width 620, height 576)
            GameObject leftPage = CreateAnchoredBox("LeftPage", cover.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(28f, 28f), new Vector2(648f, -116f), ColCream, uiSprite);
            EnsureOutlineAndShadow(leftPage, ColNavy, 3f, 0f);
            Text lpHead = CreateFixedText("LedgerTitle", leftPage.transform, "CATATAN UTANG", fontDisplay, 24, ColNavy, TextAnchor.MiddleLeft, new Vector2(0f, 240f), new Vector2(548f, 44f));
            lpHead.raycastTarget = false;

            if (infoText != null)
            {
                Undo.SetTransformParent(infoText.transform, leftPage.transform, "Move infoText");
                RectTransform rt = infoText.rectTransform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(32f, 32f); rt.offsetMax = new Vector2(-32f, -84f);
                StyleText(infoText, fontBody, 28, ColBrown, TextAnchor.UpperLeft);
                infoText.lineSpacing = 1.45f;
            }

            // Right Page (Setoran Controls: x=672..1292 -> width 620, height 576)
            GameObject rightPage = CreateAnchoredBox("RightPage", cover.transform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-648f, 28f), new Vector2(-28f, -116f), ColCream, uiSprite);
            EnsureOutlineAndShadow(rightPage, ColNavy, 3f, 0f);
            Text rpHead = CreateFixedText("SetorTitle", rightPage.transform, "NOMINAL SETORAN", fontDisplay, 24, ColNavy, TextAnchor.MiddleCenter, new Vector2(0f, 240f), new Vector2(548f, 44f));
            rpHead.raycastTarget = false;

            // Navy Amount Box (y=+100)
            GameObject amtBox = CreatePanel("AmountBox", rightPage.transform, new Vector2(340f, 76f), new Vector2(0f, 100f), ColNavy, uiSprite);
            EnsureOutlineAndShadow(amtBox, ColBrown, 4f, 0f);
            if (amountText != null)
            {
                Undo.SetTransformParent(amountText.transform, amtBox.transform, "Move amountText");
                RectTransform rt = amountText.rectTransform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                StyleText(amountText, fontDisplay, 32, ColYellow, TextAnchor.MiddleCenter);
            }

            // Minus (-) & Plus (+) flanking AmountBox
            PlaceButton(minusBtn, rightPage.transform, new Vector2(-224f, 100f), new Vector2(78f, 76f), ColCreamDark, ColBrown, fontDisplay, 32, uiSprite);
            PlaceButton(plusBtn,  rightPage.transform, new Vector2( 224f, 100f), new Vector2(78f, 76f), ColCreamDark, ColBrown, fontDisplay, 32, uiSprite);

            // Min & Max quick buttons (y=-14)
            PlaceButton(minBtn, rightPage.transform, new Vector2(-136f, -14f), new Vector2(252f, 60f), ColCreamDark, ColBrown, fontDisplay, 19, uiSprite);
            PlaceButton(maxBtn, rightPage.transform, new Vector2( 136f, -14f), new Vector2(252f, 60f), ColCreamDark, ColBrown, fontDisplay, 19, uiSprite);

            // Big Orange Pay Button (y=-165)
            PlaceButton(payBtn, rightPage.transform, new Vector2(0f, -165f), new Vector2(524f, 78f), ColOrange, ColCream, fontDisplay, 26, uiSprite);
        }

        // =====================================================================
        // 9. S-12 END PANEL
        // =====================================================================
        private static void StyleEndPanel(Transform c, Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            Transform endTf = c.Find("EndPanel");
            if (endTf == null) return;

            Image bg = endTf.GetComponent<Image>();
            if (bg != null)
            {
                Undo.RecordObject(bg, "EndPanel Scrim");
                bg.color = ColScrim;
            }

            Transform titleTxt = endTf.Find("TitleText");
            if (titleTxt != null)
            {
                RectTransform rt = (RectTransform)titleTxt;
                rt.anchoredPosition = new Vector2(0f, 110f);
                rt.sizeDelta = new Vector2(760f, 110f);
                StyleText(titleTxt.GetComponent<Text>(), fontDisplay, 56, ColYellow, TextAnchor.MiddleCenter);
                EnsureOutlineAndShadow(titleTxt.gameObject, ColBrown, 3f, 6f);
            }

            Transform retryBtn = endTf.Find("RetryDayButton");
            if (retryBtn != null)
            {
                RectTransform rt = (RectTransform)retryBtn;
                rt.anchoredPosition = new Vector2(-160f, -60f);
                rt.sizeDelta = new Vector2(290f, 68f);
                StyleButton(retryBtn.gameObject, ColOrange, ColCream, fontDisplay, 20, uiSprite);
            }

            Transform restartBtn = endTf.Find("RestartButton");
            if (restartBtn != null)
            {
                RectTransform rt = (RectTransform)restartBtn;
                rt.anchoredPosition = new Vector2(160f, -60f);
                rt.sizeDelta = new Vector2(260f, 68f);
                StyleButton(restartBtn.gameObject, ColCream, ColNavy, fontDisplay, 20, uiSprite);
            }
        }

        // =====================================================================
        // HELPERS
        // =====================================================================
        private static void PlaceButton(Button btn, Transform parent, Vector2 pos, Vector2 size, Color bg, Color fg, Font font, int fontSize, Sprite uiSprite)
        {
            if (btn == null) return;
            Undo.SetTransformParent(btn.transform, parent, "Place " + btn.name);
            RectTransform rt = (RectTransform)btn.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            StyleButton(btn.gameObject, bg, fg, font, fontSize, uiSprite);
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 size, Vector2 pos, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            SetImage(go, color, sprite);
            return go;
        }

        private static GameObject CreateTopBar(string name, Transform parent, float height, float topPad, float sidePad, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -topPad);
            rt.sizeDelta = new Vector2(-sidePad * 2f, height);
            SetImage(go, color, sprite);
            return go;
        }

        private static GameObject CreateAnchoredBox(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = oMin; rt.offsetMax = oMax;
            SetImage(go, color, sprite);
            return go;
        }

        private static Text CreateFullText(string name, Transform parent, string text, Font font, int size, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            Text t = go.GetComponent<Text>();
            t.text = text;
            StyleText(t, font, size, color, align);
            return t;
        }

        private static Text CreateFixedText(string name, Transform parent, string text, Font font, int size, Color color, TextAnchor align, Vector2 pos, Vector2 dim)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = dim;
            Text t = go.GetComponent<Text>();
            t.text = text;
            StyleText(t, font, size, color, align);
            return t;
        }

        private static void StyleButton(GameObject go, Color bg, Color fg, Font font, int size, Sprite uiSprite)
        {
            SetImage(go, bg, uiSprite);
            EnsureOutlineAndShadow(go, ColBrown, 3f, 4f);
            Text t = go.GetComponentInChildren<Text>(true);
            if (t != null) StyleText(t, font, size, fg, TextAnchor.MiddleCenter);
        }

        private static void SetImage(GameObject go, Color color, Sprite sprite)
        {
            Image img = go.GetComponent<Image>();
            if (img == null) return;
            Undo.RecordObject(img, "Set Image " + go.name);
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
        }

        private static void StyleText(Text t, Font font, int size, Color color, TextAnchor align)
        {
            if (t == null) return;
            Undo.RecordObject(t, "Style Text " + t.name);
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
        }

        private static void EnsureOutlineAndShadow(GameObject go, Color color, float outlinePx, float shadowPx)
        {
            if (outlinePx > 0f)
            {
                Outline o = go.GetComponent<Outline>();
                if (o == null) o = Undo.AddComponent<Outline>(go);
                o.effectColor = color;
                o.effectDistance = new Vector2(outlinePx, -outlinePx);
            }
            if (shadowPx > 0f)
            {
                Shadow s = go.GetComponent<Shadow>();
                if (s == null) s = Undo.AddComponent<Shadow>(go);
                s.effectColor = new Color(color.r, color.g, color.b, 0.9f);
                s.effectDistance = new Vector2(shadowPx, -shadowPx);
            }
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            foreach (Transform ch in parent)
            {
                if (ch.name == name) return ch;
                Transform f = FindDeep(ch, name);
                if (f != null) return f;
            }
            return null;
        }

        private static void DestroyChild(Transform parent, string name)
        {
            Transform ch = parent.Find(name);
            if (ch != null) Undo.DestroyObjectImmediate(ch.gameObject);
        }

        private static void WireRef(Component target, string fieldName, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop == null) return;
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
