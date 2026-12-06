using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Senayan.EditorTools
{
    /// <summary>
    /// Fase 9 (1-klik, non-destruktif terhadap Fase 4–8!):
    /// 1. Perbarui HintText di Menu Utama ("Klik tombol Mulai Melaut untuk memulai cerita")
    /// 2. Perbarui BaitBag di Main.unity: Umpan Merah menarik semua tier (1..4) & 100% anti-sampah, startKuning = 0
    /// 3. Sambungkan BaitHudUI.bite agar slot ke-3 menjadi indikator stack buff Umpan Hidup
    /// 4. Perbarui Step.JunkCaught di TutorialUI dengan tips Umpan Merah + sorot BaitHud
    /// 5. Pastikan TravelSeaFront di TravelOverlay diam rapi (posisi 0, 0)
    /// </summary>
    public static class SenayanFase9Setup
    {
        [MenuItem("Senayan/Fase 9 - Final QA Fixes (Buff Indicator, Umpan Merah, Audio & Travel)", false, 90)]
        public static void ApplyFase9()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Senayan Fase 9", "Matikan Play Mode dulu (klik ▶) sebelum menjalankan Fase 9.", "OK");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            Canvas canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            if (!scene.IsValid() || canvas == null) return;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Senayan - Fase 9 Final QA Fixes");
            int undoGroup = Undo.GetCurrentGroup();

            // 1. Perbarui HintText di Menu Utama
            Transform hintTf = canvas.transform.Find("TitlePanel/HintText");
            if (hintTf != null)
            {
                Text t = hintTf.GetComponent<Text>();
                if (t != null)
                {
                    Undo.RecordObject(t, "Update Title HintText");
                    t.text = "Klik tombol Mulai Melaut untuk memulai cerita";
                    EditorUtility.SetDirty(t);
                }
            }

            // 2. Pastikan Umpan Merah aktif untuk semua tier (1..4) & anti-sampah, startKuning = 0
            BaitBag baitBag = Object.FindFirstObjectByType<BaitBag>(FindObjectsInactive.Include);
            if (baitBag != null)
            {
                SerializedObject bso = new SerializedObject(baitBag);
                bso.Update();
                SerializedProperty merahTiers = bso.FindProperty("merahTiers");
                if (merahTiers != null) merahTiers.vector2IntValue = new Vector2Int(1, 4);
                SerializedProperty startKuning = bso.FindProperty("startKuning");
                if (startKuning != null) startKuning.intValue = 0;
                bso.ApplyModifiedProperties();
                EditorUtility.SetDirty(baitBag);
            }

            // 3. Wire BaitHudUI.bite ke BiteSystem untuk indikator stack buff Umpan Hidup
            BaitHudUI baitHud = Object.FindFirstObjectByType<BaitHudUI>(FindObjectsInactive.Include);
            BiteSystem bite = Object.FindFirstObjectByType<BiteSystem>(FindObjectsInactive.Include);
            if (baitHud != null && bite != null)
            {
                SerializedObject hso = new SerializedObject(baitHud);
                hso.Update();
                SerializedProperty bp = hso.FindProperty("bite");
                if (bp != null) bp.objectReferenceValue = bite;
                hso.ApplyModifiedProperties();
                EditorUtility.SetDirty(baitHud);
            }

            // 4. Update Step.JunkCaught dengan tips Umpan Merah + sorot BaitHud (non-destruktif!)
            TutorialUI tutUI = Object.FindFirstObjectByType<TutorialUI>(FindObjectsInactive.Include);
            if (tutUI != null)
            {
                SerializedObject tso = new SerializedObject(tutUI);
                tso.Update();
                SerializedProperty stepsProp = tso.FindProperty("steps");
                if (stepsProp != null && stepsProp.isArray)
                {
                    int idx = -1;
                    for (int i = 0; i < stepsProp.arraySize; i++)
                    {
                        if (stepsProp.GetArrayElementAtIndex(i).FindPropertyRelative("step").enumValueIndex == (int)Tutorial.Step.JunkCaught)
                        {
                            idx = i;
                            break;
                        }
                    }
                    if (idx >= 0)
                    {
                        RectTransform baitHudRt = canvas.transform.Find("BaitHud") as RectTransform;
                        SerializedProperty el = stepsProp.GetArrayElementAtIndex(idx);
                        el.FindPropertyRelative("text").stringValue =
                            "Waduh dapat sampah hahaha, gapapa mengurangi pencemaran lingkungan! Tips: pakai Umpan Merah (tombol 2) biar tidak dapat sampah!";
                        el.FindPropertyRelative("highlightTarget").objectReferenceValue = baitHudRt;
                        el.FindPropertyRelative("panelPosition").vector2Value = new Vector2(-520f, -305f);
                        el.FindPropertyRelative("pointerSide").enumValueIndex = (int)TutorialUI.PointerSide.Bottom;
                    }
                }
                tso.ApplyModifiedProperties();
                EditorUtility.SetDirty(tutUI);
            }

            // 5. Pastikan TravelSeaFront diam di tengah bawah (0, 0)
            Transform seaFront = canvas.transform.Find("TravelOverlay/TravelSeaFront");
            if (seaFront is RectTransform sfRt)
            {
                Undo.RecordObject(sfRt, "Center Static TravelSeaFront");
                sfRt.anchoredPosition = Vector2.zero;
                EditorUtility.SetDirty(sfRt);
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);

            Debug.Log("[SenayanFase9Setup] Fase 9 selesai: Buff indicator Umpan Hidup, Umpan Merah anti-sampah, audio cutscene, NotaUI, DayHud level, & static TravelSeaFront siap!");
            EditorUtility.DisplayDialog(
                "Fase 9 Selesai!",
                "Semua perbaikan QA sudah dipasang rapi:\n\n" +
                "• NotaPanel tidak lagi muncul menimpa EndPanel saat Gagal Hari 3\n" +
                "• Musik latar hangat aktif selama semua Cutscene & Credit Scene\n" +
                "• DayHud menampilkan zona level (HARI X/3 · PANTAI / LAUT)\n" +
                "• Hint Menu Utama diperbaiki\n" +
                "• Umpan Kuning dihilangkan (HUD & Toko) -> diganti Indikator Stack Buff Umpan Hidup\n" +
                "• Umpan Merah 100% anti-sampah (semua tier 1-4) + tips ditambahkan di dialog Sampah pertama\n" +
                "• Biru gelap loading screen 100% diam (tidak bergerak)\n\n" +
                "Tekan Ctrl+S lalu klik Play (▶) dan tes lewat tombol [QA] di atas layar!",
                "Siap!");
        }
    }
}
