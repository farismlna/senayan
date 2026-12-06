using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Senayan.EditorTools
{
    /// <summary>
    /// Fase 8 (1-klik, non-destruktif terhadap Fase 4, 5, 6, & 7!):
    /// 1. Memasang asset perahu asli (Prop_Perahu.png dari Env_Laut_BG.png) di mini-cutscene berlayar Dermaga <-> Melaut
    /// 2. Menambahkan tutorial pengingat otomatis (Step.LiveBaitStreakHint) jika pemain menangkap 3 ikan berturut-turut tanpa buff Umpan Hidup
    /// </summary>
    public static class SenayanFase8Setup
    {
        [MenuItem("Senayan/Fase 8 - Perahu Asli Travel & Pengingat Umpan Hidup 3x", false, 80)]
        public static void ApplyFase8()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Senayan Fase 8", "Matikan Play Mode dulu (klik ▶) sebelum menjalankan Fase 8.", "OK");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid()) return;

            // 1. Pasang Prop_Perahu.png asli ke TravelOverlay > TravelBoat
            SenayanFase6Setup.ApplyRealBoatToTravelSilent();

            // 2. Tambahkan Step.LiveBaitStreakHint ke TutorialUI tanpa mengubah langkah lain
            TutorialUI tutUI = Object.FindFirstObjectByType<TutorialUI>(FindObjectsInactive.Include);
            if (tutUI != null)
            {
                SerializedObject so = new SerializedObject(tutUI);
                so.Update();
                SerializedProperty stepsProp = so.FindProperty("steps");
                if (stepsProp != null && stepsProp.isArray)
                {
                    int idx = -1;
                    for (int i = 0; i < stepsProp.arraySize; i++)
                    {
                        if (stepsProp.GetArrayElementAtIndex(i).FindPropertyRelative("step").enumValueIndex == (int)Tutorial.Step.LiveBaitStreakHint)
                        {
                            idx = i;
                            break;
                        }
                    }
                    if (idx < 0)
                    {
                        idx = stepsProp.arraySize;
                        stepsProp.arraySize++;
                    }

                    SerializedProperty el = stepsProp.GetArrayElementAtIndex(idx);
                    el.FindPropertyRelative("step").enumValueIndex = (int)Tutorial.Step.LiveBaitStreakHint;
                    el.FindPropertyRelative("text").stringValue =
                        "Tips! Hasil tangkapan jauh lebih besar & mahal jika pakai Umpan Hidup. Biarkan ikan kecil lepas agar menjadi pelampung kuning!";
                    el.FindPropertyRelative("highlightTarget").objectReferenceValue = null;
                    el.FindPropertyRelative("panelPosition").vector2Value = new Vector2(0f, 120f);
                    el.FindPropertyRelative("pointerSide").enumValueIndex = (int)TutorialUI.PointerSide.Bottom;
                    el.FindPropertyRelative("hidePanel").boolValue = false;

                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(tutUI);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[SenayanFase8Setup] Fase 8 selesai: Prop_Perahu.png terpasang di TravelOverlay & pengingat Umpan Hidup 3x aktif!");
            EditorUtility.DisplayDialog(
                "Fase 8 Selesai!",
                "Dua tambahan akhir sudah terpasang rapi tanpa mengganggu Fase 4–7:\n\n" +
                "1. Layar berlayar Dermaga <-> Melaut sekarang memakai perahu kayu asli (Prop_Perahu.png dari Env_Laut_BG)!\n" +
                "2. Pengingat otomatis muncul sekali jika pemain menangkap 3 ikan berturut-turut tanpa buff Umpan Hidup.\n\n" +
                "Tekan Ctrl+S lalu klik Play (▶) untuk cek!",
                "Siap!");
        }
    }
}
