using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Senayan.EditorTools
{
    /// <summary>
    /// Fase 6 (1-klik, non-destruktif terhadap Fase 4 & Fase 5!):
    /// 1. Naikkan harga Final Upgrade (Level 3) di Shop Main.unity (+10k s/d +15k)
    /// 2. Sambungkan referensi DayCycle.rhythm & LocationController.dayCycle (antrean Magrib & blokir transisi menjelang magrib)
    /// 3. Tambahkan langkah pengingat pertama kali set pancing putus (Step.TackleBrokenHint) ke TutorialUI tanpa menimpa langkah lain
    /// 4. Bangun Mini-Cutscene berlayar Dermaga <-> Melaut pada TravelOverlay & sambungkan ke DockUI!
    /// </summary>
    public static class SenayanFase6Setup
    {
        private static readonly Color ColCream    = Hex("#F6EFE2");
        private static readonly Color ColNavy     = Hex("#243248");
        private static readonly Color ColNavyDeep = Hex("#101A2B");
        private static readonly Color ColSkyTop   = Hex("#16284F");
        private static readonly Color ColSkyWarm  = Hex("#D46A46");
        private static readonly Color ColSeaBack  = Hex("#1A3B63");
        private static readonly Color ColSeaFront = Hex("#142C4C");
        private static readonly Color ColOrange   = Hex("#E8743B");
        private static readonly Color ColBrown    = Hex("#3B2B23");
        private static readonly Color ColWood     = Hex("#6A3D26");
        private static readonly Color ColYellow   = Hex("#F6C96E");

        [MenuItem("Senayan/Fase 6 - Polish Ekonomi Laut, Rhythm, Travel & Magrib", false, 60)]
        public static void SetupFase6()
        {
            RunFase6(travelOnly: false, showDialog: true);
        }

        public static void ApplyRealBoatToTravelSilent()
        {
            RunFase6(travelOnly: true, showDialog: false);
        }

        private static void RunFase6(bool travelOnly, bool showDialog)
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Senayan Setup", "Matikan Play Mode dulu (klik ▶) sebelum menjalankan setup.", "OK");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            Canvas canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            Shop shop = Object.FindFirstObjectByType<Shop>(FindObjectsInactive.Include);
            DayCycle dayCycle = Object.FindFirstObjectByType<DayCycle>(FindObjectsInactive.Include);
            LocationController location = Object.FindFirstObjectByType<LocationController>(FindObjectsInactive.Include);
            RhythmFinish rhythm = Object.FindFirstObjectByType<RhythmFinish>(FindObjectsInactive.Include);
            DockUI dockUI = Object.FindFirstObjectByType<DockUI>(FindObjectsInactive.Include);
            TutorialUI tutUI = Object.FindFirstObjectByType<TutorialUI>(FindObjectsInactive.Include);

            if (!scene.IsValid() || canvas == null)
            {
                EditorUtility.DisplayDialog("Senayan Setup", "Pastikan scene Main.unity terbuka dan memiliki Canvas.", "OK");
                return;
            }

            Font fontDisplay = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/Silkscreen-Bold.ttf");
            Font fontBody    = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/PixelifySans.ttf") ?? fontDisplay;
            Sprite uiSprite  = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(travelOnly ? "Senayan - Pasang Perahu Asli di TravelOverlay" : "Senayan - Fase 6 Polish");
            int undoGroup = Undo.GetCurrentGroup();

            if (!travelOnly)
            {
                // 1. Update harga Final Upgrade (Level 3) +10k..15k di Shop Main.unity
                if (shop != null) ApplyFinalUpgradePrices(shop);

                // 2. Wire DayCycle.rhythm & LocationController.dayCycle
                if (dayCycle != null && rhythm != null) WireRef(dayCycle, "rhythm", rhythm);
                if (location != null && dayCycle != null) WireRef(location, "dayCycle", dayCycle);

                // 3. Tambahkan Step.TackleBrokenHint ke TutorialUI secara non-destruktif
                if (tutUI != null) EnsureTackleBrokenTutorialStep(tutUI, canvas.transform);
            }

            // 4. Bangun Mini-Cutscene TravelOverlay (Dermaga <-> Melaut) memakai Prop_Perahu.png asli!
            if (dockUI != null) BuildTravelMiniCutscene(canvas.transform, dockUI, fontDisplay, fontBody, uiSprite);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);

            if (travelOnly)
            {
                if (showDialog)
                {
                    EditorUtility.DisplayDialog(
                        "Perahu Asli Terpasang!",
                        "Asset perahu asli dari Env_Laut_BG (Prop_Perahu.png) sudah dipasang ke layar berlayar Dermaga <-> Melaut!\n\nTekan Ctrl+S lalu Play (▶) untuk cek!",
                        "Siap!");
                }
                return;
            }

            Debug.Log("[SenayanFase6Setup] Fase 6 selesai: Harga Lv3, Harga Ikan Laut, Rhythm Laut, Travel Mini-Cutscene, Antrean Magrib & Pengingat Set Pancing siap!");
            EditorUtility.DisplayDialog(
                "Fase 6 Selesai!",
                "Semua perbaikan Fase 6 sudah dipasang rapi (Fase 4 & Fase 5 tetap utuh!):\n\n" +
                "• Harga Final Upgrade Lv3: Joran 95k, Kail 75k, Senar 55k, Box Es 50k\n" +
                "• Harga Ikan Zona Laut diseimbangkan (Tongkol 16k, Cakalang 38k, Tenggiri 75k, Tuna 135k; Pantai tetap)\n" +
                "• Rhythm Zona Laut berpola dinamis (2x, 3x, full spam rush) dengan not burst keemasan\n" +
                "• Mini-Cutscene perahu asli (Prop_Perahu.png) & nelayan berlayar saat Ke Dermaga / Melaut\n" +
                "• Antrean Magrib tanpa celah saat strike/Box Es penuh + blokir transisi menjelang magrib\n" +
                "• Dialog pengingat upgrade otomatis saat pertama kali senar/set pancing putus\n\n" +
                "Tekan Ctrl+S lalu klik Play (▶) untuk tes!",
                "Siap!");
        }

        private static void ApplyFinalUpgradePrices(Shop shop)
        {
            SerializedObject so = new SerializedObject(shop);
            so.Update();
            SerializedProperty upgradesProp = so.FindProperty("upgrades");
            if (upgradesProp != null && upgradesProp.isArray)
            {
                for (int i = 0; i < upgradesProp.arraySize; i++)
                {
                    SerializedProperty up = upgradesProp.GetArrayElementAtIndex(i);
                    Shop.UpgradeType type = (Shop.UpgradeType)up.FindPropertyRelative("type").enumValueIndex;
                    SerializedProperty prices = up.FindPropertyRelative("prices");
                    if (prices == null || !prices.isArray || prices.arraySize < 2) continue;

                    switch (type)
                    {
                        case Shop.UpgradeType.Joran:
                            prices.GetArrayElementAtIndex(0).intValue = 25000;
                            prices.GetArrayElementAtIndex(1).intValue = 95000;
                            break;
                        case Shop.UpgradeType.Kail:
                            prices.GetArrayElementAtIndex(0).intValue = 20000;
                            prices.GetArrayElementAtIndex(1).intValue = 75000;
                            break;
                        case Shop.UpgradeType.Senar:
                            prices.GetArrayElementAtIndex(0).intValue = 15000;
                            prices.GetArrayElementAtIndex(1).intValue = 55000;
                            break;
                        case Shop.UpgradeType.BoxEs:
                            prices.GetArrayElementAtIndex(0).intValue = 10000;
                            prices.GetArrayElementAtIndex(1).intValue = 50000;
                            break;
                    }
                }
            }
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(shop);
        }

        private static void EnsureTackleBrokenTutorialStep(TutorialUI tutUI, Transform canvasTf)
        {
            SerializedObject so = new SerializedObject(tutUI);
            so.Update();
            SerializedProperty stepsProp = so.FindProperty("steps");
            if (stepsProp == null || !stepsProp.isArray) return;

            int existingIdx = -1;
            for (int i = 0; i < stepsProp.arraySize; i++)
            {
                SerializedProperty el = stepsProp.GetArrayElementAtIndex(i);
                if (el.FindPropertyRelative("step").enumValueIndex == (int)Tutorial.Step.TackleBrokenHint)
                {
                    existingIdx = i;
                    break;
                }
            }

            if (existingIdx < 0)
            {
                existingIdx = stepsProp.arraySize;
                stepsProp.arraySize++;
            }

            RectTransform baitHud = canvasTf.Find("BaitHud") as RectTransform;
            SerializedProperty elem = stepsProp.GetArrayElementAtIndex(existingIdx);
            elem.FindPropertyRelative("step").enumValueIndex = (int)Tutorial.Step.TackleBrokenHint;
            elem.FindPropertyRelative("text").stringValue =
                "Senar putus! Stok Set Pancing berkurang. Jangan lupa upgrade Senar & Kail di Dermaga supaya lebih kuat!";
            elem.FindPropertyRelative("highlightTarget").objectReferenceValue = baitHud;
            elem.FindPropertyRelative("panelPosition").vector2Value = new Vector2(-520f, -305f);
            elem.FindPropertyRelative("pointerSide").enumValueIndex = (int)TutorialUI.PointerSide.Bottom;
            elem.FindPropertyRelative("hidePanel").boolValue = false;

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(tutUI);
        }

        private static void BuildTravelMiniCutscene(Transform canvasTf, DockUI dockUI, Font fontDisplay, Font fontBody, Sprite uiSprite)
        {
            Transform overlayTf = canvasTf.Find("TravelOverlay");
            if (overlayTf == null) return;

            // Selamatkan TravelBar (beserta TravelFill yang sudah di-wire ke DockUI!)
            Transform travelBar = overlayTf.Find("TravelBar");

            // Hapus dekorasi mini-cutscene lama jika di-run ulang
            string[] oldDecor = { "TravelSky", "TravelSun", "TravelCloud1", "TravelCloud2", "TravelSeaBack", "TravelBoat", "TravelSeaFront", "TravelTitleText", "TravelLetterboxTop", "TravelLetterboxBottom" };
            foreach (string nm in oldDecor)
            {
                Transform ch = overlayTf.Find(nm);
                if (ch != null) Undo.DestroyObjectImmediate(ch.gameObject);
            }

            // Root backdrop opaque
            Image rootImg = overlayTf.GetComponent<Image>();
            if (rootImg != null)
            {
                Undo.RecordObject(rootImg, "Style TravelOverlay Root");
                rootImg.color = ColNavyDeep;
            }

            Sprite sunSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/Env_Langit_Matahari.png");
            Sprite cld1      = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/Env_Langit_Awan_01.png");
            Sprite cld2      = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/Env_Langit_Awan_02.png");

            // 1. Langit senja gradien
            GameObject sky = CreateStretchImage("TravelSky", overlayTf, null, Color.white);
            sky.AddComponent<UiGradient>().Configure(UiGradient.Direction.Vertical, ColSkyTop, ColSkyWarm);

            // 2. Matahari senja di tengah cakrawala
            if (sunSprite != null)
            {
                GameObject sun = CreateImage("TravelSun", overlayTf, sunSprite, Color.white);
                RectTransform srt = (RectTransform)sun.transform;
                srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.anchoredPosition = new Vector2(0f, 80f);
                srt.sizeDelta = new Vector2(280f, 276f);
            }

            // 3. Dua awan parallax
            RectTransform cloud1Rt = null;
            if (cld1 != null)
            {
                GameObject c1 = CreateImage("TravelCloud1", overlayTf, cld1, new Color(1f, 0.94f, 0.88f, 0.86f));
                cloud1Rt = (RectTransform)c1.transform;
                cloud1Rt.anchorMin = cloud1Rt.anchorMax = new Vector2(0.5f, 0.5f);
                cloud1Rt.pivot = new Vector2(0.5f, 0.5f);
                cloud1Rt.anchoredPosition = new Vector2(240f, 270f);
                cloud1Rt.sizeDelta = new Vector2(360f, 176f);
            }

            RectTransform cloud2Rt = null;
            if (cld2 != null)
            {
                GameObject c2 = CreateImage("TravelCloud2", overlayTf, cld2, new Color(1f, 0.92f, 0.84f, 0.72f));
                cloud2Rt = (RectTransform)c2.transform;
                cloud2Rt.anchorMin = cloud2Rt.anchorMax = new Vector2(0.5f, 0.5f);
                cloud2Rt.pivot = new Vector2(0.5f, 0.5f);
                cloud2Rt.anchoredPosition = new Vector2(-280f, 185f);
                cloud2Rt.sizeDelta = new Vector2(290f, 142f);
            }

            // 4. Satu warna air laut yang menyatu mulus (sesuai biru laut Env_Laut_BG) tanpa garis potong di belakang perahu!
            GameObject seaBack = CreateImage("TravelSeaBack", overlayTf, null, Color.white);
            RectTransform sbRt = (RectTransform)seaBack.transform;
            sbRt.anchorMin = new Vector2(0f, 0f);
            sbRt.anchorMax = new Vector2(1f, 0.5f);
            sbRt.offsetMin = Vector2.zero;
            sbRt.offsetMax = new Vector2(0f, 10f);
            seaBack.AddComponent<UiGradient>().Configure(UiGradient.Direction.Vertical, Hex("#16528A"), Hex("#0F3866"));

            // 5. Perahu + Nelayan in-game (melaju & terombang-ambing ombak!)
            GameObject boatGo = new GameObject("TravelBoat", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(boatGo, "Create TravelBoat");
            boatGo.transform.SetParent(overlayTf, false);
            RectTransform boatRt = (RectTransform)boatGo.transform;
            boatRt.anchorMin = boatRt.anchorMax = new Vector2(0.5f, 0.5f);
            boatRt.pivot = new Vector2(0.5f, 0.5f);
            boatRt.anchoredPosition = new Vector2(0f, -55f);
            boatRt.sizeDelta = Vector2.zero;
            boatRt.localScale = Vector3.one;

            // Rig Nelayan in-game berdiri di dalam perahu asli
            GameObject fisherSeat = new GameObject("FisherInBoat", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(fisherSeat, "Create FisherInBoat");
            fisherSeat.transform.SetParent(boatRt, false);
            RectTransform fsRt = (RectTransform)fisherSeat.transform;
            fsRt.anchorMin = fsRt.anchorMax = new Vector2(0.5f, 0.5f);
            fsRt.pivot = new Vector2(0.5f, 0f);
            fsRt.anchoredPosition = new Vector2(20f, -12f);
            fsRt.sizeDelta = Vector2.zero;
            fsRt.localScale = new Vector3(0.50f, 0.50f, 1f);
            CopyFisherDefaultParts(fsRt);

            // Asset perahu asli dari artist (diambil dari Env_Laut_BG.png -> Prop_Perahu.png)!
            Sprite boatSprite = LoadOrImportBoatSprite("Assets/_Project/Art/Environment/Prop_Perahu.png");
            if (boatSprite != null)
            {
                GameObject hull = CreateImage("BoatHull", boatRt, boatSprite, Color.white);
                hull.GetComponent<Image>().preserveAspect = true;
                RectTransform hRt = (RectTransform)hull.transform;
                hRt.anchorMin = hRt.anchorMax = new Vector2(0.5f, 0.5f);
                hRt.pivot = new Vector2(0.5f, 0.5f);
                hRt.anchoredPosition = new Vector2(0f, -8f);
                hRt.sizeDelta = new Vector2(540f, 124f);
            }
            else
            {
                GameObject hull = CreateImage("BoatHull", boatRt, uiSprite, ColWood);
                hull.GetComponent<Image>().type = Image.Type.Sliced;
                RectTransform hRt = (RectTransform)hull.transform;
                hRt.anchorMin = hRt.anchorMax = new Vector2(0.5f, 0.5f);
                hRt.pivot = new Vector2(0.5f, 0.5f);
                hRt.anchoredPosition = new Vector2(8f, -14f);
                hRt.sizeDelta = new Vector2(290f, 52f);
                EnsureOutlineAndShadow(hull, ColBrown, 3f, 4f);
            }

            // 6. Gradien gelap halus HANYA di bawah dekat loading bar (jauh di bawah perahu, tidak memotong warna air laut!)
            GameObject seaFront = CreateImage("TravelSeaFront", overlayTf, null, Color.white);
            RectTransform sfRt = (RectTransform)seaFront.transform;
            sfRt.anchorMin = new Vector2(0f, 0f);
            sfRt.anchorMax = new Vector2(1f, 0f);
            sfRt.pivot = new Vector2(0.5f, 0f);
            sfRt.anchoredPosition = Vector2.zero;
            sfRt.sizeDelta = new Vector2(0f, 250f);
            seaFront.AddComponent<UiGradient>().Configure(
                UiGradient.Direction.Vertical,
                new Color(ColNavyDeep.r, ColNavyDeep.g, ColNavyDeep.b, 0f),
                new Color(ColNavyDeep.r, ColNavyDeep.g, ColNavyDeep.b, 0.85f));

            // 7. Letterbox tipis sinematik
            CreateBar("TravelLetterboxTop", overlayTf, true, 54f, ColNavyDeep);
            CreateBar("TravelLetterboxBottom", overlayTf, false, 54f, ColNavyDeep);

            // 8. Judul dinamis di atas progress bar
            GameObject titleGo = new GameObject("TravelTitleText", typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(titleGo, "Create TravelTitleText");
            titleGo.transform.SetParent(overlayTf, false);
            RectTransform tRt = (RectTransform)titleGo.transform;
            tRt.anchorMin = tRt.anchorMax = new Vector2(0.5f, 0f);
            tRt.pivot = new Vector2(0.5f, 0.5f);
            tRt.anchoredPosition = new Vector2(0f, 186f);
            tRt.sizeDelta = new Vector2(960f, 48f);
            Text tTxt = titleGo.GetComponent<Text>();
            tTxt.text = "BERLAYAR...";
            if (fontDisplay != null) tTxt.font = fontDisplay;
            tTxt.fontSize = 28;
            tTxt.color = ColCream;
            tTxt.alignment = TextAnchor.MiddleCenter;
            tTxt.raycastTarget = false;
            EnsureOutlineAndShadow(titleGo, ColBrown, 2f, 4f);

            // 9. Posisikan TravelBar rapi di bawah judul
            if (travelBar != null)
            {
                travelBar.SetAsLastSibling();
                RectTransform barRt = (RectTransform)travelBar;
                barRt.anchorMin = barRt.anchorMax = new Vector2(0.5f, 0f);
                barRt.pivot = new Vector2(0.5f, 0.5f);
                barRt.anchoredPosition = new Vector2(0f, 130f);
                barRt.sizeDelta = new Vector2(720f, 26f);
                Image barImg = travelBar.GetComponent<Image>();
                if (barImg != null)
                {
                    barImg.color = ColNavy;
                    if (uiSprite != null) { barImg.sprite = uiSprite; barImg.type = Image.Type.Sliced; }
                }
                EnsureOutlineAndShadow(travelBar.gameObject, ColBrown, 3f, 4f);
            }

            // 10. Pastikan TravelOverlay di atas DockPanel & HUD, tapi SELALU di bawah Tutorial / Title / Cutscene / Credits / Pause / Settings
            overlayTf.SetAsLastSibling();
            foreach (string topName in new[]
            {
                "TutorialDimOverlay", "TutorialHighlight", "TutorialPanel",
                "TitlePanel", "CutscenePanel", "CreditsPanel", "PauseOverlay", "SettingsPanel"
            })
            {
                Transform t = canvasTf.Find(topName);
                if (t != null) t.SetAsLastSibling();
            }

            // 11. Wire ke DockUI
            SerializedObject dso = new SerializedObject(dockUI);
            dso.Update();
            dso.FindProperty("travelTitleText").objectReferenceValue = tTxt;
            dso.FindProperty("travelBoat").objectReferenceValue = boatRt;
            dso.FindProperty("travelCloud1").objectReferenceValue = cloud1Rt;
            dso.FindProperty("travelCloud2").objectReferenceValue = cloud2Rt;
            dso.FindProperty("travelWaveFront").objectReferenceValue = sfRt;
            dso.ApplyModifiedProperties();
            EditorUtility.SetDirty(dockUI);
        }

        private static Sprite LoadOrImportBoatSprite(string assetPath)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.filterMode != FilterMode.Point))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.filterMode = FilterMode.Point;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void CopyFisherDefaultParts(Transform parent)
        {
            GameObject fisherGo = GameObject.Find("Fisherman");
            Transform srcPose = fisherGo != null ? fisherGo.transform.Find("Visual/Pose_Default") : null;
            if (srcPose == null) return;

            SpriteRenderer[] parts = srcPose
                .GetComponentsInChildren<SpriteRenderer>(true)
                .Where(sr => sr != null && sr.enabled && sr.gameObject.activeSelf && sr.sprite != null)
                .OrderBy(sr => sr.sortingOrder)
                .ToArray();

            foreach (SpriteRenderer sr in parts)
            {
                Sprite sp = sr.sprite;
                float ppu = sp.pixelsPerUnit > 0f ? sp.pixelsPerUnit : 108f;
                GameObject partGo = CreateImage(sr.gameObject.name, parent, sp, sr.color);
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

        private static GameObject CreateStretchImage(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject go = CreateImage(name, parent, sprite, color);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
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

        private static void CreateBar(string name, Transform parent, bool top, float height, Color color)
        {
            GameObject go = CreateImage(name, parent, null, color);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rt.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);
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
