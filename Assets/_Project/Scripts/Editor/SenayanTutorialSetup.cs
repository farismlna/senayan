using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Senayan.EditorTools
{
    /// <summary>
    /// Setup 1-klik untuk Tutorial Interaktif Freeze-Frame (Compact CoachMark yang berpindah menunjuk target):
    /// - Membuat & menyambungkan TutorialDimOverlay (opacity gelap 58% saat freeze-frame)
    /// - Merampingkan TutorialPanel jadi CoachMark 520x168 (anchor tengah) + PointerArrow kuning di pinggir
    /// - Menaikkan TutorialDimOverlay -> TutorialHighlight -> TutorialPanel ke ATAS semua UI gameplay
    /// - Mengatur posisi berpindah-pindah + arah panah tiap langkah (dan menyembunyikan langkah spam seperti WaitBite)
    /// </summary>
    public static class SenayanTutorialSetup
    {
        private static readonly Color ColCream     = Hex("#F6EFE2");
        private static readonly Color ColCreamDark = Hex("#EADEC9");
        private static readonly Color ColNavy      = Hex("#243248");
        private static readonly Color ColOrange    = Hex("#E8743B");
        private static readonly Color ColBrown     = Hex("#3B2B23");
        private static readonly Color ColYellow    = Hex("#F6C96E");

        [MenuItem("Senayan/Fase 3 - Setup Interactive Freeze-Frame Tutorial", false, 30)]
        public static void SetupFreezeFrameTutorial() => RunSetup(true);

        public static void RunSetup(bool showDialog)
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Senayan Tutorial Setup", "Matikan Play Mode dulu (klik ▶) sebelum menjalankan setup.", "OK");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            Canvas canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            TutorialUI tutUI = Object.FindFirstObjectByType<TutorialUI>(FindObjectsInactive.Include);
            if (!scene.IsValid() || canvas == null || tutUI == null)
            {
                EditorUtility.DisplayDialog("Senayan Tutorial Setup", "Pastikan scene Main.unity terbuka dan memiliki Canvas + TutorialUI.", "OK");
                return;
            }

            Font fontDisplay = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/Silkscreen-Bold.ttf");
            Font fontBody    = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/PixelifySans.ttf") ?? fontDisplay;
            Sprite uiSprite  = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Senayan - Setup Interactive Freeze-Frame Tutorial");
            int undoGroup = Undo.GetCurrentGroup();

            Transform canvasTf = canvas.transform;
            Transform tutPanel = tutUI.transform;
            Transform tutHighlight = canvasTf.Find("TutorialHighlight");

            // 1. Buat / perbarui TutorialDimOverlay (opacity gelap 58% di belakang dialog)
            Transform oldDim = canvasTf.Find("TutorialDimOverlay");
            if (oldDim != null) Undo.DestroyObjectImmediate(oldDim.gameObject);

            GameObject dimGo = new GameObject("TutorialDimOverlay", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            Undo.RegisterCreatedObjectUndo(dimGo, "Create TutorialDimOverlay");
            dimGo.transform.SetParent(canvasTf, false);

            RectTransform dimRt = (RectTransform)dimGo.transform;
            dimRt.anchorMin = Vector2.zero;
            dimRt.anchorMax = Vector2.one;
            dimRt.offsetMin = Vector2.zero;
            dimRt.offsetMax = Vector2.zero;

            Image dimImg = dimGo.GetComponent<Image>();
            dimImg.color = new Color(0.09f, 0.133f, 0.204f, 0.58f);
            dimImg.raycastTarget = true;

            CanvasGroup dimCg = dimGo.GetComponent<CanvasGroup>();
            dimCg.alpha = 0f;
            dimCg.interactable = false;
            dimCg.blocksRaycasts = false;

            // 2. Naikkan TutorialDimOverlay -> TutorialHighlight -> TutorialPanel di atas semua UI gameplay,
            //    TAPI pastikan TitlePanel, PauseOverlay, dan SettingsPanel SELALU tetap di paling atas (tidak pernah ketimpa!)
            dimGo.transform.SetAsLastSibling();
            if (tutHighlight != null) tutHighlight.SetAsLastSibling();
            tutPanel.SetAsLastSibling();
            foreach (string topName in new[] { "TitlePanel", "PauseOverlay", "SettingsPanel" })
            {
                Transform top = canvasTf.Find(topName);
                if (top != null) top.SetAsLastSibling();
            }

            // 3. Rampingkan TutorialPanel jadi CoachMark 600x178 (anchor tengah agar panelPosition persis & font tetap besar terbaca!)
            RectTransform prt = (RectTransform)tutPanel;
            Undo.RecordObject(prt, "Resize CoachMark TutorialPanel");
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(600f, 178f);
            prt.anchoredPosition = Vector2.zero;

            // Tambahkan PointerArrow (belah ketupat kuning di pinggir CoachMark)
            Transform oldArrow = tutPanel.Find("PointerArrow");
            if (oldArrow != null) Undo.DestroyObjectImmediate(oldArrow.gameObject);
            GameObject arrowGo = new GameObject("PointerArrow", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(arrowGo, "Create PointerArrow");
            arrowGo.transform.SetParent(tutPanel, false);
            arrowGo.transform.SetAsFirstSibling(); // di belakang border card agar tampil seperti segitiga menonjol
            RectTransform arrowRt = (RectTransform)arrowGo.transform;
            arrowRt.anchorMin = arrowRt.anchorMax = new Vector2(0.5f, 0.5f);
            arrowRt.pivot = new Vector2(0.5f, 0.5f);
            arrowRt.sizeDelta = new Vector2(26f, 26f);
            arrowRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image arrowImg = arrowGo.GetComponent<Image>();
            arrowImg.color = ColYellow;
            arrowImg.raycastTarget = false;
            Outline arrowOut = arrowGo.AddComponent<Outline>();
            arrowOut.effectColor = ColBrown;
            arrowOut.effectDistance = new Vector2(3f, -3f);

            // Rapikan isi dalam CoachMark (Header 34px, MessageText font 21 tegas TANPA BestFit shrink, Skip & Next di kanan bawah)
            Transform header = tutPanel.Find("TutorialHeader");
            if (header != null)
            {
                RectTransform hrt = (RectTransform)header;
                hrt.sizeDelta = new Vector2(0f, 34f);
                Text ht = header.GetComponentInChildren<Text>();
                if (ht != null) { ht.fontSize = 17; ht.resizeTextForBestFit = false; if (fontDisplay != null) ht.font = fontDisplay; }
            }

            Transform msg = tutPanel.Find("MessageText");
            if (msg != null)
            {
                RectTransform mrt = (RectTransform)msg;
                mrt.anchorMin = Vector2.zero; mrt.anchorMax = Vector2.one;
                mrt.offsetMin = new Vector2(22f, 52f);
                mrt.offsetMax = new Vector2(-22f, -40f);
                Text mt = msg.GetComponent<Text>();
                if (mt != null)
                {
                    mt.resizeTextForBestFit = false;
                    mt.fontSize = 21;
                    mt.lineSpacing = 1.05f;
                    mt.color = ColBrown;
                    if (fontBody != null) mt.font = fontBody;
                    mt.alignment = TextAnchor.MiddleLeft;
                }
            }

            Transform skipBtn = tutPanel.Find("SkipButton");
            if (skipBtn != null)
            {
                RectTransform srt = (RectTransform)skipBtn;
                srt.anchorMin = srt.anchorMax = new Vector2(1f, 0f);
                srt.pivot = new Vector2(1f, 0f);
                srt.anchoredPosition = new Vector2(-160f, 10f);
                srt.sizeDelta = new Vector2(120f, 36f);
                Text st = skipBtn.GetComponentInChildren<Text>();
                if (st != null) { st.resizeTextForBestFit = false; st.fontSize = 16; }
            }

            Transform nextBtn = tutPanel.Find("NextButton");
            if (nextBtn != null)
            {
                RectTransform nrt = (RectTransform)nextBtn;
                nrt.anchorMin = nrt.anchorMax = new Vector2(1f, 0f);
                nrt.pivot = new Vector2(1f, 0f);
                nrt.anchoredPosition = new Vector2(-16f, 10f);
                nrt.sizeDelta = new Vector2(134f, 36f);
                Text nt = nextBtn.GetComponentInChildren<Text>();
                if (nt != null) { nt.resizeTextForBestFit = false; nt.fontSize = 16; }
            }

            // 4. Konfigurasi StepView — SEMUA koordinat dihitung matematis terhadap 600x178 di Canvas 1920x1080 agar 0% overlap!
            RectTransform depthTarget   = FindRect(canvasTf, "DepthPanel");
            RectTransform reelTarget    = FindRect(canvasTf, "ReelPanel");
            RectTransform rhythmTarget  = FindRect(canvasTf, "RhythmPanel");
            RectTransform boxBtnTarget  = FindRect(canvasTf, "BoxWedge") ?? FindRect(canvasTf, "BoxOpenButton");
            RectTransform dockBtnTarget = FindRect(canvasTf, "GoDockButton");
            RectTransform baitHudTarget = FindRect(canvasTf, "BaitHud");

            var desiredSteps = new List<(Tutorial.Step step, string text, RectTransform target, Vector2 pos, TutorialUI.PointerSide side, bool hide)>
            {
                // 1) Intro Lempar — di kanan nelayan (-659, 0), panah menunjuk ke kiri (ke nelayan)
                (Tutorial.Step.IntroCast,
                    "Tahan SPASI untuk atur kedalaman, lalu lepas untuk melempar kail!",
                    null, new Vector2(-120f, 20f), TutorialUI.PointerSide.Left, false),

                // Saat sedang lempar — di kiri DepthPanel (+624 highlight), gap bersih 39px
                (Tutorial.Step.Cast,
                    "Tahan & lepas SPASI untuk melempar.",
                    depthTarget, new Vector2(285f, 40f), TutorialUI.PointerSide.Right, false),

                // Menunggu 1 detik — DISEMBUNYIKAN supaya tidak spam!
                (Tutorial.Step.WaitBite,
                    "",
                    null, Vector2.zero, TutorialUI.PointerSide.None, true),

                // Sambaran! — FREEZE FRAME pada lemparan 1 & lemparan 2 (pelampung kuning) agar pemain tidak mungkin miss!
                (Tutorial.Step.Hook,
                    "Ada sambaran! Tekan SPASI sekarang untuk mengait ikan!",
                    null, new Vector2(0f, 120f), TutorialUI.PointerSide.Bottom, false),

                // Tepat saat ikan pertama terkait — FREEZE FRAME di kiri ReelPanel (+626 highlight), gap bersih 41px
                (Tutorial.Step.ReelIntro,
                    "Tahan SPASI agar kotak naik, lepas agar turun. Jaga ikan tetap di dalam kotak!",
                    reelTarget, new Vector2(285f, 40f), TutorialUI.PointerSide.Right, false),

                // Tarik ikan berjalan — disembunyikan selama minigame agar pemain fokus
                (Tutorial.Step.Reel,
                    "",
                    null, Vector2.zero, TutorialUI.PointerSide.None, true),

                // Scripted ikan pertama lepas jadi Umpan Hidup! — FREEZE FRAME di tengah atas air
                (Tutorial.Step.LiveBait,
                    "Gagal? Tidak apa-apa! Ikan itu jadi Umpan Hidup (pelampung kuning) yang memanggil ikan besar. Coba lempar lagi!",
                    null, new Vector2(0f, 120f), TutorialUI.PointerSide.Bottom, false),

                // Lempar ulang pelampung kuning — di kanan nelayan tanpa backdrop gelap
                (Tutorial.Step.LiveBaitCast,
                    "Pelampung kuning aktif! Tahan & lepas SPASI untuk pancing ikan besarnya.",
                    null, new Vector2(-120f, 20f), TutorialUI.PointerSide.Left, false),

                // Fase Rhythm — BERSIH 47px DI ATAS RhythmPanel (highlight berakhir di Y=+236; panel di Y=+372 -> bottom +283!)
                (Tutorial.Step.Rhythm,
                    "Tarikan terakhir! Tekan SPASI tepat saat not masuk lingkaran.",
                    rhythmTarget, new Vector2(0f, 372f), TutorialUI.PointerSide.Bottom, false),

                // Box Es — FREEZE FRAME bersih di KIRI BoxWedge (highlight kiri +560; panel kanan +520, gap 40px; bebas dari BaitHud -172!)
                (Tutorial.Step.OpenBox,
                    "Mantap! Ikan masuk Box Es. Tekan I untuk membuka dan menata tangkapan.",
                    boxBtnTarget, new Vector2(220f, -420f), TutorialUI.PointerSide.Right, false),

                // Menata Box Es — sejajar pandangan di ATAS TENGAH IceBoxPanel (Y=+428, bebas dari DayHud, Hud, & Grid!)
                (Tutorial.Step.UseBox,
                    "Klik kiri untuk pindah, Q / Klik Kanan untuk putar 90°. Tekan I / Esc untuk tutup.",
                    null, new Vector2(0f, 428f), TutorialUI.PointerSide.Bottom, false),

                // Dermaga & Setoran — FREEZE FRAME sejajar tepat di KIRI GoDockButton (Y=-398; kanan +535 bebas dari BoxWedge +576!)
                (Tutorial.Step.Dock,
                    "Jual ikan & upgrade alat di Dermaga. Sebelum magrib, setor utang ke Juragan. Waktu mulai jalan!",
                    dockBtnTarget, new Vector2(235f, -398f), TutorialUI.PointerSide.Right, false),

                // Petunjuk di luar tour
                (Tutorial.Step.LiveBaitHint,
                    "Ikan kecil tadi jadi Umpan Hidup (pelampung kuning)! Lempar ulang untuk pancing ikan lebih besar.",
                    null, new Vector2(0f, 120f), TutorialUI.PointerSide.Bottom, false),

                // Branching dinamis (sekali per sesi) saat pertama kali mendapat sampah + tips Umpan Merah anti-sampah!
                (Tutorial.Step.JunkCaught,
                    "Waduh dapat sampah hahaha, gapapa mengurangi pencemaran lingkungan! Tips: pakai Umpan Merah (tombol 2) biar tidak dapat sampah!",
                    baitHudTarget, new Vector2(-520f, -305f), TutorialUI.PointerSide.Bottom, false),

                // Pengingat (sekali per sesi) saat pertama kali senar/set pancing putus -> sorot BaitHud!
                (Tutorial.Step.TackleBrokenHint,
                    "Senar putus! Stok Set Pancing berkurang. Jangan lupa upgrade Senar & Kail di Dermaga supaya lebih kuat!",
                    baitHudTarget, new Vector2(-520f, -305f), TutorialUI.PointerSide.Bottom, false),
            };

            SerializedObject so = new SerializedObject(tutUI);
            so.Update();

            SerializedProperty dimProp = so.FindProperty("dimOverlay");
            if (dimProp != null) dimProp.objectReferenceValue = dimCg;

            SerializedProperty arrowProp = so.FindProperty("pointerArrow");
            if (arrowProp != null) arrowProp.objectReferenceValue = arrowRt;

            SerializedProperty stepsProp = so.FindProperty("steps");
            if (stepsProp != null && stepsProp.isArray)
            {
                stepsProp.arraySize = desiredSteps.Count;
                for (int i = 0; i < desiredSteps.Count; i++)
                {
                    SerializedProperty elem = stepsProp.GetArrayElementAtIndex(i);
                    elem.FindPropertyRelative("step").enumValueIndex = (int)desiredSteps[i].step;
                    elem.FindPropertyRelative("text").stringValue = desiredSteps[i].text;
                    elem.FindPropertyRelative("highlightTarget").objectReferenceValue = desiredSteps[i].target;
                    elem.FindPropertyRelative("panelPosition").vector2Value = desiredSteps[i].pos;
                    elem.FindPropertyRelative("pointerSide").enumValueIndex = (int)desiredSteps[i].side;
                    elem.FindPropertyRelative("hidePanel").boolValue = desiredSteps[i].hide;
                }
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(tutUI);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = tutPanel.gameObject;

            Debug.Log("[SenayanTutorialSetup] CoachMark tutorial berpindah-pindah + freeze-frame Hook 1&2 + branching Sampah berhasil dipasang.");
            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "CoachMark Tutorial Selesai!",
                    "Perubahan sudah dipasang tanpa mengganggu Menu Utama:\n" +
                    "• Font 21 tegas & kotak 600x178 (tidak mengecil lagi)\n" +
                    "• Rhythm bersih 47px di atas bar Rhythm\n" +
                    "• Freeze-frame aktif pada sambaran lemparan 1 & 2 (pelampung kuning)\n" +
                    "• Branching dinamis Sampah vs Ikan Asli\n\n" +
                    "Tekan Ctrl+S lalu klik Play (▶) untuk review!",
                    "Siap!");
            }
        }

        private static RectTransform FindRect(Transform parent, string name)
        {
            foreach (Transform ch in parent)
            {
                if (ch.name == name) return ch as RectTransform;
                RectTransform found = FindRect(ch, name);
                if (found != null) return found;
            }
            return null;
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
