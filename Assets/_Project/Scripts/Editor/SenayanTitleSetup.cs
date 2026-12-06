using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Senayan.EditorTools
{
    /// <summary>
    /// Membangun layar Menu Utama (S-02) yang berdiri sendiri & 100% opaque mengikuti Figma 134:3:
    /// - Menutup seluruh HUD gameplay di belakangnya (tidak ada DayHud/RP0/BaitHud/BoxEs yang bocor!)
    /// - Menggunakan langit senja gradien + Env_Pantai_BG + Matahari + Awan + karakter in-game (Char_Fisher_Default_Body)
    ///   yang diposisikan di batu karang sebelah kanan
    /// - Scrim gelap gradien halus di sisi kiri (tanpa garis potong tajam) + tombol editorial kiri
    /// </summary>
    public static class SenayanTitleSetup
    {
        private static readonly Color ColCream     = Hex("#F6EFE2");
        private static readonly Color ColCreamDark = Hex("#EADEC9");
        private static readonly Color ColNavy      = Hex("#243248");
        private static readonly Color ColNavyDeep  = Hex("#141E30");
        private static readonly Color ColSkyTop    = Hex("#15244A");
        private static readonly Color ColSkyWarm   = Hex("#C45D44");
        private static readonly Color ColOrange    = Hex("#E8743B");
        private static readonly Color ColBrown     = Hex("#3B2B23");
        private static readonly Color ColYellow    = Hex("#F6C96E");

        [MenuItem("Senayan/Fase 3B - Fix & Build Dedicated Title Screen (S-02)", false, 32)]
        public static void BuildDedicatedTitleScreen() => RunSetup(true);

        public static void RunSetup(bool showDialog)
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Senayan Title Setup", "Matikan Play Mode dulu (klik ▶) sebelum menjalankan setup.", "OK");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            Canvas canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            TitleUI titleUI = Object.FindFirstObjectByType<TitleUI>(FindObjectsInactive.Include);
            if (!scene.IsValid() || canvas == null || titleUI == null)
            {
                EditorUtility.DisplayDialog("Senayan Title Setup", "Pastikan scene Main.unity terbuka dan memiliki TitlePanel + TitleUI.", "OK");
                return;
            }

            Font fontDisplay = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/Silkscreen-Bold.ttf");
            Font fontBody    = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/PixelifySans.ttf") ?? fontDisplay;
            Sprite uiSprite  = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            Sprite bgPantai  = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/Env_Pantai_BG.png");
            Sprite sunSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/Env_Langit_Matahari.png");
            Sprite cldSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/Env_Langit_Awan_01.png");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Senayan - Build Dedicated Title Screen S-02");
            int undoGroup = Undo.GetCurrentGroup();

            Transform titleTf = titleUI.transform;

            // Matikan Button fullscreen di root TitlePanel jika masih ada
            Button rootBtn = titleTf.GetComponent<Button>();
            if (rootBtn != null)
            {
                Undo.RecordObject(rootBtn, "Disable root TitlePanel Button");
                rootBtn.enabled = false;
            }

            // Selamatkan komponen wajib yang di-wire TitleUI
            Transform titleTxt = FindDeep(titleTf, "TitleText");
            Transform hintTxt  = FindDeep(titleTf, "HintText");
            Transform setBtn   = FindDeep(titleTf, "SettingsButton");
            Transform quitBtn  = FindDeep(titleTf, "QuitButton");

            foreach (Transform t in new[] { titleTxt, hintTxt, setBtn, quitBtn })
            {
                if (t != null && t.parent != titleTf) Undo.SetTransformParent(t, titleTf, "Rescue " + t.name);
            }

            // Bersihkan layer dekorasi lama
            string[] oldNames =
            {
                "LeftScrim", "SubtitlePill", "TaglineText", "StartButton",
                "TitleSkyBg", "TitleSun", "TitleCloud", "TitlePantaiBg", "TitleCharacter", "TitleLeftScrim"
            };
            foreach (string n in oldNames) DestroyChild(titleTf, n);

            // 1. Root TitlePanel: 100% OPAQUE full-screen dusk navy (menutup semua HUD game di belakangnya!)
            RectTransform trt = (RectTransform)titleTf;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            Image rootImg = titleTf.GetComponent<Image>();
            if (rootImg != null)
            {
                Undo.RecordObject(rootImg, "Opaque TitlePanel Backdrop");
                rootImg.color = Color.white;
                rootImg.raycastTarget = true;
            }
            UiGradient rootGrad = titleTf.GetComponent<UiGradient>();
            if (rootGrad == null) rootGrad = Undo.AddComponent<UiGradient>(titleTf.gameObject);
            rootGrad.Configure(UiGradient.Direction.Vertical, ColSkyTop, ColSkyWarm);

            // 2. Matahari senja di kanan cakrawala
            if (sunSprite != null)
            {
                GameObject sunGo = CreateImageLayer("TitleSun", titleTf, sunSprite, Color.white);
                RectTransform srt = (RectTransform)sunGo.transform;
                srt.anchorMin = srt.anchorMax = new Vector2(1f, 1f);
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.anchoredPosition = new Vector2(-410f, -430f);
                srt.sizeDelta = new Vector2(260f, 256f);
            }

            // 3. Awan di langit kanan atas
            if (cldSprite != null)
            {
                GameObject cldGo = CreateImageLayer("TitleCloud", titleTf, cldSprite, new Color(1f, 0.94f, 0.88f, 0.85f));
                RectTransform crt = (RectTransform)cldGo.transform;
                crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
                crt.pivot = new Vector2(0.5f, 0.5f);
                crt.anchoredPosition = new Vector2(-560f, -190f);
                crt.sizeDelta = new Vector2(346f, 169f);
            }

            // 4. Background pantai tajam (Env_Pantai_BG — 1920x888, menempel penuh dari bawah)
            if (bgPantai != null)
            {
                GameObject bgGo = CreateImageLayer("TitlePantaiBg", titleTf, bgPantai, Color.white);
                RectTransform brt = (RectTransform)bgGo.transform;
                brt.anchorMin = new Vector2(0f, 0f);
                brt.anchorMax = new Vector2(1f, 0f);
                brt.pivot = new Vector2(0.5f, 0f);
                brt.anchoredPosition = Vector2.zero;
                brt.sizeDelta = new Vector2(0f, 888f);
            }

            // 5. Scrim gelap gradien halus sisi kiri (alpha 0.92 kiri -> 0.00 di x=1120 — TANPA garis potong tajam!)
            GameObject scrimGo = new GameObject("TitleLeftScrim", typeof(RectTransform), typeof(Image), typeof(UiGradient));
            Undo.RegisterCreatedObjectUndo(scrimGo, "Create TitleLeftScrim");
            scrimGo.transform.SetParent(titleTf, false);
            RectTransform scRt = (RectTransform)scrimGo.transform;
            scRt.anchorMin = new Vector2(0f, 0f);
            scRt.anchorMax = new Vector2(0f, 1f);
            scRt.pivot = new Vector2(0f, 0.5f);
            scRt.offsetMin = new Vector2(0f, 0f);
            scRt.offsetMax = new Vector2(1120f, 0f);
            Image scImg = scrimGo.GetComponent<Image>();
            scImg.color = Color.white;
            scImg.raycastTarget = false;
            scrimGo.GetComponent<UiGradient>().Configure(
                UiGradient.Direction.Horizontal,
                new Color(ColNavyDeep.r, ColNavyDeep.g, ColNavyDeep.b, 0.92f),
                new Color(ColNavyDeep.r, ColNavyDeep.g, ColNavyDeep.b, 0f));

            // 6. Karakter in-game LENGKAP: copy langsung susunan part body dari Fisherman > Visual > Pose_Default
            //    (Rod order 10 -> Body order 11 -> ArmReel order 12 -> HandGrip order 13) dengan posisi & ukuran persis in-game!
            RectTransform charRoot = BuildInGameCharacterRig(titleTf);
            if (charRoot != null) WireRef(titleUI, "characterRoot", charRoot);

            // 7. Editorial UI Stack kiri (x = 140)
            // 7a. Orange Subtitle Pill
            GameObject pill = CreateLeftBox("SubtitlePill", titleTf, new Vector2(140f, 275f), new Vector2(440f, 44f), ColOrange, uiSprite);
            EnsureOutlineAndShadow(pill, ColBrown, 3f, 4f);
            pill.GetComponent<Image>().raycastTarget = false;
            Text pillTxt = CreateStretchText("Text", pill.transform, "3 HARI MELUNASI UTANG JURAGAN", fontBody, 19, ColCream, TextAnchor.MiddleCenter);
            pillTxt.raycastTarget = false;

            // 7b. Judul Besar "SENAYAN"
            if (titleTxt != null)
            {
                RectTransform rt = (RectTransform)titleTxt;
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

            // 7c. Tagline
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

            // 7d. Primary StartButton ("MULAI MELAUT")
            GameObject startGo = CreateLeftBox("StartButton", titleTf, new Vector2(140f, -48f), new Vector2(420f, 80f), ColOrange, uiSprite);
            Button startBtn = startGo.AddComponent<Button>();
            startBtn.targetGraphic = startGo.GetComponent<Image>();
            EnsureOutlineAndShadow(startGo, ColBrown, 4f, 6f);
            Text startTxt = CreateStretchText("Text", startGo.transform, "MULAI MELAUT", fontDisplay, 28, ColCream, TextAnchor.MiddleCenter);
            startTxt.raycastTarget = false;

            WireRef(titleUI, "startButton", startBtn);

            // 7e. Secondary Buttons ("PENGATURAN" & "KELUAR")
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

            // 7f. HintText
            if (hintTxt != null)
            {
                RectTransform rt = (RectTransform)hintTxt;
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

            // Pastikan urutan lapisan akhir rapi:
            // Semua HUD & Tutorial -> TitlePanel -> PauseOverlay -> SettingsPanel
            // (sehingga Menu Utama menutup semua HUD/Tutorial, tapi tombol PENGATURAN tetap muncul di depan Menu Utama!)
            Transform pauseOverlay = canvas.transform.Find("PauseOverlay");
            Transform settingsPanel = canvas.transform.Find("SettingsPanel");
            titleTf.SetAsLastSibling();
            if (pauseOverlay != null) pauseOverlay.SetAsLastSibling();
            if (settingsPanel != null) settingsPanel.SetAsLastSibling();

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = titleTf.gameObject;

            Debug.Log("[SenayanTitleSetup] Dedicated Opaque Menu Utama (S-02) dengan susunan karakter in-game lengkap selesai dipasang.");
            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Menu Utama (S-02) Selesai!",
                    "Menu Utama sudah diperbarui:\n" +
                    "• 100% berdiri sendiri & opaque (tidak ada HUD game bocor di belakangnya)\n" +
                    "• Karakter nelayan di-copy langsung dari susunan in-game Fisherman > Visual > Pose_Default lengkap (Rod, Body, ArmReel, HandGrip) dengan urutan layer & posisi persis in-game!\n" +
                    "• Scrim gelap gradien halus di kiri (tanpa garis potong vertikal)\n" +
                    "• Transisi Mulai Melaut memudar bersih dulu sebelum Tutorial muncul\n\n" +
                    "Tekan Ctrl+S lalu klik Play (▶) untuk cek!",
                    "Siap!");
            }
        }

        /// <summary>
        /// Membaca langsung susunan layer karakter in-game (Fisherman > Visual > Pose_Default) dari scene
        /// dan menyalin setiap part SpriteRenderer (Rod, Body, ArmReel, HandGrip) ke UI Image dengan
        /// urutan sortingOrder, posisi lokal (x PPU), pivot, rotasi, dan ukuran asli yang persis sama.
        /// </summary>
        private static RectTransform BuildInGameCharacterRig(Transform titleTf)
        {
            GameObject rootGo = new GameObject("TitleCharacter", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(rootGo, "Create TitleCharacter Rig");
            rootGo.transform.SetParent(titleTf, false);

            // Pivot di kaki nelayan (0, 0), berdiri di batu karang sebelah kanan.
            RectTransform rootRt = (RectTransform)rootGo.transform;
            rootRt.anchorMin = rootRt.anchorMax = new Vector2(1f, 0f);
            rootRt.pivot = new Vector2(0.5f, 0f);
            rootRt.anchoredPosition = new Vector2(-505f, 165f);
            rootRt.sizeDelta = Vector2.zero;
            rootRt.localScale = new Vector3(1.02f, 1.02f, 1f);

            // Cari sumber pose idle langsung dari karakter Fisherman di scene
            Transform sourcePose = null;
            FishermanPose fisherPose = Object.FindFirstObjectByType<FishermanPose>(FindObjectsInactive.Include);
            if (fisherPose != null)
            {
                SerializedObject poseSo = new SerializedObject(fisherPose);
                SerializedProperty idleLayers = poseSo.FindProperty("idle.layers");
                if (idleLayers != null && idleLayers.objectReferenceValue is GameObject go)
                    sourcePose = go.transform;
            }
            if (sourcePose == null)
            {
                GameObject fisherGo = GameObject.Find("Fisherman");
                if (fisherGo != null) sourcePose = fisherGo.transform.Find("Visual/Pose_Default");
            }

            if (sourcePose != null)
            {
                SpriteRenderer[] parts = sourcePose
                    .GetComponentsInChildren<SpriteRenderer>(true)
                    .Where(sr => sr != null && sr.enabled && sr.gameObject.activeSelf && sr.sprite != null)
                    .OrderBy(sr => sr.sortingOrder)
                    .ToArray();

                foreach (SpriteRenderer sr in parts)
                {
                    Sprite sp = sr.sprite;
                    float ppu = sp.pixelsPerUnit > 0f ? sp.pixelsPerUnit : 108f;

                    GameObject partGo = new GameObject(sr.gameObject.name, typeof(RectTransform), typeof(Image));
                    Undo.RegisterCreatedObjectUndo(partGo, "Copy Fisher Part " + sr.gameObject.name);
                    partGo.transform.SetParent(rootRt, false);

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

                    Image img = partGo.GetComponent<Image>();
                    img.sprite = sp;
                    img.color = sr.color;
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                }

                if (parts.Length > 0)
                {
                    Debug.Log($"[SenayanTitleSetup] Berhasil copy {parts.Length} part dari {sourcePose.name}: {string.Join(", ", parts.Select(p => p.gameObject.name))}");
                    return rootRt;
                }
            }

            // Fallback kalau Fisherman > Visual > Pose_Default tidak ditemukan di scene
            (string name, string path, Vector2 localPos)[] fallbackParts =
            {
                ("Rod",      "Assets/_Project/Art/Characters/Fisher/Default/Char_Fisher_Default_Rod.png",      new Vector2(1.5093f, 2.9213f)),
                ("Body",     "Assets/_Project/Art/Characters/Fisher/Default/Char_Fisher_Default_Body.png",     new Vector2(-0.009f, 2.231f)),
                ("ArmReel",  "Assets/_Project/Art/Characters/Fisher/Default/Char_Fisher_Default_ArmReel.png",  new Vector2(0.269f,  2.657f)),
                ("HandGrip", "Assets/_Project/Art/Characters/Fisher/Default/Char_Fisher_Default_HandGrip.png", new Vector2(0.606f,  2.431f)),
            };
            foreach (var fp in fallbackParts)
            {
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(fp.path);
                if (sp == null) continue;
                float ppu = sp.pixelsPerUnit > 0f ? sp.pixelsPerUnit : 108f;
                GameObject partGo = CreateImageLayer(fp.name, rootRt, sp, Color.white);
                RectTransform prt = (RectTransform)partGo.transform;
                prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
                prt.pivot = new Vector2(0.5f, 0.5f);
                prt.anchoredPosition = fp.localPos * ppu;
                prt.sizeDelta = new Vector2(sp.rect.width, sp.rect.height);
                partGo.GetComponent<Image>().preserveAspect = true;
            }
            return rootRt;
        }

        private static GameObject CreateImageLayer(string name, Transform parent, Sprite sprite, Color color)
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

        private static GameObject CreateLeftBox(string name, Transform parent, Vector2 pos, Vector2 size, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.GetComponent<Image>();
            img.color = color;
            if (sprite != null) { img.sprite = sprite; img.type = Image.Type.Sliced; }
            return go;
        }

        private static Text CreateStretchText(string name, Transform parent, string content, Font font, int size, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            Text t = go.GetComponent<Text>();
            t.text = content;
            StyleText(t, font, size, color, align);
            return t;
        }

        private static void StyleButton(GameObject go, Color bg, Color fg, Font font, int size, Sprite uiSprite)
        {
            Image img = go.GetComponent<Image>();
            if (img != null) { img.color = bg; if (uiSprite != null) { img.sprite = uiSprite; img.type = Image.Type.Sliced; } }
            EnsureOutlineAndShadow(go, ColBrown, 3f, 4f);
            Text t = go.GetComponentInChildren<Text>(true);
            if (t != null) StyleText(t, font, size, fg, TextAnchor.MiddleCenter);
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
            Outline o = go.GetComponent<Outline>();
            if (o == null) o = Undo.AddComponent<Outline>(go);
            o.effectColor = color;
            o.effectDistance = new Vector2(outlinePx, -outlinePx);

            Shadow s = go.GetComponent<Shadow>();
            if (s == null) s = Undo.AddComponent<Shadow>(go);
            s.effectColor = new Color(color.r, color.g, color.b, 0.9f);
            s.effectDistance = new Vector2(shadowPx, -shadowPx);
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
