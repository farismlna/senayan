using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Senayan.EditorTools
{
    /// <summary>
    /// Fase 5 (1-klik):
    /// 1. Atur strategi ekonomi bebas di Main.unity (tanpa bunga & tanpa minimum wajib Hari 1-2; wajib lunas di Hari 3)
    /// 2. Bangun CutscenePanel (reuse Pantai/Laut + rig Fisher & Juragan in-game + 1 slot CG Meja Makan Keluarga)
    /// 3. Bangun CreditsPanel (rolling credits tim + aset non-AI dari Docs/CREDITS.md -> kembali ke Menu Utama)
    /// 4. Rapikan EndPanel (NextLevelButton + ReasonText) & sambungkan ke TitleUI + EndUI tanpa merusak Fase 4!
    /// </summary>
    public static class SenayanCutsceneSetup
    {
        private static readonly Color ColCream     = Hex("#F6EFE2");
        private static readonly Color ColCreamDark = Hex("#EADEC9");
        private static readonly Color ColNavy      = Hex("#243248");
        private static readonly Color ColNavyDeep  = Hex("#101A2B");
        private static readonly Color ColSkyTop    = Hex("#15244A");
        private static readonly Color ColSkyWarm   = Hex("#C45D44");
        private static readonly Color ColSeaTop    = Hex("#0E1D3B");
        private static readonly Color ColSeaWarm   = Hex("#4C608A");
        private static readonly Color ColOrange    = Hex("#E8743B");
        private static readonly Color ColBrown     = Hex("#3B2B23");
        private static readonly Color ColYellow    = Hex("#F6C96E");

        [MenuItem("Senayan/Fase 5 - Setup Cutscene, Credits & Ekonomi Bebas", false, 50)]
        public static void SetupFase5()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Senayan Fase 5", "Matikan Play Mode dulu (klik ▶) sebelum menjalankan Fase 5.", "OK");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            Canvas canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            DayCycle dayCycle = Object.FindFirstObjectByType<DayCycle>(FindObjectsInactive.Include);
            Debt debt = Object.FindFirstObjectByType<Debt>(FindObjectsInactive.Include);
            TitleUI titleUI = Object.FindFirstObjectByType<TitleUI>(FindObjectsInactive.Include);
            EndUI endUI = Object.FindFirstObjectByType<EndUI>(FindObjectsInactive.Include);

            if (!scene.IsValid() || canvas == null || dayCycle == null || debt == null)
            {
                EditorUtility.DisplayDialog("Senayan Fase 5", "Pastikan scene Main.unity terbuka dan memiliki Canvas, DayCycle, dan Debt.", "OK");
                return;
            }

            Font fontDisplay = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/Silkscreen-Bold.ttf");
            Font fontBody    = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/PixelifySans.ttf") ?? fontDisplay;
            Sprite uiSprite  = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Senayan - Fase 5 Cutscene, Credits & Ekonomi Bebas");
            int undoGroup = Undo.GetCurrentGroup();

            // 1. Terapkan ekonomi bebas: tanpa bunga & tanpa minimum wajib Hari 1-2 (Hari 3 wajib lunas)
            ApplyFreeStrategyEconomy(dayCycle, debt);

            // 2. Import otomatis CG_MakanBersama.png & CG_Scroll.png sebagai Sprite yang tajam!
            Sprite diningSprite = LoadOrImportSprite("Assets/_Project/Art/Cutscene/CG_MakanBersama.png", FilterMode.Point);
            Sprite scrollSprite = LoadOrImportSprite("Assets/_Project/Art/Cutscene/CG_Scroll.png", FilterMode.Bilinear);

            // Pertahankan CG kustom jika sebelumnya sudah diganti manual, selain itu pakai CG_MakanBersama.png!
            CutsceneUI existingCutscene = Object.FindFirstObjectByType<CutsceneUI>(FindObjectsInactive.Include);
            Sprite resolvedDiningCg = diningSprite;
            if (resolvedDiningCg == null && existingCutscene != null)
            {
                SerializedObject oldSo = new SerializedObject(existingCutscene);
                SerializedProperty cgProp = oldSo.FindProperty("familyDiningCg");
                if (cgProp != null) resolvedDiningCg = cgProp.objectReferenceValue as Sprite;
            }
            CutsceneUI cutsceneUI = BuildCutscenePanel(canvas.transform, fontDisplay, fontBody, uiSprite, resolvedDiningCg, scrollSprite);

            // 3. Bangun / perbarui CreditsPanel (selalu pakai daftar nama tim terbaru jika sebelumnya masih placeholder!)
            CreditsUI existingCredits = Object.FindFirstObjectByType<CreditsUI>(FindObjectsInactive.Include);
            string preservedCredits = null;
            if (existingCredits != null)
            {
                SerializedObject oldCredSo = new SerializedObject(existingCredits);
                SerializedProperty bodyProp = oldCredSo.FindProperty("creditsBody");
                if (bodyProp != null && !string.IsNullOrWhiteSpace(bodyProp.stringValue)
                    && !bodyProp.stringValue.Contains("[Isi Nama Anggota Tim"))
                {
                    preservedCredits = bodyProp.stringValue;
                }
            }
            CreditsUI creditsUI = BuildCreditsPanel(canvas.transform, fontDisplay, fontBody, uiSprite, preservedCredits);

            // 4. Rapikan EndPanel (ReasonText + NextLevelButton) & sambungkan ke TitleUI + EndUI
            if (endUI != null) PolishAndWireEndPanel(endUI, cutsceneUI, creditsUI, fontDisplay, fontBody, uiSprite);
            if (titleUI != null) WireRef(titleUI, "cutscene", cutsceneUI);

            // 5. Pastikan urutan lapisan atas Canvas rapi & tidak mengganggu Fase 4 (TitlePanel / Tutorial / Pause / Settings)
            NormalizeOverlayOrder(canvas.transform, cutsceneUI.transform, creditsUI.transform);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = cutsceneUI.gameObject;

            Debug.Log("[SenayanCutsceneSetup] Fase 5 selesai: Ekonomi bebas (tanpa bunga & min Hari 1-2), CutscenePanel (4 cerita), CreditsPanel, & EndPanel siap!");
            EditorUtility.DisplayDialog(
                "Fase 5 Selesai!",
                "Semua sistem Fase 5 sudah dipasang rapi tanpa mengganggu Menu Utama & Tutorial:\n\n" +
                "1. Ekonomi Bebas Strategi:\n" +
                "   • Bunga malam = 0% (dihapus)\n" +
                "   • Minimum Hari 1 & 2 = Rp0 (bebas simpan/cicil); Hari 3 wajib lunas!\n\n" +
                "2. CutscenePanel (4 Cerita) & CreditsPanel:\n" +
                "   • Opening (setelah Mulai Melaut)\n" +
                "   • Lunas Level 1 (setelah klik LANJUT -> masuk Level 2 Laut)\n" +
                "   • Lunas Level 2 (setelah klik LANJUT -> Ending -> Credits -> Menu Utama)\n" +
                "   • Gagal Hari 3 (Juragan izinkan bawa pulang ikan -> Meja Makan Keluarga)\n\n" +
                "Langkah selanjutnya:\n" +
                "• Drag ilustrasi Meja Makan Keluarga ke CutscenePanel > Family Dining Cg (atau lewat Senayan > Edit Copy & Cutscene)\n" +
                "• Isi naskah asli tim & nama anggota tim di tab Cutscene & Credits\n" +
                "• Tekan Ctrl+S lalu klik Play (▶) untuk tes!",
                "Siap!");
        }

        private static void ApplyFreeStrategyEconomy(DayCycle dayCycle, Debt debt)
        {
            SerializedObject debtSo = new SerializedObject(debt);
            SerializedProperty rateProp = debtSo.FindProperty("interestRate");
            if (rateProp != null) rateProp.floatValue = 0f;
            SerializedProperty debtMinProp = debtSo.FindProperty("minimumPerDay");
            if (debtMinProp != null && debtMinProp.isArray)
            {
                debtMinProp.arraySize = 2;
                debtMinProp.GetArrayElementAtIndex(0).intValue = 0;
                debtMinProp.GetArrayElementAtIndex(1).intValue = 0;
            }
            debtSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(debt);

            SerializedObject daySo = new SerializedObject(dayCycle);
            SerializedProperty levelsProp = daySo.FindProperty("levels");
            if (levelsProp != null && levelsProp.isArray)
            {
                for (int i = 0; i < levelsProp.arraySize; i++)
                {
                    SerializedProperty lvl = levelsProp.GetArrayElementAtIndex(i);
                    SerializedProperty minArr = lvl.FindPropertyRelative("minimumPerDay");
                    if (minArr != null && minArr.isArray)
                    {
                        minArr.arraySize = 2;
                        minArr.GetArrayElementAtIndex(0).intValue = 0;
                        minArr.GetArrayElementAtIndex(1).intValue = 0;
                    }
                }
            }
            daySo.ApplyModifiedProperties();
            EditorUtility.SetDirty(dayCycle);
        }

        private static Sprite LoadOrImportSprite(string assetPath, FilterMode filterMode)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.filterMode != filterMode))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.filterMode = filterMode;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static CutsceneUI BuildCutscenePanel(Transform canvasTf, Font fontDisplay, Font fontBody, Sprite uiSprite, Sprite resolvedDiningCg, Sprite scrollSprite)
        {
            Transform old = canvasTf.Find("CutscenePanel");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            GameObject root = new GameObject("CutscenePanel", typeof(RectTransform), typeof(CanvasGroup), typeof(CutsceneUI));
            Undo.RegisterCreatedObjectUndo(root, "Create CutscenePanel");
            root.transform.SetParent(canvasTf, false);
            StretchFull((RectTransform)root.transform);

            CanvasGroup cg = root.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;

            // 1. DarkBg (100% opaque, menutup semua HUD di belakang cutscene)
            GameObject darkGo = CreateStretchImage("DarkBg", root.transform, null, ColNavyDeep);
            Image darkImg = darkGo.GetComponent<Image>();
            darkImg.raycastTarget = true;

            // 2. PantaiBgGroup (reuse aset in-game Pantai)
            Sprite bgPantai  = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/Env_Pantai_BG.png");
            Sprite bgLaut    = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/Env_Laut_BG.png");
            Sprite sunSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/Env_Langit_Matahari.png");
            Sprite cld1      = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/Env_Langit_Awan_01.png");
            Sprite cld2      = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/Env_Langit_Awan_02.png");

            GameObject pantaiGroup = BuildEnvBgGroup("PantaiBgGroup", root.transform, ColSkyTop, ColSkyWarm, bgPantai, sunSprite, cld1, 888f);
            GameObject lautGroup   = BuildEnvBgGroup("LautBgGroup",   root.transform, ColSeaTop, ColSeaWarm, bgLaut,   sunSprite, cld2, 920f);

            // 3. Scene Meja Makan Keluarga: Scroll.png HORIZONTAL (diputar 90°) di belakang + Makan Bersama.png di depannya!
            GameObject cgMask = new GameObject("CgViewport", typeof(RectTransform), typeof(RectMask2D));
            Undo.RegisterCreatedObjectUndo(cgMask, "Create CgViewport");
            cgMask.transform.SetParent(root.transform, false);
            StretchFull((RectTransform)cgMask.transform);

            // 3a. Scroll.png diputar 90° menjadi horizontal sebagai bingkai latar meja makan (di atas kotak dialog!)
            GameObject scrollGo = CreateImage("ScrollBackdrop", cgMask.transform, scrollSprite, Color.white);
            RectTransform scRt = (RectTransform)scrollGo.transform;
            scRt.anchorMin = scRt.anchorMax = new Vector2(0.5f, 0.5f);
            scRt.pivot = new Vector2(0.5f, 0.5f);
            scRt.anchoredPosition = new Vector2(0f, 134f);
            scRt.sizeDelta = new Vector2(690f, 1480f); // sebelum rotasi 90° -> tampil 1480x690 horizontal!
            scRt.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Image scrollImg = scrollGo.GetComponent<Image>();
            scrollImg.preserveAspect = false;
            scrollImg.raycastTarget = false;
            scrollGo.SetActive(false);

            // 3b. Ilustrasi Makan Bersama.png pas di tengah gulungan horizontal (bebas dari kotak dialog bawah!)
            GameObject cgGo = CreateImage("CustomCgImage", cgMask.transform, resolvedDiningCg, Color.white);
            RectTransform cgRt = (RectTransform)cgGo.transform;
            cgRt.anchorMin = cgRt.anchorMax = new Vector2(0.5f, 0.5f);
            cgRt.pivot = new Vector2(0.5f, 0.5f);
            cgRt.anchoredPosition = new Vector2(0f, 128f);
            cgRt.sizeDelta = new Vector2(1320f, 742f);
            Image cgImg = cgGo.GetComponent<Image>();
            cgImg.preserveAspect = true;
            cgImg.raycastTarget = false;
            cgGo.SetActive(false);

            // Placeholder hangat (otomatis hilang begitu artist drag ilustrasi meja makan ke familyDiningCg!)
            GameObject cgPh = CreateCenteredBox("CgPlaceholderBadge", root.transform, new Vector2(0f, 110f), new Vector2(780f, 128f), new Color(0.24f, 0.16f, 0.12f, 0.92f), uiSprite);
            EnsureOutlineAndShadow(cgPh, ColYellow, 3f, 6f);
            Text phTxt = CreateStretchText("Text", cgPh.transform,
                "ILUSTRASI MEJA MAKAN KELUARGA\n(Drag gambar ke CutscenePanel > Family Dining Cg)",
                fontBody, 22, ColYellow, TextAnchor.MiddleCenter);
            phTxt.raycastTarget = false;
            cgPh.SetActive(false);

            // 4. Karakter Kiri (Fisher — copy rig 5 pose dari in-game Fisherman)
            RectTransform fisherRoot = CreateCharacterRoot("FisherRig", root.transform, new Vector2(0f, 0f), new Vector2(430f, 220f), 0.95f);
            GameObject fDefault   = CopyFisherPose(fisherRoot, "Pose_Default",   "Default");
            GameObject fSedih     = CopyFisherPose(fisherRoot, "Pose_Sedih",     "Sedih");
            GameObject fSenang    = CopyFisherPose(fisherRoot, "Pose_Senang",    "Senang");
            GameObject fMarah     = CopyFisherPose(fisherRoot, "Pose_Marah",     "Marah");
            GameObject fTaruhIkan = CopyFisherPose(fisherRoot, "Pose_TaruhIkan", "TaruhIkan");
            fisherRoot.gameObject.SetActive(false);

            // 5. Karakter Kanan (Juragan — clone rig 2 pose dari in-game Canvas/Juragan)
            RectTransform juraganRoot = CreateCharacterRoot("JuraganRig", root.transform, new Vector2(1f, 0f), new Vector2(-430f, 220f), 0.95f);
            GameObject jDefault = CopyJuraganPose(canvasTf, juraganRoot, "Default");
            GameObject jSenang  = CopyJuraganPose(canvasTf, juraganRoot, "Senang");
            juraganRoot.gameObject.SetActive(false);

            // 6. Letterbox sinematik atas & bawah
            GameObject lbTop = CreateAnchoredBar("LetterboxTop", root.transform, true, 64f, ColNavyDeep);
            GameObject lbBot = CreateAnchoredBar("LetterboxBottom", root.transform, false, 44f, ColNavyDeep);
            lbTop.GetComponent<Image>().raycastTarget = false;
            lbBot.GetComponent<Image>().raycastTarget = false;

            // 7. Tombol klik di mana saja untuk lanjut dialog (WAJIB raycastTarget = true!)
            GameObject advGo = CreateStretchImage("AdvanceButton", root.transform, null, new Color(0f, 0f, 0f, 0f));
            Image advImg = advGo.GetComponent<Image>();
            advImg.raycastTarget = true;
            Button advBtn = advGo.AddComponent<Button>();
            advBtn.transition = Selectable.Transition.None;
            advBtn.targetGraphic = advImg;

            // 8. Kotak Dialog Bawah bertema Senayan
            GameObject dlgBox = new GameObject("DialogueBox", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(dlgBox, "Create DialogueBox");
            dlgBox.transform.SetParent(root.transform, false);
            RectTransform dlgRt = (RectTransform)dlgBox.transform;
            dlgRt.anchorMin = dlgRt.anchorMax = new Vector2(0.5f, 0f);
            dlgRt.pivot = new Vector2(0.5f, 0f);
            dlgRt.anchoredPosition = new Vector2(0f, 36f);
            dlgRt.sizeDelta = new Vector2(1660f, 292f);
            Image dlgImg = dlgBox.GetComponent<Image>();
            dlgImg.color = ColCream;
            if (uiSprite != null) { dlgImg.sprite = uiSprite; dlgImg.type = Image.Type.Sliced; }
            dlgImg.raycastTarget = false;
            EnsureOutlineAndShadow(dlgBox, ColBrown, 4f, 6f);

            // Garis aksen atas navy tipis
            GameObject accent = new GameObject("TopBar", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(accent, "Create Dialogue TopBar");
            accent.transform.SetParent(dlgBox.transform, false);
            RectTransform accRt = (RectTransform)accent.transform;
            accRt.anchorMin = new Vector2(0f, 1f);
            accRt.anchorMax = new Vector2(1f, 1f);
            accRt.pivot = new Vector2(0.5f, 1f);
            accRt.anchoredPosition = Vector2.zero;
            accRt.sizeDelta = new Vector2(0f, 10f);
            Image accImg = accent.GetComponent<Image>();
            accImg.color = ColNavy;
            accImg.raycastTarget = false;

            // Badge Nama Pembicara di kiri atas kotak dialog
            GameObject badge = new GameObject("SpeakerBadge", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(badge, "Create SpeakerBadge");
            badge.transform.SetParent(dlgBox.transform, false);
            RectTransform bRt = (RectTransform)badge.transform;
            bRt.anchorMin = bRt.anchorMax = new Vector2(0f, 1f);
            bRt.pivot = new Vector2(0f, 0.5f);
            bRt.anchoredPosition = new Vector2(28f, 4f);
            bRt.sizeDelta = new Vector2(306f, 54f);
            Image bImg = badge.GetComponent<Image>();
            bImg.color = ColOrange;
            if (uiSprite != null) { bImg.sprite = uiSprite; bImg.type = Image.Type.Sliced; }
            bImg.raycastTarget = false;
            EnsureOutlineAndShadow(badge, ColBrown, 3f, 4f);
            Text speakerTxt = CreateStretchText("Text", badge.transform, "NARATOR", fontDisplay, 28, ColCream, TextAnchor.MiddleCenter);
            speakerTxt.raycastTarget = false;

            // Counter slide (kanan atas dalam kotak dialog)
            GameObject cntGo = new GameObject("CounterText", typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(cntGo, "Create CounterText");
            cntGo.transform.SetParent(dlgBox.transform, false);
            RectTransform cntRt = (RectTransform)cntGo.transform;
            cntRt.anchorMin = cntRt.anchorMax = new Vector2(1f, 1f);
            cntRt.pivot = new Vector2(1f, 1f);
            cntRt.anchoredPosition = new Vector2(-26f, -18f);
            cntRt.sizeDelta = new Vector2(180f, 38f);
            Text cntTxt = cntGo.GetComponent<Text>();
            StyleText(cntTxt, fontDisplay, 24, ColNavy, TextAnchor.MiddleRight);
            cntTxt.text = "1 / 3";
            cntTxt.raycastTarget = false;

            // Teks dialog utama (font besar 40px agar terbaca jelas termasuk di WebGL!)
            GameObject txtGo = new GameObject("DialogueText", typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(txtGo, "Create DialogueText");
            txtGo.transform.SetParent(dlgBox.transform, false);
            RectTransform txtRt = (RectTransform)txtGo.transform;
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(40f, 48f);
            txtRt.offsetMax = new Vector2(-40f, -46f);
            Text dlgTxt = txtGo.GetComponent<Text>();
            StyleText(dlgTxt, fontBody, 40, ColBrown, TextAnchor.UpperLeft);
            dlgTxt.lineSpacing = 1.12f;
            dlgTxt.verticalOverflow = VerticalWrapMode.Overflow;
            dlgTxt.raycastTarget = false;

            // Prompt lanjut di kanan bawah kotak dialog
            GameObject prGo = new GameObject("PromptText", typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(prGo, "Create PromptText");
            prGo.transform.SetParent(dlgBox.transform, false);
            RectTransform prRt = (RectTransform)prGo.transform;
            prRt.anchorMin = prRt.anchorMax = new Vector2(1f, 0f);
            prRt.pivot = new Vector2(1f, 0f);
            prRt.anchoredPosition = new Vector2(-28f, 12f);
            prRt.sizeDelta = new Vector2(520f, 38f);
            Text prTxt = prGo.GetComponent<Text>();
            StyleText(prTxt, fontBody, 25, ColOrange, TextAnchor.MiddleRight);
            prTxt.text = "Klik / Spasi untuk lanjut ▶";
            prTxt.raycastTarget = false;

            // 8a. Mode Narator Layar Hitam Penuh (teks besar di tengah layar sebagai kesimpulan, tanpa kotak dialog!)
            GameObject narGroup = new GameObject("NarratorCenterGroup", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(narGroup, "Create NarratorCenterGroup");
            narGroup.transform.SetParent(root.transform, false);
            StretchFull((RectTransform)narGroup.transform);

            GameObject narTxtGo = new GameObject("NarratorCenterText", typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(narTxtGo, "Create NarratorCenterText");
            narTxtGo.transform.SetParent(narGroup.transform, false);
            RectTransform narTxtRt = (RectTransform)narTxtGo.transform;
            narTxtRt.anchorMin = narTxtRt.anchorMax = new Vector2(0.5f, 0.5f);
            narTxtRt.pivot = new Vector2(0.5f, 0.5f);
            narTxtRt.anchoredPosition = new Vector2(0f, 16f);
            narTxtRt.sizeDelta = new Vector2(1380f, 580f);
            Text narTxt = narTxtGo.GetComponent<Text>();
            StyleText(narTxt, fontBody, 44, ColCream, TextAnchor.MiddleCenter);
            narTxt.lineSpacing = 1.28f;
            narTxt.verticalOverflow = VerticalWrapMode.Overflow;
            narTxt.raycastTarget = false;

            GameObject narPrGo = new GameObject("NarratorPromptText", typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(narPrGo, "Create NarratorPromptText");
            narPrGo.transform.SetParent(narGroup.transform, false);
            RectTransform narPrRt = (RectTransform)narPrGo.transform;
            narPrRt.anchorMin = narPrRt.anchorMax = new Vector2(0.5f, 0f);
            narPrRt.pivot = new Vector2(0.5f, 0f);
            narPrRt.anchoredPosition = new Vector2(0f, 82f);
            narPrRt.sizeDelta = new Vector2(560f, 40f);
            Text narPrTxt = narPrGo.GetComponent<Text>();
            StyleText(narPrTxt, fontBody, 22, ColYellow, TextAnchor.MiddleCenter);
            narPrTxt.text = "Klik / Spasi untuk lanjut ▶";
            narPrTxt.raycastTarget = false;
            narGroup.SetActive(false);

            // 8b. Tirai hitam penuh untuk jeda transisi fade-out ke hitam saat pindah ke/dari Meja Makan di rumah!
            GameObject curtainGo = CreateStretchImage("TransitionCurtain", root.transform, null, Color.black);
            CanvasGroup curtainCg = curtainGo.AddComponent<CanvasGroup>();
            curtainCg.alpha = 0f;
            curtainCg.interactable = false;
            curtainCg.blocksRaycasts = false;
            curtainGo.GetComponent<Image>().raycastTarget = true;

            // 9. Tombol Lewati di kanan atas (di depan AdvanceButton agar bisa diklik)
            GameObject skipGo = new GameObject("SkipButton", typeof(RectTransform), typeof(Image), typeof(Button));
            Undo.RegisterCreatedObjectUndo(skipGo, "Create Cutscene SkipButton");
            skipGo.transform.SetParent(root.transform, false);
            RectTransform skRt = (RectTransform)skipGo.transform;
            skRt.anchorMin = skRt.anchorMax = new Vector2(1f, 1f);
            skRt.pivot = new Vector2(1f, 1f);
            skRt.anchoredPosition = new Vector2(-28f, -10f);
            skRt.sizeDelta = new Vector2(168f, 44f);
            Image skImg = skipGo.GetComponent<Image>();
            skImg.color = ColNavy;
            if (uiSprite != null) { skImg.sprite = uiSprite; skImg.type = Image.Type.Sliced; }
            EnsureOutlineAndShadow(skipGo, ColBrown, 3f, 4f);
            Button skipBtn = skipGo.GetComponent<Button>();
            skipBtn.targetGraphic = skImg;
            Text skTxt = CreateStretchText("Text", skipGo.transform, "LEWATI ⏭", fontDisplay, 16, ColCream, TextAnchor.MiddleCenter);
            skTxt.raycastTarget = false;

            // 10. Wire semua field ke CutsceneUI + isi struktur placeholder [Naskah Tim] untuk 4 cerita
            CutsceneUI ui = root.GetComponent<CutsceneUI>();
            SerializedObject so = new SerializedObject(ui);
            so.Update();
            so.FindProperty("group").objectReferenceValue = cg;
            so.FindProperty("transitionCurtain").objectReferenceValue = curtainCg;
            so.FindProperty("advanceButton").objectReferenceValue = advBtn;
            so.FindProperty("skipButton").objectReferenceValue = skipBtn;
            so.FindProperty("dialogueBox").objectReferenceValue = dlgBox;
            so.FindProperty("speakerBadge").objectReferenceValue = badge;
            so.FindProperty("speakerNameText").objectReferenceValue = speakerTxt;
            so.FindProperty("dialogueText").objectReferenceValue = dlgTxt;
            so.FindProperty("promptText").objectReferenceValue = prTxt;
            so.FindProperty("counterText").objectReferenceValue = cntTxt;
            so.FindProperty("narratorCenterGroup").objectReferenceValue = narGroup;
            so.FindProperty("narratorCenterText").objectReferenceValue = narTxt;
            so.FindProperty("narratorPromptText").objectReferenceValue = narPrTxt;
            so.FindProperty("pantaiBgGroup").objectReferenceValue = pantaiGroup;
            so.FindProperty("lautBgGroup").objectReferenceValue = lautGroup;
            so.FindProperty("darkBgImage").objectReferenceValue = darkImg;
            so.FindProperty("scrollBackdropImage").objectReferenceValue = scrollImg;
            so.FindProperty("customCgImage").objectReferenceValue = cgImg;
            so.FindProperty("cgPlaceholderBadge").objectReferenceValue = cgPh;
            so.FindProperty("familyDiningCg").objectReferenceValue = resolvedDiningCg;
            so.FindProperty("fisherRoot").objectReferenceValue = fisherRoot;
            so.FindProperty("fisherDefault").objectReferenceValue = fDefault;
            so.FindProperty("fisherSedih").objectReferenceValue = fSedih;
            so.FindProperty("fisherSenang").objectReferenceValue = fSenang;
            so.FindProperty("fisherMarah").objectReferenceValue = fMarah;
            so.FindProperty("fisherTaruhIkan").objectReferenceValue = fTaruhIkan;
            so.FindProperty("juraganRoot").objectReferenceValue = juraganRoot;
            so.FindProperty("juraganDefault").objectReferenceValue = jDefault;
            so.FindProperty("juraganSenang").objectReferenceValue = jSenang;

            // Naskah final asli tulisan tim (dengan perbaikan kapitalisasi & typo ringan saja!)
            WriteSlides(so.FindProperty("openingSlides"), new[]
            {
                MakeSlide(CutsceneUI.BgType.Pantai, Color.white, CutsceneUI.FisherPoseType.Sedih, CutsceneUI.JuraganPoseType.None, CutsceneUI.SpeakerSide.LeftFisher, "Pak Asep",
                    "Haduhhh, semua udah kujual, motor, perhiasan, sampe burung. Tapi cuma nutupin utang doang. Harus gimana lagi ini."),
                MakeSlide(CutsceneUI.BgType.Pantai, Color.white, CutsceneUI.FisherPoseType.Sedih, CutsceneUI.JuraganPoseType.Default, CutsceneUI.SpeakerSide.RightJuragan, "Juragan",
                    "Eh Pak Asep! Ngapain Pak di pantai gini, puanas loh Pak."),
                MakeSlide(CutsceneUI.BgType.Pantai, Color.white, CutsceneUI.FisherPoseType.Sedih, CutsceneUI.JuraganPoseType.Default, CutsceneUI.SpeakerSide.LeftFisher, "Pak Asep",
                    "Eh iya Juragan, anak mau masuk sekolah, pemasukan lagi susah..."),
                MakeSlide(CutsceneUI.BgType.Pantai, Color.white, CutsceneUI.FisherPoseType.Sedih, CutsceneUI.JuraganPoseType.Default, CutsceneUI.SpeakerSide.RightJuragan, "Juragan",
                    "Waduh, kok bisa sih Pak.."),
                MakeSlide(CutsceneUI.BgType.Pantai, Color.white, CutsceneUI.FisherPoseType.Sedih, CutsceneUI.JuraganPoseType.Default, CutsceneUI.SpeakerSide.LeftFisher, "Pak Asep",
                    "Iya nih, lagi ada musibah.."),
                MakeSlide(CutsceneUI.BgType.Pantai, Color.white, CutsceneUI.FisherPoseType.Default, CutsceneUI.JuraganPoseType.Senang, CutsceneUI.SpeakerSide.RightJuragan, "Juragan",
                    "Gini aja Pak, Bapak mau kerja sama saya nda? Saya kasbon nih biaya anak Bapak..."),
                MakeSlide(CutsceneUI.BgType.Pantai, Color.white, CutsceneUI.FisherPoseType.Senang, CutsceneUI.JuraganPoseType.Senang, CutsceneUI.SpeakerSide.LeftFisher, "Pak Asep",
                    "Waduh boleh banget Juragan! Apa pun saya lakuin deh!!"),
                MakeSlide(CutsceneUI.BgType.FamilyDiningCG, new Color(1f, 0.97f, 0.92f, 1f), CutsceneUI.FisherPoseType.None, CutsceneUI.JuraganPoseType.None, CutsceneUI.SpeakerSide.Narrator, "Pak Asep",
                    "Dek, Bu, besok Bapak mulai kerja sama Juragan ya. Ibu sama Adek gausah pikirin urusan kita yang lalu. Bapak akan usahakan untuk kalian."),
            });

            WriteSlides(so.FindProperty("level1ClearSlides"), new[]
            {
                MakeSlide(CutsceneUI.BgType.Pantai, Color.white, CutsceneUI.FisherPoseType.Senang, CutsceneUI.JuraganPoseType.Senang, CutsceneUI.SpeakerSide.RightJuragan, "Juragan",
                    "Wahh mantap Pak Asep! Bapak kerjanya sangat telaten!"),
                MakeSlide(CutsceneUI.BgType.FamilyDiningCG, new Color(1f, 0.98f, 0.93f, 1f), CutsceneUI.FisherPoseType.None, CutsceneUI.JuraganPoseType.None, CutsceneUI.SpeakerSide.Narrator, "Pak Asep",
                    "Alhamdulillah Dek, Bu, Bapak udah bisa bayar sekolah Adek, tadi dikasih bonus juga sama Juragan Ikan Kakap Merah. Kita makan enak hari ini ya!"),
                MakeSlide(CutsceneUI.BgType.FamilyDiningCG, new Color(1f, 0.96f, 0.90f, 1f), CutsceneUI.FisherPoseType.None, CutsceneUI.JuraganPoseType.None, CutsceneUI.SpeakerSide.Narrator, "Ibu",
                    "Pak, Bapak kan melaut udah 3 hari, Ibu berpikir kayaknya Ibu harus buka usaha deh buat bantu Bapak. Ibu minta modal boleh ya Pak."),
                MakeSlide(CutsceneUI.BgType.FamilyDiningCG, new Color(1f, 0.96f, 0.90f, 1f), CutsceneUI.FisherPoseType.None, CutsceneUI.JuraganPoseType.None, CutsceneUI.SpeakerSide.Narrator, "Pak Asep",
                    "Bapak usahakan ya Bu..."),
                MakeSlide(CutsceneUI.BgType.Laut, Color.white, CutsceneUI.FisherPoseType.Default, CutsceneUI.JuraganPoseType.Senang, CutsceneUI.SpeakerSide.RightJuragan, "Juragan",
                    "Eh Pak Asep! Udah siap melaut hari ini Pak? Hati-hati ya Pak. Saya tunggu hasilnya!"),
            });

            WriteSlides(so.FindProperty("level2WonSlides"), new[]
            {
                MakeSlide(CutsceneUI.BgType.Laut, Color.white, CutsceneUI.FisherPoseType.Senang, CutsceneUI.JuraganPoseType.Senang, CutsceneUI.SpeakerSide.RightJuragan, "Juragan",
                    "Wahh mantap Pak Asep!! Ikannya segar-segar! Andai saya punya pekerja kayak Bapak setiap hari!"),
                MakeSlide(CutsceneUI.BgType.FamilyDiningCG, new Color(1f, 0.98f, 0.93f, 1f), CutsceneUI.FisherPoseType.None, CutsceneUI.JuraganPoseType.None, CutsceneUI.SpeakerSide.Narrator, "Ibu",
                    "Terima kasih banyak ya Pak... Ekonomi kita mulai membaik, semoga kejadian sebelumnya tidak terulang.."),
                MakeSlide(CutsceneUI.BgType.FamilyDiningCG, new Color(1f, 0.98f, 0.93f, 1f), CutsceneUI.FisherPoseType.None, CutsceneUI.JuraganPoseType.None, CutsceneUI.SpeakerSide.Narrator, "Pak Asep",
                    "Pasti Bu, Bapak menyesal... Bapak gabakal ngulangin lagi..."),
                MakeSlide(CutsceneUI.BgType.Dark, Color.black, CutsceneUI.FisherPoseType.None, CutsceneUI.JuraganPoseType.None, CutsceneUI.SpeakerSide.Narrator, "Narator",
                    "Pak Asep kalah jiwa dan raga. Utang melilit, keluarga kecewa, namun ia tidak lari. Kesempatan yang diberikan Juragan menjadi semangat yang membara di dalam diri Pak Asep. Kerja keras yang Pak Asep berikan dapat membawa kesejahteraan keluarganya kembali. Pak Asep menang bukan karena ia jatuh, ia menang karena ia dapat bangkit."),
            });

            WriteSlides(so.FindProperty("lostSlides"), new[]
            {
                MakeSlide(CutsceneUI.BgType.Pantai, new Color(0.95f, 0.86f, 0.82f, 1f), CutsceneUI.FisherPoseType.Sedih, CutsceneUI.JuraganPoseType.Default, CutsceneUI.SpeakerSide.LeftFisher, "Pak Asep",
                    "Maaf ya Pak, Asep gagal ngejar setoran. Besok boleh Asep tebus ga Pak?"),
                MakeSlide(CutsceneUI.BgType.Pantai, new Color(0.96f, 0.90f, 0.85f, 1f), CutsceneUI.FisherPoseType.Default, CutsceneUI.JuraganPoseType.Senang, CutsceneUI.SpeakerSide.RightJuragan, "Juragan",
                    "Bapak kasih kesempatan satu hari lagi ya Sep. Sekarang kamu pulang dulu aja, bawa ikannya, makan sama keluargamu."),
                MakeSlide(CutsceneUI.BgType.FamilyDiningCG, new Color(1f, 0.90f, 0.82f, 1f), CutsceneUI.FisherPoseType.None, CutsceneUI.JuraganPoseType.None, CutsceneUI.SpeakerSide.Narrator, "Pak Asep",
                    "Dek, Bu, Bapak izin buat mancing lagi ya buat lunasin setoran Juragan. Hari ini Bapak belom bisa nyampe target yang Juragan mau soalnya..."),
            });

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(ui);
            return ui;
        }

        private static CreditsUI BuildCreditsPanel(Transform canvasTf, Font fontDisplay, Font fontBody, Sprite uiSprite, string preservedCredits)
        {
            Transform old = canvasTf.Find("CreditsPanel");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            GameObject root = new GameObject("CreditsPanel", typeof(RectTransform), typeof(Image), typeof(UiGradient), typeof(CanvasGroup), typeof(CreditsUI));
            Undo.RegisterCreatedObjectUndo(root, "Create CreditsPanel");
            root.transform.SetParent(canvasTf, false);
            StretchFull((RectTransform)root.transform);

            root.GetComponent<Image>().color = Color.white;
            root.GetComponent<UiGradient>().Configure(UiGradient.Direction.Vertical, ColNavyDeep, ColNavy);

            CanvasGroup cg = root.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;

            // Viewport gulung teks
            GameObject vp = new GameObject("ScrollViewport", typeof(RectTransform), typeof(RectMask2D));
            Undo.RegisterCreatedObjectUndo(vp, "Create Credits Viewport");
            vp.transform.SetParent(root.transform, false);
            RectTransform vpRt = (RectTransform)vp.transform;
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(120f, 96f);
            vpRt.offsetMax = new Vector2(-120f, -80f);

            GameObject content = new GameObject("ScrollContent", typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(content, "Create Credits ScrollContent");
            content.transform.SetParent(vp.transform, false);
            RectTransform cRt = (RectTransform)content.transform;
            cRt.anchorMin = cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.anchoredPosition = new Vector2(0f, -540f);
            cRt.sizeDelta = new Vector2(1240f, 1600f);

            Text cTxt = content.GetComponent<Text>();
            StyleText(cTxt, fontBody, 28, ColCream, TextAnchor.UpperCenter);
            cTxt.lineSpacing = 1.25f;
            cTxt.raycastTarget = false;

            // Petunjuk bawah kiri
            GameObject hintGo = new GameObject("SpeedHint", typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(hintGo, "Create Credits SpeedHint");
            hintGo.transform.SetParent(root.transform, false);
            RectTransform hRt = (RectTransform)hintGo.transform;
            hRt.anchorMin = hRt.anchorMax = new Vector2(0f, 0f);
            hRt.pivot = new Vector2(0f, 0f);
            hRt.anchoredPosition = new Vector2(40f, 26f);
            hRt.sizeDelta = new Vector2(560f, 38f);
            Text hTxt = hintGo.GetComponent<Text>();
            StyleText(hTxt, fontBody, 20, ColYellow, TextAnchor.MiddleLeft);
            hTxt.text = "Tahan Spasi / Klik untuk mempercepat";
            hTxt.raycastTarget = false;

            // Tombol Kembali ke Menu (kanan bawah)
            GameObject skipGo = new GameObject("BackToMenuButton", typeof(RectTransform), typeof(Image), typeof(Button));
            Undo.RegisterCreatedObjectUndo(skipGo, "Create Credits BackToMenuButton");
            skipGo.transform.SetParent(root.transform, false);
            RectTransform skRt = (RectTransform)skipGo.transform;
            skRt.anchorMin = skRt.anchorMax = new Vector2(1f, 0f);
            skRt.pivot = new Vector2(1f, 0f);
            skRt.anchoredPosition = new Vector2(-40f, 22f);
            skRt.sizeDelta = new Vector2(280f, 54f);
            Image skImg = skipGo.GetComponent<Image>();
            skImg.color = ColOrange;
            if (uiSprite != null) { skImg.sprite = uiSprite; skImg.type = Image.Type.Sliced; }
            EnsureOutlineAndShadow(skipGo, ColBrown, 3f, 5f);
            Button skipBtn = skipGo.GetComponent<Button>();
            skipBtn.targetGraphic = skImg;
            Text skTxt = CreateStretchText("Text", skipGo.transform, "KEMBALI KE MENU", fontDisplay, 18, ColCream, TextAnchor.MiddleCenter);
            skTxt.raycastTarget = false;

            CreditsUI ui = root.GetComponent<CreditsUI>();
            SerializedObject so = new SerializedObject(ui);
            so.Update();
            so.FindProperty("group").objectReferenceValue = cg;
            so.FindProperty("scrollContent").objectReferenceValue = cRt;
            so.FindProperty("creditsText").objectReferenceValue = cTxt;
            so.FindProperty("skipButton").objectReferenceValue = skipBtn;
            if (!string.IsNullOrWhiteSpace(preservedCredits))
                so.FindProperty("creditsBody").stringValue = preservedCredits;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(ui);
            return ui;
        }

        private static void PolishAndWireEndPanel(EndUI endUI, CutsceneUI cutsceneUI, CreditsUI creditsUI, Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            Transform endTf = endUI.transform;

            // Tambah / rapikan ReasonText di bawah TitleText
            Transform reasonTf = endTf.Find("ReasonText");
            Text reasonTxt;
            if (reasonTf == null)
            {
                GameObject rGo = new GameObject("ReasonText", typeof(RectTransform), typeof(Text));
                Undo.RegisterCreatedObjectUndo(rGo, "Create EndPanel ReasonText");
                rGo.transform.SetParent(endTf, false);
                reasonTf = rGo.transform;
                reasonTxt = rGo.GetComponent<Text>();
            }
            else
            {
                reasonTxt = reasonTf.GetComponent<Text>();
            }
            RectTransform rRt = (RectTransform)reasonTf;
            rRt.anchorMin = rRt.anchorMax = new Vector2(0.5f, 0.5f);
            rRt.pivot = new Vector2(0.5f, 0.5f);
            rRt.anchoredPosition = new Vector2(0f, 34f);
            rRt.sizeDelta = new Vector2(880f, 68f);
            StyleText(reasonTxt, fontBody, 26, ColYellow, TextAnchor.MiddleCenter);
            reasonTxt.raycastTarget = false;

            // Rapikan NextLevelButton agar mencolok sesuai tema FINAL ACC
            Transform nextTf = endTf.Find("NextLevelButton");
            if (nextTf != null)
            {
                RectTransform nRt = (RectTransform)nextTf;
                nRt.anchorMin = nRt.anchorMax = new Vector2(0.5f, 0.5f);
                nRt.pivot = new Vector2(0.5f, 0.5f);
                nRt.anchoredPosition = new Vector2(0f, -68f);
                nRt.sizeDelta = new Vector2(310f, 68f);
                Image nImg = nextTf.GetComponent<Image>();
                if (nImg != null)
                {
                    nImg.color = ColOrange;
                    if (uiSprite != null) { nImg.sprite = uiSprite; nImg.type = Image.Type.Sliced; }
                }
                EnsureOutlineAndShadow(nextTf.gameObject, ColBrown, 4f, 6f);
                Text nTxt = nextTf.GetComponentInChildren<Text>(true);
                if (nTxt != null)
                {
                    nTxt.text = "LANJUT";
                    StyleText(nTxt, fontDisplay, 24, ColCream, TextAnchor.MiddleCenter);
                }
            }

            SerializedObject so = new SerializedObject(endUI);
            so.Update();
            so.FindProperty("reasonText").objectReferenceValue = reasonTxt;
            so.FindProperty("cutscene").objectReferenceValue = cutsceneUI;
            so.FindProperty("credits").objectReferenceValue = creditsUI;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(endUI);
        }

        private static void NormalizeOverlayOrder(Transform canvasTf, Transform cutsceneTf, Transform creditsTf)
        {
            // Urutan pasti: ...HUD & EndPanel -> Tutorial -> TitlePanel -> CutscenePanel -> CreditsPanel -> PauseOverlay -> SettingsPanel
            string[] orderedTop =
            {
                "TutorialDimOverlay", "TutorialHighlight", "TutorialPanel",
                "TitlePanel"
            };
            foreach (string nm in orderedTop)
            {
                Transform t = canvasTf.Find(nm);
                if (t != null) t.SetAsLastSibling();
            }
            if (cutsceneTf != null) cutsceneTf.SetAsLastSibling();
            if (creditsTf != null) creditsTf.SetAsLastSibling();

            Transform pause = canvasTf.Find("PauseOverlay");
            Transform settings = canvasTf.Find("SettingsPanel");
            if (pause != null) pause.SetAsLastSibling();
            if (settings != null) settings.SetAsLastSibling();
        }

        private static GameObject BuildEnvBgGroup(string name, Transform parent, Color skyTop, Color skyWarm, Sprite envBg, Sprite sun, Sprite cloud, float bgHeight)
        {
            GameObject grp = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(grp, "Create " + name);
            grp.transform.SetParent(parent, false);
            StretchFull((RectTransform)grp.transform);

            GameObject sky = CreateStretchImage("Sky", grp.transform, null, Color.white);
            sky.GetComponent<Image>().raycastTarget = false;
            sky.AddComponent<UiGradient>().Configure(UiGradient.Direction.Vertical, skyTop, skyWarm);

            if (sun != null)
            {
                GameObject sGo = CreateImage("Sun", grp.transform, sun, Color.white);
                RectTransform srt = (RectTransform)sGo.transform;
                srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f);
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.anchoredPosition = new Vector2(0f, -380f);
                srt.sizeDelta = new Vector2(260f, 256f);
            }
            if (cloud != null)
            {
                GameObject cGo = CreateImage("Cloud", grp.transform, cloud, new Color(1f, 0.94f, 0.88f, 0.85f));
                RectTransform crt = (RectTransform)cGo.transform;
                crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 1f);
                crt.pivot = new Vector2(0.5f, 0.5f);
                crt.anchoredPosition = new Vector2(-280f, -190f);
                crt.sizeDelta = new Vector2(346f, 169f);
            }
            if (envBg != null)
            {
                GameObject bGo = CreateImage("EnvBg", grp.transform, envBg, Color.white);
                RectTransform brt = (RectTransform)bGo.transform;
                brt.anchorMin = new Vector2(0f, 0f);
                brt.anchorMax = new Vector2(1f, 0f);
                brt.pivot = new Vector2(0.5f, 0f);
                brt.anchoredPosition = Vector2.zero;
                brt.sizeDelta = new Vector2(0f, bgHeight);
            }

            // Scrim halus bawah agar dialog terbaca tajam
            GameObject scrim = new GameObject("BottomScrim", typeof(RectTransform), typeof(Image), typeof(UiGradient));
            Undo.RegisterCreatedObjectUndo(scrim, "Create BottomScrim");
            scrim.transform.SetParent(grp.transform, false);
            RectTransform scRt = (RectTransform)scrim.transform;
            scRt.anchorMin = new Vector2(0f, 0f);
            scRt.anchorMax = new Vector2(1f, 0f);
            scRt.pivot = new Vector2(0.5f, 0f);
            scRt.anchoredPosition = Vector2.zero;
            scRt.sizeDelta = new Vector2(0f, 380f);
            scrim.GetComponent<Image>().raycastTarget = false;
            scrim.GetComponent<UiGradient>().Configure(
                UiGradient.Direction.Vertical,
                new Color(ColNavyDeep.r, ColNavyDeep.g, ColNavyDeep.b, 0f),
                new Color(ColNavyDeep.r, ColNavyDeep.g, ColNavyDeep.b, 0.78f));

            return grp;
        }

        private static RectTransform CreateCharacterRoot(string name, Transform parent, Vector2 anchor, Vector2 pos, float scale)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = Vector2.zero;
            rt.localScale = new Vector3(scale, scale, 1f);
            return rt;
        }

        private static GameObject CopyFisherPose(Transform parent, string scenePoseName, string label)
        {
            GameObject poseGo = new GameObject("Fisher_" + label, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(poseGo, "Create Fisher_" + label);
            poseGo.transform.SetParent(parent, false);
            RectTransform rootRt = (RectTransform)poseGo.transform;
            rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.anchoredPosition = Vector2.zero;
            rootRt.sizeDelta = Vector2.zero;

            GameObject fisherGo = GameObject.Find("Fisherman");
            Transform srcPose = fisherGo != null ? fisherGo.transform.Find("Visual/" + scenePoseName) : null;
            if (srcPose != null)
            {
                SpriteRenderer[] parts = srcPose
                    .GetComponentsInChildren<SpriteRenderer>(true)
                    .Where(sr => sr != null && sr.enabled && sr.gameObject.activeSelf && sr.sprite != null)
                    .OrderBy(sr => sr.sortingOrder)
                    .ToArray();

                foreach (SpriteRenderer sr in parts)
                {
                    Sprite sp = sr.sprite;
                    float ppu = sp.pixelsPerUnit > 0f ? sp.pixelsPerUnit : 108f;
                    GameObject partGo = CreateImage(sr.gameObject.name, rootRt, sp, sr.color);
                    RectTransform prt = (RectTransform)partGo.transform;
                    prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
                    prt.pivot = new Vector2(
                        sp.rect.width > 0f ? sp.pivot.x / sp.rect.width : 0.5f,
                        sp.rect.height > 0f ? sp.pivot.y / sp.rect.height : 0.5f);
                    Vector3 lp = sr.transform.localPosition;
                    Vector3 ls = sr.transform.localScale;
                    prt.anchoredPosition = new Vector2(lp.x * ppu, lp.y * ppu);
                    prt.sizeDelta = new Vector2(sp.rect.width, sp.rect.height);
                    prt.localRotation = sr.transform.localRotation;
                    prt.localScale = new Vector3(sr.flipX ? -ls.x : ls.x, sr.flipY ? -ls.y : ls.y, ls.z);
                    partGo.GetComponent<Image>().preserveAspect = true;
                }
            }

            poseGo.SetActive(false);
            return poseGo;
        }

        private static GameObject CopyJuraganPose(Transform canvasTf, Transform parent, string poseName)
        {
            Transform src = canvasTf.Find("Juragan/Body/" + poseName);
            GameObject clone;
            if (src != null)
            {
                clone = Object.Instantiate(src.gameObject, parent, false);
                Undo.RegisterCreatedObjectUndo(clone, "Clone Juragan_" + poseName);
                clone.name = "Juragan_" + poseName;
                RectTransform rt = (RectTransform)clone.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, 240f);
                foreach (Graphic g in clone.GetComponentsInChildren<Graphic>(true))
                    g.raycastTarget = false;
            }
            else
            {
                clone = new GameObject("Juragan_" + poseName, typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(clone, "Create Juragan_" + poseName);
                clone.transform.SetParent(parent, false);
            }

            clone.SetActive(false);
            return clone;
        }

        private static CutsceneUI.Slide MakeSlide(
            CutsceneUI.BgType bg, Color tint,
            CutsceneUI.FisherPoseType fisher, CutsceneUI.JuraganPoseType juragan,
            CutsceneUI.SpeakerSide side, string speaker, string dialogue)
        {
            return new CutsceneUI.Slide
            {
                background = bg,
                bgTint = tint,
                fisherPose = fisher,
                juraganPose = juragan,
                speakerSide = side,
                speakerName = speaker,
                dialogue = dialogue
            };
        }

        private static void WriteSlides(SerializedProperty arrProp, CutsceneUI.Slide[] slides)
        {
            if (arrProp == null || !arrProp.isArray) return;
            arrProp.arraySize = slides.Length;
            for (int i = 0; i < slides.Length; i++)
            {
                SerializedProperty el = arrProp.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("background").enumValueIndex = (int)slides[i].background;
                el.FindPropertyRelative("customSprite").objectReferenceValue = slides[i].customSprite;
                el.FindPropertyRelative("bgTint").colorValue = slides[i].bgTint;
                el.FindPropertyRelative("fisherPose").enumValueIndex = (int)slides[i].fisherPose;
                el.FindPropertyRelative("juraganPose").enumValueIndex = (int)slides[i].juraganPose;
                el.FindPropertyRelative("speakerSide").enumValueIndex = (int)slides[i].speakerSide;
                el.FindPropertyRelative("speakerName").stringValue = slides[i].speakerName;
                el.FindPropertyRelative("dialogue").stringValue = slides[i].dialogue;
            }
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static GameObject CreateStretchImage(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject go = CreateImage(name, parent, sprite, color);
            StretchFull((RectTransform)go.transform);
            return go;
        }

        private static GameObject CreateImage(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static GameObject CreateAnchoredBar(string name, Transform parent, bool top, float height, Color color)
        {
            GameObject go = CreateImage(name, parent, null, color);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rt.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);
            return go;
        }

        private static GameObject CreateCenteredBox(string name, Transform parent, Vector2 pos, Vector2 size, Color color, Sprite sprite)
        {
            GameObject go = CreateImage(name, parent, sprite, color);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            if (sprite != null) go.GetComponent<Image>().type = Image.Type.Sliced;
            return go;
        }

        private static Text CreateStretchText(string name, Transform parent, string content, Font font, int size, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            StretchFull((RectTransform)go.transform);
            Text t = go.GetComponent<Text>();
            t.text = content;
            StyleText(t, font, size, color, align);
            return t;
        }

        private static void StyleText(Text t, Font font, int size, Color color, TextAnchor align)
        {
            if (t == null) return;
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
        }

        private static void EnsureOutlineAndShadow(GameObject go, Color color, float outlinePx, float shadowPx)
        {
            Outline o = go.GetComponent<Outline>() ?? Undo.AddComponent<Outline>(go);
            o.effectColor = color;
            o.effectDistance = new Vector2(outlinePx, -outlinePx);

            Shadow s = go.GetComponent<Shadow>() ?? Undo.AddComponent<Shadow>(go);
            s.effectColor = new Color(color.r, color.g, color.b, 0.9f);
            s.effectDistance = new Vector2(shadowPx, -shadowPx);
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
