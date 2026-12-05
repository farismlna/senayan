using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Senayan.EditorTools
{
    /// <summary>
    /// Helper Editor script untuk membangun dan menyambungkan UI Senayan di Main.unity
    /// secara bertahap (Fase 0, Fase 1, dst.) tanpa risiko merusak YAML scene.
    /// Folder Editor tidak ikut masuk ke build WebGL/Windows.
    /// </summary>
    public static class SenayanUiBuilder
    {
        // Palet warna resmi Senayan (Docs/UI-HANDOFF.md)
        private static readonly Color ColCream      = Hex("#F6EFE2");
        private static readonly Color ColCreamDark  = Hex("#EADEC9");
        private static readonly Color ColNavy       = Hex("#243248");
        private static readonly Color ColOrange     = Hex("#E8743B");
        private static readonly Color ColBrown      = Hex("#3B2B23");
        private static readonly Color ColYellow     = Hex("#F6C96E");
        private static readonly Color ColScrim      = new Color(0.141f, 0.196f, 0.282f, 0.72f);

        private const string FontDisplayPath = "Assets/_Project/Fonts/Silkscreen-Bold.ttf";
        private const string FontDisplayRegPath = "Assets/_Project/Fonts/Silkscreen-Regular.ttf";
        private const string FontBodyPath = "Assets/_Project/Fonts/PixelifySans.ttf";

        // =====================================================================
        // FASE 0: Setup 3 Logic Objects (PauseMenu, DayReport, CatchLog)
        // =====================================================================
        [MenuItem("Senayan/Fase 0 - Setup Logic Objects (PauseMenu, DayReport, CatchLog)", false, 0)]
        public static void RunFase0SetupLogicObjects()
        {
            if (!EnsureEditModeAndMainScene(out Scene scene)) return;

            DayCycle dayCycle = Object.FindFirstObjectByType<DayCycle>(FindObjectsInactive.Include);
            IceBox iceBox = Object.FindFirstObjectByType<IceBox>(FindObjectsInactive.Include);
            FishMarket market = Object.FindFirstObjectByType<FishMarket>(FindObjectsInactive.Include);
            BiteSystem bite = Object.FindFirstObjectByType<BiteSystem>(FindObjectsInactive.Include);

            if (dayCycle == null || iceBox == null || market == null || bite == null)
            {
                EditorUtility.DisplayDialog(
                    "Senayan UI Builder — Komponen Tidak Ditemukan",
                    "Pastikan scene yang terbuka adalah Main.unity (DayCycle/IceBox/FishMarket/BiteSystem tidak lengkap).",
                    "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Senayan Fase 0 - Setup Logic Objects");
            int undoGroup = Undo.GetCurrentGroup();

            PauseMenu pauseMenu = EnsureRootComponent<PauseMenu>("PauseMenu");
            WireObjectReference(pauseMenu, "dayCycle", dayCycle);
            WireObjectReference(pauseMenu, "iceBox", iceBox);

            DayReport dayReport = EnsureRootComponent<DayReport>("DayReport");
            WireObjectReference(dayReport, "dayCycle", dayCycle);
            WireObjectReference(dayReport, "market", market);
            WireObjectReference(dayReport, "bite", bite);

            CatchLog catchLog = EnsureRootComponent<CatchLog>("CatchLog");
            WireObjectReference(catchLog, "bite", bite);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = pauseMenu.gameObject;

            Debug.Log("[SenayanUiBuilder] Fase 0 selesai.");
            EditorUtility.DisplayDialog(
                "Fase 0 Selesai!",
                "3 Logic GameObject sudah dibuat & disambungkan otomatis:\n" +
                "• PauseMenu\n• DayReport\n• CatchLog\n\nTekan Ctrl+S untuk menyimpan scene.",
                "Siap!");
        }

        // =====================================================================
        // FASE 1: Build & Wire Prototype Panels (Settings, Pause, Nota, Upgrades)
        // =====================================================================
        [MenuItem("Senayan/Fase 1 - Build Prototype Panels (Settings, Pause, Nota, HUD)", false, 10)]
        public static void RunFase1BuildPrototypePanels()
        {
            if (!EnsureEditModeAndMainScene(out Scene scene)) return;

            Canvas canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            DayCycle dayCycle = Object.FindFirstObjectByType<DayCycle>(FindObjectsInactive.Include);
            PauseMenu pauseMenu = Object.FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
            DayReport dayReport = Object.FindFirstObjectByType<DayReport>(FindObjectsInactive.Include);
            CatchLog catchLog = Object.FindFirstObjectByType<CatchLog>(FindObjectsInactive.Include);

            if (canvas == null || dayCycle == null || pauseMenu == null || dayReport == null || catchLog == null)
            {
                EditorUtility.DisplayDialog(
                    "Senayan UI Builder — Jalankan Fase 0 Dulu",
                    "Pastikan scene Main.unity terbuka dan Fase 0 sudah dijalankan (Canvas, DayCycle, PauseMenu, DayReport, CatchLog wajib ada).",
                    "OK");
                return;
            }

            Font fontDisplay = AssetDatabase.LoadAssetAtPath<Font>(FontDisplayPath)
                               ?? AssetDatabase.LoadAssetAtPath<Font>(FontDisplayRegPath);
            Font fontBody = AssetDatabase.LoadAssetAtPath<Font>(FontBodyPath) ?? fontDisplay;

            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Sprite bgSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            Sprite knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Senayan Fase 1 - Build Prototype Panels");
            int undoGroup = Undo.GetCurrentGroup();

            Transform canvasTf = canvas.transform;

            // 1. SettingsPanel (S-03) — nonaktif di awal, paling bawah di Canvas (tampil paling atas)
            SettingsUI settingsUI = BuildOrReplaceSettingsPanel(canvasTf, fontDisplay, fontBody, uiSprite, bgSprite, knobSprite);

            // 2. PauseButton di HUD + PauseOverlay (S-04) — PauseOverlay tetap AKTIF (CanvasGroup)
            Button hudPauseBtn = BuildOrReplaceHudPauseButton(canvasTf, fontBody, uiSprite);
            PauseMenuUI pauseUI = BuildOrReplacePauseOverlay(canvasTf, pauseMenu, hudPauseBtn, settingsUI, fontDisplay, fontBody, uiSprite);

            // 3. Update TitlePanel (S-02) — tambah tombol Pengaturan & Keluar di bawah StartButton
            UpdateTitlePanel(settingsUI, fontBody, uiSprite);

            // 4. NotaPanel (S-08) — tetap AKTIF (CanvasGroup), ditaruh di bawah EndPanel & di atas TitlePanel
            NotaUI notaUI = BuildOrReplaceNotaPanel(canvasTf, dayCycle, dayReport, fontDisplay, fontBody, uiSprite);

            // 5. Upgrade DayHud (ClockText + MagribWarning)
            UpgradeDayHud(canvasTf, fontDisplay, fontBody, uiSprite);

            // 6. Upgrade CatchPopup (NewBadgeUI "BARU!" — biarkan AKTIF)
            UpgradeCatchPopup(catchLog, fontDisplay, uiSprite);

            // 7. Upgrade IceBoxPanel (FillBar, FillPercentText, Tooltip non-raycast)
            UpgradeIceBoxPanel(fontDisplay, fontBody, uiSprite);

            // 8. Rapikan urutan sibling di Canvas sesuai Docs/UI-HANDOFF.md
            ReorderCanvasSiblings(canvasTf, hudPauseBtn, notaUI, pauseUI, settingsUI);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = notaUI.gameObject;

            Debug.Log("[SenayanUiBuilder] Fase 1 selesai: SettingsPanel, PauseOverlay, PauseButton, NotaPanel, TitlePanel buttons, DayHud Clock+Magrib, CatchPopup NewBadge, dan IceBox Fill+Tooltip sudah dibuat & ter-wire.");

            EditorUtility.DisplayDialog(
                "Fase 1 Prototype Selesai!",
                "Semua panel & fitur baru sudah dibuat dan disambungkan:\n" +
                "• SettingsPanel (S-03)\n" +
                "• PauseOverlay + PauseButton HUD (S-04)\n" +
                "• Tombol Pengaturan & Keluar di TitlePanel (S-02)\n" +
                "• NotaPanel (S-08)\n" +
                "• ClockText & MagribWarning di DayHud (S-06)\n" +
                "• NewBadge \"BARU!\" di CatchPopup (S-06)\n" +
                "• FillBar, FillPercent, & Tooltip di IceBoxPanel (S-07)\n\n" +
                "Langkah selanjutnya:\n" +
                "1. Tekan Ctrl+S untuk menyimpan scene.\n" +
                "2. Klik Play (▶) dan tes: Title → Pengaturan → Mulai → Esc/Pause → Box Es → tunggu Magrib/Nota.\n" +
                "3. Pastikan tab Console bersih tanpa error merah.",
                "Siap!");
        }

        // =====================================================================
        // FASE 2 (Poin 1): Setup TabGroup & Non-Overlapping Layout DockPanel (S-09 / S-11)
        // =====================================================================
        [MenuItem("Senayan/Fase 2 - Setup TabGroup & DockPanel (S-09 / S-11)", false, 20)]
        public static void RunFase2SetupDockTabGroup()
        {
            if (!EnsureEditModeAndMainScene(out Scene scene)) return;

            Canvas canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            Transform dockTf = canvas != null ? canvas.transform.Find("DockPanel") : null;
            if (dockTf == null)
            {
                EditorUtility.DisplayDialog(
                    "Senayan UI Builder",
                    "DockPanel tidak ditemukan di dalam Canvas pada Main.unity.",
                    "OK");
                return;
            }

            Font fontDisplay = AssetDatabase.LoadAssetAtPath<Font>(FontDisplayPath)
                               ?? AssetDatabase.LoadAssetAtPath<Font>(FontDisplayRegPath);
            Font fontBody = AssetDatabase.LoadAssetAtPath<Font>(FontBodyPath) ?? fontDisplay;
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Senayan Fase 2 - DockPanel TabGroup & Layout");
            int undoGroup = Undo.GetCurrentGroup();

            // 1. Cari & selamatkan semua anak bawaan DockPanel (termasuk jika sudah pernah direparent)
            Transform infoText   = FindDeepChild(dockTf, "InfoText");
            Transform sellBtn    = FindDeepChild(dockTf, "SellButton");
            Transform sailBtn    = FindDeepChild(dockTf, "SailButton");

            string[] upgradeNames = { "ShopRow_Joran", "ShopRow_Kail", "ShopRow_Senar", "ShopRow_BoxEs" };
            string[] itemNames    = { "ItemRow_UmpanMerah", "ItemRow_UmpanKuning", "ItemRow_SetPancing", "ItemRow_ZonaLaut" };

            Transform[] upgradeRows = new Transform[upgradeNames.Length];
            for (int i = 0; i < upgradeNames.Length; i++) upgradeRows[i] = FindDeepChild(dockTf, upgradeNames[i]);

            Transform[] itemRows = new Transform[itemNames.Length];
            for (int i = 0; i < itemNames.Length; i++) itemRows[i] = FindDeepChild(dockTf, itemNames[i]);

            // Kembalikan sementara ke DockPanel sebelum menghapus wrapper lama (agar idempotent)
            ReparentKeepSafe(infoText, dockTf);
            ReparentKeepSafe(sellBtn, dockTf);
            ReparentKeepSafe(sailBtn, dockTf);
            foreach (Transform r in upgradeRows) ReparentKeepSafe(r, dockTf);
            foreach (Transform r in itemRows) ReparentKeepSafe(r, dockTf);

            DestroyExistingChild(dockTf, "DockHeader");
            DestroyExistingChild(dockTf, "ShopTabRoot");
            DestroyExistingChild(dockTf, "DockSidebar");

            // 2. Ukuran & posisi DockPanel: 1460x720, geser y=-24 agar aman di bawah DayHud/PauseButton & di atas BaitHud/BoxWedge
            RectTransform dockRt = (RectTransform)dockTf;
            Undo.RecordObject(dockRt, "Resize DockPanel");
            dockRt.anchorMin = dockRt.anchorMax = new Vector2(0.5f, 0.5f);
            dockRt.pivot = new Vector2(0.5f, 0.5f);
            dockRt.sizeDelta = new Vector2(1460f, 720f);
            dockRt.anchoredPosition = new Vector2(0f, -24f);

            Image dockImg = dockTf.GetComponent<Image>();
            if (dockImg != null)
            {
                Undo.RecordObject(dockImg, "Style DockPanel");
                dockImg.color = ColNavy;
            }
            EnsureOutlineAndShadow(dockTf.gameObject, ColBrown, 4f, 6f);

            // 3. Header Bar (top 0..76) — Orange #E8743B sesuai Figma S-11 "WARUNG DERMAGA"
            GameObject header = CreateTopStretchBar("DockHeader", dockTf, 76f, 0f, ColOrange, null);
            EnsureOutlineAndShadow(header, ColBrown, 3f, 0f);
            Text headerTitle = CreateStretchText("TitleText", header.transform, "WARUNG DERMAGA", fontDisplay, 32, ColCream, TextAnchor.MiddleLeft);
            headerTitle.rectTransform.offsetMin = new Vector2(32f, 0f);
            headerTitle.rectTransform.offsetMax = new Vector2(-32f, 0f);
            headerTitle.raycastTarget = false;

            // 4. Kolom Kiri: ShopTabRoot (x: 28..960, y: 96..696 -> width 932, height 600)
            GameObject tabRoot = new GameObject("ShopTabRoot", typeof(RectTransform), typeof(TabGroup));
            Undo.RegisterCreatedObjectUndo(tabRoot, "Create ShopTabRoot");
            tabRoot.transform.SetParent(dockTf, false);
            RectTransform tabRootRt = (RectTransform)tabRoot.transform;
            tabRootRt.anchorMin = new Vector2(0f, 0f);
            tabRootRt.anchorMax = new Vector2(0f, 1f);
            tabRootRt.pivot = new Vector2(0f, 1f);
            tabRootRt.offsetMin = new Vector2(28f, 24f);
            tabRootRt.offsetMax = new Vector2(960f, -96f); // lebar = 932, tinggi = 600

            // Tab Bar (top 0..56) dengan HorizontalLayoutGroup — mustahil bertumpuk
            GameObject tabBar = new GameObject("TabBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            Undo.RegisterCreatedObjectUndo(tabBar, "Create TabBar");
            tabBar.transform.SetParent(tabRoot.transform, false);
            RectTransform tabBarRt = (RectTransform)tabBar.transform;
            tabBarRt.anchorMin = new Vector2(0f, 1f);
            tabBarRt.anchorMax = new Vector2(1f, 1f);
            tabBarRt.pivot = new Vector2(0.5f, 1f);
            tabBarRt.anchoredPosition = Vector2.zero;
            tabBarRt.sizeDelta = new Vector2(0f, 56f);

            HorizontalLayoutGroup hlg = tabBar.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            Button tabUpgradeBtn = CreateTabButton("TabButton_Upgrade", tabBar.transform, "UPGRADE ALAT", fontDisplay, 22, uiSprite);
            Button tabItemBtn    = CreateTabButton("TabButton_Item",    tabBar.transform, "UMPAN & PERLENGKAPAN", fontDisplay, 22, uiSprite);

            // Area isi tab (y: 72..600 -> tinggi 528px, cukup lega untuk 4 baris x 96px + spacing 16px = 456px)
            GameObject panelUpgrade = CreateShopTabContent("TabPanel_Upgrade", tabRoot.transform);
            GameObject panelItem    = CreateShopTabContent("TabPanel_Item",    tabRoot.transform);

            foreach (Transform row in upgradeRows)
            {
                if (row == null) continue;
                ReparentKeepSafe(row, panelUpgrade.transform);
                StyleShopRow(row, "LevelText", fontDisplay, fontBody, uiSprite);
            }

            foreach (Transform row in itemRows)
            {
                if (row == null) continue;
                ReparentKeepSafe(row, panelItem.transform);
                StyleShopRow(row, "OwnedText", fontDisplay, fontBody, uiSprite);
            }

            // Wire TabGroup (2 tab: Upgrade Alat & Umpan/Perlengkapan)
            TabGroup tabGroup = tabRoot.GetComponent<TabGroup>();
            SerializedObject tgSo = new SerializedObject(tabGroup);
            SerializedProperty tabsProp = tgSo.FindProperty("tabs");
            if (tabsProp != null && tabsProp.isArray)
            {
                tabsProp.arraySize = 2;
                tabsProp.GetArrayElementAtIndex(0).FindPropertyRelative("button").objectReferenceValue = tabUpgradeBtn;
                tabsProp.GetArrayElementAtIndex(0).FindPropertyRelative("panel").objectReferenceValue  = panelUpgrade;
                tabsProp.GetArrayElementAtIndex(1).FindPropertyRelative("button").objectReferenceValue = tabItemBtn;
                tabsProp.GetArrayElementAtIndex(1).FindPropertyRelative("panel").objectReferenceValue  = panelItem;
            }
            SerializedProperty startTabProp = tgSo.FindProperty("startTab");
            if (startTabProp != null) startTabProp.intValue = 0;
            SerializedProperty selColProp = tgSo.FindProperty("selectedColor");
            if (selColProp != null) selColProp.colorValue = ColOrange;
            SerializedProperty normColProp = tgSo.FindProperty("normalColor");
            if (normColProp != null) normColProp.colorValue = ColCreamDark;
            tgSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(tabGroup);

            // Tampilkan tab 0 di Edit Mode agar langsung kelihatan rapi tanpa tumpuk
            panelUpgrade.SetActive(true);
            panelItem.SetActive(false);

            // 5. Kolom Kanan: DockSidebar (x: 988..1432 -> width 444, height 600, Dark Brown #3B2B23 sesuai Figma)
            GameObject sidebar = new GameObject("DockSidebar", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(sidebar, "Create DockSidebar");
            sidebar.transform.SetParent(dockTf, false);
            RectTransform sbRt = (RectTransform)sidebar.transform;
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 1f);
            sbRt.offsetMin = new Vector2(-472f, 24f);
            sbRt.offsetMax = new Vector2(-28f, -96f); // lebar = 444, tinggi = 600
            sidebar.GetComponent<Image>().color = ColBrown;
            EnsureOutlineAndShadow(sidebar, ColNavy, 3f, 0f);

            // Garis aksen oranye di tepi kiri sidebar (sesuai Figma S-11)
            GameObject sbAccent = new GameObject("LeftAccent", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(sbAccent, "Create LeftAccent");
            sbAccent.transform.SetParent(sidebar.transform, false);
            RectTransform sbaRt = (RectTransform)sbAccent.transform;
            sbaRt.anchorMin = new Vector2(0f, 0f);
            sbaRt.anchorMax = new Vector2(0f, 1f);
            sbaRt.pivot = new Vector2(0f, 0.5f);
            sbaRt.sizeDelta = new Vector2(6f, 0f);
            sbaRt.anchoredPosition = Vector2.zero;
            sbAccent.GetComponent<Image>().color = ColOrange;

            // Judul Sidebar (top 24..64)
            Text sbTitle = CreateText("SidebarTitle", sidebar.transform, "JUAL & BERLAYAR", fontDisplay, 24, ColCream,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);
            RectTransform sbtRt = sbTitle.rectTransform;
            sbtRt.anchorMin = new Vector2(0f, 1f);
            sbtRt.anchorMax = new Vector2(1f, 1f);
            sbtRt.pivot = new Vector2(0.5f, 1f);
            sbtRt.anchoredPosition = new Vector2(0f, -24f);
            sbtRt.sizeDelta = new Vector2(-48f, 44f);
            sbTitle.raycastTarget = false;

            // Kotak Info Box Es (top 88..280)
            GameObject infoBox = new GameObject("InfoBox", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(infoBox, "Create InfoBox");
            infoBox.transform.SetParent(sidebar.transform, false);
            RectTransform ibRt = (RectTransform)infoBox.transform;
            ibRt.anchorMin = new Vector2(0f, 1f);
            ibRt.anchorMax = new Vector2(1f, 1f);
            ibRt.pivot = new Vector2(0.5f, 1f);
            ibRt.anchoredPosition = new Vector2(0f, -88f);
            ibRt.sizeDelta = new Vector2(-56f, 180f);
            infoBox.GetComponent<Image>().color = ColNavy;
            EnsureOutlineAndShadow(infoBox, ColCreamDark, 2f, 0f);

            if (infoText != null)
            {
                ReparentKeepSafe(infoText, infoBox.transform);
                RectTransform itRt = (RectTransform)infoText;
                Undo.RecordObject(itRt, "Layout InfoText");
                itRt.anchorMin = Vector2.zero;
                itRt.anchorMax = Vector2.one;
                itRt.offsetMin = new Vector2(16f, 16f);
                itRt.offsetMax = new Vector2(-16f, -16f);
                Text t = infoText.GetComponent<Text>();
                if (t != null)
                {
                    Undo.RecordObject(t, "Style InfoText");
                    t.font = fontDisplay;
                    t.fontSize = 26;
                    t.color = ColYellow;
                    t.alignment = TextAnchor.MiddleCenter;
                    t.lineSpacing = 1.3f;
                }
            }

            // SellButton (bottom 122..196 -> 74px height)
            if (sellBtn != null)
            {
                ReparentKeepSafe(sellBtn, sidebar.transform);
                RectTransform sRt = (RectTransform)sellBtn;
                Undo.RecordObject(sRt, "Layout SellButton");
                sRt.anchorMin = new Vector2(0f, 0f);
                sRt.anchorMax = new Vector2(1f, 0f);
                sRt.pivot = new Vector2(0.5f, 0f);
                sRt.anchoredPosition = new Vector2(0f, 122f);
                sRt.sizeDelta = new Vector2(-56f, 74f);
                StyleExistingButton(sellBtn.gameObject, ColOrange, ColCream, fontDisplay, 24, uiSprite);
            }

            // SailButton (bottom 28..102 -> 74px height)
            if (sailBtn != null)
            {
                ReparentKeepSafe(sailBtn, sidebar.transform);
                RectTransform slRt = (RectTransform)sailBtn;
                Undo.RecordObject(slRt, "Layout SailButton");
                slRt.anchorMin = new Vector2(0f, 0f);
                slRt.anchorMax = new Vector2(1f, 0f);
                slRt.pivot = new Vector2(0.5f, 0f);
                slRt.anchoredPosition = new Vector2(0f, 28f);
                slRt.sizeDelta = new Vector2(-56f, 74f);
                StyleExistingButton(sailBtn.gameObject, ColCream, ColNavy, fontDisplay, 22, uiSprite);
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = dockTf.gameObject;

            Debug.Log("[SenayanUiBuilder] Fase 2 DockPanel TabGroup selesai (2 tab + sidebar kanan, 0 overlap).");
            EditorUtility.DisplayDialog(
                "TabGroup & DockPanel Selesai!",
                "DockPanel (S-09 / S-11) sudah ditata ulang mengikuti Figma tanpa overlap:\n" +
                "• Header 'WARUNG DERMAGA' (oranye)\n" +
                "• Kolom Kiri: TabGroup 2 tab ('UPGRADE ALAT' & 'UMPAN & PERLENGKAPAN') dengan VerticalLayoutGroup\n" +
                "• Kolom Kanan: Sidebar Jual & Berlayar (InfoBox, SellButton, SailButton)\n\n" +
                "Tekan Ctrl+S untuk menyimpan scene, lalu coba Play → klik Ke Dermaga untuk review!",
                "Siap!");
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name) return child;
                Transform found = FindDeepChild(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private static void ReparentKeepSafe(Transform child, Transform newParent)
        {
            if (child == null || newParent == null || child.parent == newParent) return;
            Undo.SetTransformParent(child, newParent, "Reparent " + child.name);
        }

        private static GameObject CreateTopStretchBar(string name, Transform parent, float height, float topOffset, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -topOffset);
            rt.sizeDelta = new Vector2(0f, height);
            Image img = go.GetComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            return go;
        }

        private static Button CreateTabButton(string name, Transform parent, string label, Font font, int fontSize, Sprite uiSprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);

            Image img = go.GetComponent<Image>();
            img.sprite = uiSprite;
            img.type = Image.Type.Sliced;
            img.color = ColCreamDark;
            EnsureOutlineAndShadow(go, ColBrown, 3f, 4f);

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            Text txt = CreateStretchText("Text", go.transform, label, font, fontSize, ColBrown, TextAnchor.MiddleCenter);
            txt.raycastTarget = false;
            return btn;
        }

        private static GameObject CreateShopTabContent(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);

            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(0f, 0f);
            rt.offsetMax = new Vector2(0f, -72f); // tepat di bawah TabBar (56px + 16px gap)

            VerticalLayoutGroup vlg = go.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(4, 4, 8, 8);
            vlg.spacing = 16f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            return go;
        }

        private static void StyleShopRow(Transform row, string midTextName, Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            RectTransform rt = (RectTransform)row;
            Undo.RecordObject(rt, "Layout " + row.name);
            rt.sizeDelta = new Vector2(0f, 98f);

            LayoutElement le = row.GetComponent<LayoutElement>();
            if (le == null) le = Undo.AddComponent<LayoutElement>(row.gameObject);
            le.preferredHeight = 98f;
            le.minHeight = 98f;

            Image bg = row.GetComponent<Image>();
            if (bg != null)
            {
                Undo.RecordObject(bg, "Style " + row.name);
                bg.sprite = uiSprite;
                bg.type = Image.Type.Sliced;
                bg.color = ColCream;
            }
            EnsureOutlineAndShadow(row.gameObject, ColBrown, 3f, 4f);

            // Kolom 1: NameText [0% .. 42%]
            Transform nameTf = row.Find("NameText");
            if (nameTf != null)
            {
                RectTransform nrt = (RectTransform)nameTf;
                Undo.RecordObject(nrt, "Layout NameText");
                nrt.anchorMin = new Vector2(0f, 0f);
                nrt.anchorMax = new Vector2(0.42f, 1f);
                nrt.offsetMin = new Vector2(24f, 8f);
                nrt.offsetMax = new Vector2(-8f, -8f);
                Text t = nameTf.GetComponent<Text>();
                if (t != null)
                {
                    Undo.RecordObject(t, "Style NameText");
                    t.font = fontDisplay;
                    t.fontSize = 22;
                    t.color = ColNavy;
                    t.alignment = TextAnchor.MiddleLeft;
                }
            }

            // Kolom 2: LevelText / OwnedText [42% .. 68%]
            Transform midTf = row.Find(midTextName);
            if (midTf != null)
            {
                RectTransform mrt = (RectTransform)midTf;
                Undo.RecordObject(mrt, "Layout " + midTextName);
                mrt.anchorMin = new Vector2(0.42f, 0f);
                mrt.anchorMax = new Vector2(0.68f, 1f);
                mrt.offsetMin = new Vector2(8f, 8f);
                mrt.offsetMax = new Vector2(-8f, -8f);
                Text t = midTf.GetComponent<Text>();
                if (t != null)
                {
                    Undo.RecordObject(t, "Style " + midTextName);
                    t.font = fontBody;
                    t.fontSize = 22;
                    t.color = ColBrown;
                    t.alignment = TextAnchor.MiddleCenter;
                }
            }

            // Kolom 3: BuyButton [70% .. 98%]
            Transform buyTf = row.Find("BuyButton");
            if (buyTf != null)
            {
                RectTransform brt = (RectTransform)buyTf;
                Undo.RecordObject(brt, "Layout BuyButton");
                brt.anchorMin = new Vector2(0.70f, 0.5f);
                brt.anchorMax = new Vector2(0.98f, 0.5f);
                brt.pivot = new Vector2(0.5f, 0.5f);
                brt.anchoredPosition = Vector2.zero;
                brt.sizeDelta = new Vector2(0f, 64f);
                brt.offsetMin = new Vector2(0f, -32f);
                brt.offsetMax = new Vector2(0f, 32f);
                StyleExistingButton(buyTf.gameObject, ColOrange, ColCream, fontDisplay, 20, uiSprite);
            }
        }

        private static void StyleExistingButton(GameObject go, Color bgColor, Color textColor, Font font, int fontSize, Sprite uiSprite)
        {
            Image img = go.GetComponent<Image>();
            if (img != null)
            {
                Undo.RecordObject(img, "Style Button " + go.name);
                img.sprite = uiSprite;
                img.type = Image.Type.Sliced;
                img.color = bgColor;
            }
            EnsureOutlineAndShadow(go, ColBrown, 2f, 3f);

            Text txt = go.GetComponentInChildren<Text>(true);
            if (txt != null)
            {
                Undo.RecordObject(txt, "Style Button Text");
                txt.font = font;
                txt.fontSize = fontSize;
                txt.color = textColor;
                txt.alignment = TextAnchor.MiddleCenter;
            }
        }

        private static void EnsureOutlineAndShadow(GameObject go, Color color, float outlinePx, float shadowPx)
        {
            if (outlinePx > 0f)
            {
                Outline outline = go.GetComponent<Outline>();
                if (outline == null) outline = Undo.AddComponent<Outline>(go);
                outline.effectColor = color;
                outline.effectDistance = new Vector2(outlinePx, -outlinePx);
            }

            if (shadowPx > 0f)
            {
                Shadow shadow = go.GetComponent<Shadow>();
                if (shadow == null) shadow = Undo.AddComponent<Shadow>(go);
                shadow.effectColor = new Color(color.r, color.g, color.b, 0.9f);
                shadow.effectDistance = new Vector2(shadowPx, -shadowPx);
            }
        }

        // =====================================================================
        // BUILDERS
        // =====================================================================

        private static SettingsUI BuildOrReplaceSettingsPanel(
            Transform canvasTf, Font fontDisplay, Font fontBody,
            Sprite uiSprite, Sprite bgSprite, Sprite knobSprite)
        {
            DestroyExistingChild(canvasTf, "SettingsPanel");

            GameObject root = CreateFullStretchPanel("SettingsPanel", canvasTf, ColScrim, null);
            SettingsUI ui = root.AddComponent<SettingsUI>();

            GameObject card = CreateAnchoredPanel("Card", root.transform, new Vector2(680, 520), Vector2.zero, ColCream, uiSprite);
            AddOutline(card, ColNavy, 4f);

            CreateText("TitleText", card.transform, "PENGATURAN", fontDisplay, 36, ColNavy,
                TextAnchor.MiddleCenter, new Vector2(0, 195), new Vector2(580, 60));

            (Slider masterSlider, Text masterVal) = CreateVolumeRow("MasterRow", card.transform, "Master", 90, fontBody, bgSprite, uiSprite, knobSprite);
            (Slider musicSlider, Text musicVal) = CreateVolumeRow("MusicRow", card.transform, "Musik", 0, fontBody, bgSprite, uiSprite, knobSprite);
            (Slider sfxSlider, Text sfxVal) = CreateVolumeRow("SfxRow", card.transform, "SFX", -90, fontBody, bgSprite, uiSprite, knobSprite);

            Button backBtn = CreateButton("BackButton", card.transform, "Kembali", new Vector2(0, -195), new Vector2(240, 62),
                ColOrange, ColCream, fontDisplay, 24, uiSprite);

            WireObjectReference(ui, "masterSlider", masterSlider);
            WireObjectReference(ui, "musicSlider", musicSlider);
            WireObjectReference(ui, "sfxSlider", sfxSlider);
            WireObjectReference(ui, "masterValueText", masterVal);
            WireObjectReference(ui, "musicValueText", musicVal);
            WireObjectReference(ui, "sfxValueText", sfxVal);
            WireObjectReference(ui, "backButton", backBtn);

            // SettingsPanel boleh nonaktif di awal (SettingsUI.Open() yang menyalakan)
            root.SetActive(false);
            return ui;
        }

        private static Button BuildOrReplaceHudPauseButton(Transform canvasTf, Font fontBody, Sprite uiSprite)
        {
            DestroyExistingChild(canvasTf, "PauseButton");

            GameObject go = new GameObject("PauseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            Undo.RegisterCreatedObjectUndo(go, "Create PauseButton");
            go.transform.SetParent(canvasTf, false);

            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(24f, -196f);
            rt.sizeDelta = new Vector2(150f, 44f);

            Image img = go.GetComponent<Image>();
            img.sprite = uiSprite;
            img.type = Image.Type.Sliced;
            img.color = ColNavy;
            AddOutline(go, ColCream, 2f);

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            Text txt = CreateStretchText("Label", go.transform, "[Esc] Pause", fontBody, 20, ColCream, TextAnchor.MiddleCenter);
            txt.raycastTarget = false;

            return btn;
        }

        private static PauseMenuUI BuildOrReplacePauseOverlay(
            Transform canvasTf, PauseMenu pauseMenu, Button hudPauseBtn, SettingsUI settingsUI,
            Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            DestroyExistingChild(canvasTf, "PauseOverlay");

            GameObject root = CreateFullStretchPanel("PauseOverlay", canvasTf, ColScrim, null);
            CanvasGroup cg = root.AddComponent<CanvasGroup>();
            PauseMenuUI ui = root.AddComponent<PauseMenuUI>();

            // 1) PausePanel
            GameObject pausePanel = CreateAnchoredPanel("PausePanel", root.transform, new Vector2(540, 520), Vector2.zero, ColCream, uiSprite);
            AddOutline(pausePanel, ColNavy, 4f);
            CreateText("TitleText", pausePanel.transform, "ISTIRAHAT", fontDisplay, 38, ColNavy,
                TextAnchor.MiddleCenter, new Vector2(0, 190), new Vector2(460, 60));

            Button resumeBtn = CreateButton("ResumeButton", pausePanel.transform, "Lanjut Mancing", new Vector2(0, 80), new Vector2(360, 62),
                ColOrange, ColCream, fontDisplay, 22, uiSprite);
            Button controlsBtn = CreateButton("ControlsButton", pausePanel.transform, "Lihat Kontrol", new Vector2(0, 0), new Vector2(360, 60),
                ColCreamDark, ColBrown, fontBody, 24, uiSprite);
            Button settingsBtn = CreateButton("SettingsButton", pausePanel.transform, "Pengaturan", new Vector2(0, -76), new Vector2(360, 60),
                ColCreamDark, ColBrown, fontBody, 24, uiSprite);
            Button quitBtn = CreateButton("QuitButton", pausePanel.transform, "Keluar ke Menu", new Vector2(0, -162), new Vector2(360, 58),
                ColNavy, ColCream, fontBody, 22, uiSprite);

            // 2) ControlsPanel
            GameObject controlsPanel = CreateAnchoredPanel("ControlsPanel", root.transform, new Vector2(720, 540), Vector2.zero, ColCream, uiSprite);
            AddOutline(controlsPanel, ColNavy, 4f);
            CreateText("TitleText", controlsPanel.transform, "KONTROL", fontDisplay, 36, ColNavy,
                TextAnchor.MiddleCenter, new Vector2(0, 200), new Vector2(620, 56));
            CreateText("ControlsBodyText", controlsPanel.transform,
                "Spasi (tahan-lepas)  : Lempar pancing\n" +
                "Spasi                : Kait ikan saat disambar\n" +
                "Spasi (tahan)        : Tarik ikan\n" +
                "1 / 2 / 3            : Pilih umpan\n" +
                "I                    : Buka / tutup Box Es\n" +
                "Klik Kanan / Q       : Putar ikan di Box Es\n" +
                "Esc / P              : Istirahat (Pause)",
                fontBody, 24, ColBrown, TextAnchor.MiddleLeft, new Vector2(0, 10), new Vector2(620, 290));
            Button controlsBackBtn = CreateButton("BackButton", controlsPanel.transform, "Kembali", new Vector2(0, -195), new Vector2(240, 60),
                ColOrange, ColCream, fontDisplay, 22, uiSprite);

            // 3) ConfirmPanel
            GameObject confirmPanel = CreateAnchoredPanel("ConfirmPanel", root.transform, new Vector2(580, 340), Vector2.zero, ColCream, uiSprite);
            AddOutline(confirmPanel, ColNavy, 4f);
            CreateText("TitleText", confirmPanel.transform, "KELUAR KE MENU?", fontDisplay, 30, ColNavy,
                TextAnchor.MiddleCenter, new Vector2(0, 95), new Vector2(500, 54));
            CreateText("DescText", confirmPanel.transform, "Progres permainan saat ini tidak tersimpan.", fontBody, 24, ColBrown,
                TextAnchor.MiddleCenter, new Vector2(0, 20), new Vector2(500, 64));
            Button confirmYesBtn = CreateButton("ConfirmYesButton", confirmPanel.transform, "Ya, Keluar", new Vector2(-120, -90), new Vector2(210, 60),
                ColOrange, ColCream, fontDisplay, 20, uiSprite);
            Button confirmNoBtn = CreateButton("ConfirmNoButton", confirmPanel.transform, "Batal", new Vector2(120, -90), new Vector2(210, 60),
                ColCreamDark, ColBrown, fontDisplay, 20, uiSprite);

            // Isi PauseOverlay boleh nonaktif di awal (PauseMenuUI.ShowOnly yang mengatur)
            pausePanel.SetActive(false);
            controlsPanel.SetActive(false);
            confirmPanel.SetActive(false);

            WireObjectReference(ui, "pauseMenu", pauseMenu);
            WireObjectReference(ui, "group", cg);
            WireObjectReference(ui, "hudPauseButton", hudPauseBtn);
            WireObjectReference(ui, "pausePanel", pausePanel.GetComponent<RectTransform>());
            WireObjectReference(ui, "controlsPanel", controlsPanel.GetComponent<RectTransform>());
            WireObjectReference(ui, "confirmPanel", confirmPanel.GetComponent<RectTransform>());
            WireObjectReference(ui, "settings", settingsUI);
            WireObjectReference(ui, "resumeButton", resumeBtn);
            WireObjectReference(ui, "controlsButton", controlsBtn);
            WireObjectReference(ui, "settingsButton", settingsBtn);
            WireObjectReference(ui, "quitButton", quitBtn);
            WireObjectReference(ui, "controlsBackButton", controlsBackBtn);
            WireObjectReference(ui, "confirmYesButton", confirmYesBtn);
            WireObjectReference(ui, "confirmNoButton", confirmNoBtn);

            // PauseOverlay WAJIB tetap aktif di Hierarchy!
            root.SetActive(true);
            return ui;
        }

        private static void UpdateTitlePanel(SettingsUI settingsUI, Font fontBody, Sprite uiSprite)
        {
            TitleUI titleUI = Object.FindFirstObjectByType<TitleUI>(FindObjectsInactive.Include);
            if (titleUI == null) return;

            Transform parent = titleUI.transform;
            DestroyExistingChild(parent, "SettingsButton");
            DestroyExistingChild(parent, "QuitButton");

            // Taruh di bawah StartButton (sibling terakhir) supaya bisa diklik meski StartButton selebar layar
            Button settingsBtn = CreateButton("SettingsButton", parent, "Pengaturan", new Vector2(-130, -340), new Vector2(230, 56),
                ColCream, ColNavy, fontBody, 24, uiSprite);
            AddOutline(settingsBtn.gameObject, ColNavy, 3f);

            Button quitBtn = CreateButton("QuitButton", parent, "Keluar", new Vector2(130, -340), new Vector2(230, 56),
                ColNavy, ColCream, fontBody, 24, uiSprite);
            AddOutline(quitBtn.gameObject, ColCream, 2f);

            settingsBtn.transform.SetAsLastSibling();
            quitBtn.transform.SetAsLastSibling();

            WireObjectReference(titleUI, "settingsButton", settingsBtn);
            WireObjectReference(titleUI, "settings", settingsUI);
            WireObjectReference(titleUI, "quitButton", quitBtn);
        }

        private static NotaUI BuildOrReplaceNotaPanel(
            Transform canvasTf, DayCycle dayCycle, DayReport dayReport,
            Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            DestroyExistingChild(canvasTf, "NotaPanel");

            GameObject root = CreateFullStretchPanel("NotaPanel", canvasTf, ColScrim, null);
            CanvasGroup cg = root.AddComponent<CanvasGroup>();
            NotaUI ui = root.AddComponent<NotaUI>();

            GameObject card = CreateAnchoredPanel("NotaCard", root.transform, new Vector2(680, 740), Vector2.zero, ColCream, uiSprite);
            AddOutline(card, ColBrown, 4f);

            Text titleText = CreateText("TitleText", card.transform, "HARI 1", fontDisplay, 38, ColNavy,
                TextAnchor.MiddleCenter, new Vector2(0, 305), new Vector2(580, 56));
            Text reasonText = CreateText("ReasonText", card.transform, "Waktu habis", fontBody, 24, ColOrange,
                TextAnchor.MiddleCenter, new Vector2(0, 255), new Vector2(580, 40));

            // Garis pemisah atas
            CreateAnchoredPanel("DividerTop", card.transform, new Vector2(580, 4), new Vector2(0, 218), ColCreamDark, null);

            // Kolom kiri (Items) & kanan (Prices) — fontSize & lineSpacing HARUS sama
            Text itemsText = CreateText("ItemsText", card.transform, "Kakap Merah x2\nBaronang x1", fontBody, 26, ColBrown,
                TextAnchor.UpperLeft, new Vector2(-115, 25), new Vector2(350, 330));
            itemsText.lineSpacing = 1.25f;

            Text pricesText = CreateText("PricesText", card.transform, "Rp20.000\nRp6.000", fontBody, 26, ColBrown,
                TextAnchor.UpperRight, new Vector2(180, 25), new Vector2(220, 330));
            pricesText.lineSpacing = 1.25f;

            // Garis pemisah bawah
            CreateAnchoredPanel("DividerBottom", card.transform, new Vector2(580, 4), new Vector2(0, -155), ColCreamDark, null);

            CreateText("TotalLabel", card.transform, "TOTAL", fontDisplay, 26, ColBrown,
                TextAnchor.MiddleLeft, new Vector2(-145, -198), new Vector2(290, 48));
            Text totalText = CreateText("TotalText", card.transform, "Rp0", fontDisplay, 32, ColOrange,
                TextAnchor.MiddleRight, new Vector2(145, -198), new Vector2(290, 48));

            Text statsText = CreateText("StatsText", card.transform, "Didapat 0 ikan, lepas 0", fontBody, 22, ColNavy,
                TextAnchor.MiddleCenter, new Vector2(0, -248), new Vector2(580, 36));

            Button continueBtn = CreateButton("ContinueButton", card.transform, "Lanjut", new Vector2(0, -310), new Vector2(280, 64),
                ColOrange, ColCream, fontDisplay, 26, uiSprite);

            WireObjectReference(ui, "dayCycle", dayCycle);
            WireObjectReference(ui, "report", dayReport);
            WireObjectReference(ui, "group", cg);
            WireObjectReference(ui, "continueButton", continueBtn);
            WireObjectReference(ui, "itemsText", itemsText);
            WireObjectReference(ui, "pricesText", pricesText);
            WireObjectReference(ui, "totalText", totalText);
            WireObjectReference(ui, "titleText", titleText);
            WireObjectReference(ui, "reasonText", reasonText);
            WireObjectReference(ui, "statsText", statsText);

            // NotaPanel WAJIB tetap aktif di Hierarchy!
            root.SetActive(true);
            return ui;
        }

        private static void UpgradeDayHud(Transform canvasTf, Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            DayHudUI dayHud = Object.FindFirstObjectByType<DayHudUI>(FindObjectsInactive.Include);
            if (dayHud == null) return;

            // 1) ClockText di dalam DayHud
            DestroyExistingChild(dayHud.transform, "ClockText");
            Text clockText = CreateText("ClockText", dayHud.transform, "06.00", fontDisplay, 28, ColNavy,
                TextAnchor.MiddleRight, new Vector2(0, 0), new Vector2(140, 40));
            RectTransform crt = clockText.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(1f, 1f);
            crt.anchoredPosition = new Vector2(-18f, -12f);

            // 2) MagribWarning banner (nonaktif di awal) di atas tengah Canvas
            DestroyExistingChild(canvasTf, "MagribWarning");
            GameObject banner = CreateAnchoredPanel("MagribWarning", canvasTf, new Vector2(520, 68), new Vector2(0, -90), ColOrange, uiSprite);
            RectTransform brt = (RectTransform)banner.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 1f);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = new Vector2(0f, -64f);
            AddOutline(banner, ColYellow, 3f);

            Text bannerTxt = CreateStretchText("Text", banner.transform, "17.00 — MENJELANG MAGRIB!", fontDisplay, 24, ColCream, TextAnchor.MiddleCenter);
            bannerTxt.raycastTarget = false;
            banner.GetComponent<Image>().raycastTarget = false;
            banner.SetActive(false);

            WireObjectReference(dayHud, "clockText", clockText);
            WireObjectReference(dayHud, "magribWarning", banner);
        }

        private static void UpgradeCatchPopup(CatchLog catchLog, Font fontDisplay, Sprite uiSprite)
        {
            CatchPopupUI catchPopup = Object.FindFirstObjectByType<CatchPopupUI>(FindObjectsInactive.Include);
            if (catchPopup == null) return;

            DestroyExistingChild(catchPopup.transform, "NewBadge");

            GameObject badge = CreateAnchoredPanel("NewBadge", catchPopup.transform, new Vector2(150, 48), new Vector2(0, 64), ColYellow, uiSprite);
            AddOutline(badge, ColNavy, 3f);
            badge.GetComponent<Image>().raycastTarget = false;

            Text badgeTxt = CreateStretchText("Text", badge.transform, "BARU!", fontDisplay, 24, ColNavy, TextAnchor.MiddleCenter);
            badgeTxt.raycastTarget = false;

            NewBadgeUI badgeUI = badge.AddComponent<NewBadgeUI>();
            WireObjectReference(badgeUI, "catchLog", catchLog);

            // WAJIB tetap aktif di scene — NewBadgeUI.Start() yang menyembunyikannya!
            badge.SetActive(true);
        }

        private static void UpgradeIceBoxPanel(Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            IceBoxUI iceBoxUI = Object.FindFirstObjectByType<IceBoxUI>(FindObjectsInactive.Include);
            if (iceBoxUI == null) return;

            Transform parent = iceBoxUI.transform;

            // 1) FillBar + FillPercentText
            DestroyExistingChild(parent, "FillStatus");
            GameObject fillGroup = CreateAnchoredPanel("FillStatus", parent, new Vector2(280, 36), Vector2.zero, new Color(0, 0, 0, 0), null);
            RectTransform frt = (RectTransform)fillGroup.transform;
            frt.anchorMin = frt.anchorMax = new Vector2(1f, 1f);
            frt.pivot = new Vector2(1f, 1f);
            frt.anchoredPosition = new Vector2(-36f, -32f);
            fillGroup.GetComponent<Image>().raycastTarget = false;

            GameObject barBg = CreateAnchoredPanel("FillBarBg", fillGroup.transform, new Vector2(190, 18), new Vector2(-42, 0), ColCreamDark, uiSprite);
            barBg.GetComponent<Image>().raycastTarget = false;

            GameObject barFillGo = CreateFullStretchPanel("FillBar", barBg.transform, ColOrange, uiSprite);
            Image fillImg = barFillGo.GetComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 0f;
            fillImg.raycastTarget = false;

            Text fillPctText = CreateText("FillPercentText", fillGroup.transform, "0%", fontDisplay, 20, ColNavy,
                TextAnchor.MiddleRight, new Vector2(102, 0), new Vector2(76, 32));
            fillPctText.raycastTarget = false;

            // 2) Tooltip (paling bawah di dalam IceBoxPanel, Raycast Target OFF, Pivot (-0.1, 1.1), nonaktif di awal)
            DestroyExistingChild(parent, "Tooltip");
            GameObject tooltip = CreateAnchoredPanel("Tooltip", parent, new Vector2(260, 84), Vector2.zero, ColNavy, uiSprite);
            RectTransform trt = (RectTransform)tooltip.transform;
            trt.pivot = new Vector2(-0.1f, 1.1f);
            AddOutline(tooltip, ColYellow, 2f);
            tooltip.GetComponent<Image>().raycastTarget = false;

            Text ttName = CreateText("TooltipNameText", tooltip.transform, "Nama Ikan", fontDisplay, 20, ColCream,
                TextAnchor.MiddleLeft, new Vector2(0, 16), new Vector2(232, 32));
            ttName.raycastTarget = false;

            Text ttInfo = CreateText("TooltipInfoText", tooltip.transform, "1.5 kg  Rp10.000", fontBody, 18, ColYellow,
                TextAnchor.MiddleLeft, new Vector2(0, -18), new Vector2(232, 28));
            ttInfo.raycastTarget = false;

            tooltip.transform.SetAsLastSibling();
            tooltip.SetActive(false);

            WireObjectReference(iceBoxUI, "fillBar", fillImg);
            WireObjectReference(iceBoxUI, "fillPercentText", fillPctText);
            WireObjectReference(iceBoxUI, "tooltip", trt);
            WireObjectReference(iceBoxUI, "tooltipNameText", ttName);
            WireObjectReference(iceBoxUI, "tooltipInfoText", ttInfo);
        }

        private static void ReorderCanvasSiblings(
            Transform canvasTf, Button hudPauseBtn, NotaUI notaUI, PauseMenuUI pauseUI, SettingsUI settingsUI)
        {
            // Urutan dari Docs/UI-HANDOFF.md:
            // ... Hud, PauseButton ... SetoranPanel, EndPanel, NotaPanel, TitlePanel, PauseOverlay, SettingsPanel
            Transform hud = canvasTf.Find("Hud");
            if (hud != null && hudPauseBtn != null)
            {
                hudPauseBtn.transform.SetSiblingIndex(hud.GetSiblingIndex() + 1);
            }

            Transform endPanel = canvasTf.Find("EndPanel");
            if (endPanel != null && notaUI != null)
            {
                notaUI.transform.SetSiblingIndex(endPanel.GetSiblingIndex() + 1);
            }

            Transform titlePanel = canvasTf.Find("TitlePanel");
            if (titlePanel != null)
            {
                titlePanel.SetAsLastSibling();
            }

            if (pauseUI != null) pauseUI.transform.SetAsLastSibling();
            if (settingsUI != null) settingsUI.transform.SetAsLastSibling();
        }

        // =====================================================================
        // UI PRIMITIVE HELPERS
        // =====================================================================

        private static (Slider, Text) CreateVolumeRow(
            string name, Transform parent, string label, float y,
            Font fontBody, Sprite bgSprite, Sprite uiSprite, Sprite knobSprite)
        {
            GameObject row = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(row, "Create " + name);
            row.transform.SetParent(parent, false);
            RectTransform rrt = (RectTransform)row.transform;
            rrt.anchoredPosition = new Vector2(0, y);
            rrt.sizeDelta = new Vector2(580, 56);

            CreateText("Label", row.transform, label, fontBody, 26, ColBrown,
                TextAnchor.MiddleLeft, new Vector2(-215, 0), new Vector2(140, 44));

            // Slider
            GameObject sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(row.transform, false);
            RectTransform srt = (RectTransform)sliderGo.transform;
            srt.anchoredPosition = new Vector2(10, 0);
            srt.sizeDelta = new Vector2(310, 32);

            GameObject bg = CreateFullStretchPanel("Background", sliderGo.transform, ColCreamDark, bgSprite);
            RectTransform bgRt = (RectTransform)bg.transform;
            bgRt.anchorMin = new Vector2(0f, 0.25f);
            bgRt.anchorMax = new Vector2(1f, 0.75f);
            bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform faRt = (RectTransform)fillArea.transform;
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = new Vector2(6f, 0f);
            faRt.offsetMax = new Vector2(-6f, 0f);

            GameObject fill = CreateFullStretchPanel("Fill", fillArea.transform, ColOrange, uiSprite);
            RectTransform fillRt = (RectTransform)fill.transform;
            fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;

            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            RectTransform haRt = (RectTransform)handleArea.transform;
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(12f, 0f);
            haRt.offsetMax = new Vector2(-12f, 0f);

            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform hRt = (RectTransform)handle.transform;
            hRt.sizeDelta = new Vector2(28f, 28f);
            Image handleImg = handle.GetComponent<Image>();
            handleImg.sprite = knobSprite != null ? knobSprite : uiSprite;
            handleImg.color = ColNavy;

            Slider slider = sliderGo.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.fillRect = fillRt;
            slider.handleRect = hRt;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;

            Text valText = CreateText("ValueText", row.transform, "100", fontBody, 24, ColNavy,
                TextAnchor.MiddleRight, new Vector2(235, 0), new Vector2(84, 44));

            return (slider, valText);
        }

        private static GameObject CreateFullStretchPanel(string name, Transform parent, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);

            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            return go;
        }

        private static GameObject CreateAnchoredPanel(string name, Transform parent, Vector2 size, Vector2 pos, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);

            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            Image img = go.GetComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            return go;
        }

        private static Button CreateButton(
            string name, Transform parent, string label, Vector2 pos, Vector2 size,
            Color bgColor, Color textColor, Font font, int fontSize, Sprite uiSprite)
        {
            GameObject go = CreateAnchoredPanel(name, parent, size, pos, bgColor, uiSprite);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();

            Text txt = CreateStretchText("Text", go.transform, label, font, fontSize, textColor, TextAnchor.MiddleCenter);
            txt.raycastTarget = false;
            return btn;
        }

        private static Text CreateText(
            string name, Transform parent, string content, Font font, int fontSize, Color color,
            TextAnchor alignment, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);

            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Text txt = go.GetComponent<Text>();
            txt.text = content;
            if (font != null) txt.font = font;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static Text CreateStretchText(
            string name, Transform parent, string content, Font font, int fontSize, Color color, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);

            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text txt = go.GetComponent<Text>();
            txt.text = content;
            if (font != null) txt.font = font;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            return txt;
        }

        private static void AddOutline(GameObject go, Color color, float thickness)
        {
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(thickness, -thickness);
        }

        private static void DestroyExistingChild(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing.gameObject);
            }
        }

        private static bool EnsureEditModeAndMainScene(out Scene scene)
        {
            scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Senayan UI Builder",
                    "Matikan Play Mode dulu (klik tombol Play ▶ di atas tengah Unity) sebelum menjalankan builder.",
                    "OK");
                return false;
            }

            if (!scene.IsValid())
            {
                EditorUtility.DisplayDialog(
                    "Senayan UI Builder",
                    "Buka scene Main.unity terlebih dahulu (Assets/_Project/Scenes/Main.unity).",
                    "OK");
                return false;
            }

            return true;
        }

        private static T EnsureRootComponent<T>(string defaultGoName) where T : Component
        {
            T existing = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
            if (existing != null) return existing;

            GameObject go = new GameObject(defaultGoName);
            Undo.RegisterCreatedObjectUndo(go, "Create " + defaultGoName);
            return Undo.AddComponent<T>(go);
        }

        private static void WireObjectReference(Component target, string fieldName, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogError($"[SenayanUiBuilder] Field '{fieldName}' tidak ditemukan pada {target.GetType().Name}.");
                return;
            }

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
