using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Senayan.EditorTools
{
    /// <summary>
    /// Helper Editor script untuk membangun dan menyambungkan UI Senayan di Main.unity
    /// secara bertahap (Fase 0, Fase 1, dst.) tanpa risiko merusak YAML scene.
    /// Folder Editor tidak ikut masuk ke build WebGL/Windows.
    /// </summary>
    public static class SenayanUiBuilder
    {
        [MenuItem("Senayan/Fase 0 - Setup Logic Objects (PauseMenu, DayReport, CatchLog)", false, 0)]
        public static void RunFase0SetupLogicObjects()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Senayan UI Builder",
                    "Matikan Play Mode dulu (klik tombol Play di atas tengah Unity) sebelum menjalankan Fase 0.",
                    "OK");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                EditorUtility.DisplayDialog(
                    "Senayan UI Builder",
                    "Buka scene Main.unity terlebih dahulu (Assets/_Project/Scenes/Main.unity).",
                    "OK");
                return;
            }

            DayCycle dayCycle = Object.FindFirstObjectByType<DayCycle>(FindObjectsInactive.Include);
            IceBox iceBox = Object.FindFirstObjectByType<IceBox>(FindObjectsInactive.Include);
            FishMarket market = Object.FindFirstObjectByType<FishMarket>(FindObjectsInactive.Include);
            BiteSystem bite = Object.FindFirstObjectByType<BiteSystem>(FindObjectsInactive.Include);

            if (dayCycle == null || iceBox == null || market == null || bite == null)
            {
                string missing = "";
                if (dayCycle == null) missing += "- DayCycle\n";
                if (iceBox == null) missing += "- IceBox\n";
                if (market == null) missing += "- FishMarket\n";
                if (bite == null) missing += "- BiteSystem\n";

                EditorUtility.DisplayDialog(
                    "Senayan UI Builder — Komponen Tidak Ditemukan",
                    "Pastikan scene yang terbuka adalah Main.unity.\nKomponen yang tidak ditemukan:\n" + missing,
                    "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Senayan Fase 0 - Setup Logic Objects");
            int undoGroup = Undo.GetCurrentGroup();

            // 1. PauseMenu
            PauseMenu pauseMenu = EnsureRootComponent<PauseMenu>("PauseMenu");
            WireObjectReference(pauseMenu, "dayCycle", dayCycle);
            WireObjectReference(pauseMenu, "iceBox", iceBox);

            // 2. DayReport
            DayReport dayReport = EnsureRootComponent<DayReport>("DayReport");
            WireObjectReference(dayReport, "dayCycle", dayCycle);
            WireObjectReference(dayReport, "market", market);
            WireObjectReference(dayReport, "bite", bite);

            // 3. CatchLog
            CatchLog catchLog = EnsureRootComponent<CatchLog>("CatchLog");
            WireObjectReference(catchLog, "bite", bite);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);

            // Sorot PauseMenu di Hierarchy supaya terlihat langsung oleh user
            Selection.activeGameObject = pauseMenu.gameObject;

            Debug.Log("[SenayanUiBuilder] Fase 0 selesai: PauseMenu, DayReport, dan CatchLog sudah dibuat & disambungkan. Tekan Ctrl+S untuk menyimpan scene.");

            EditorUtility.DisplayDialog(
                "Fase 0 Selesai!",
                "3 Logic GameObject sudah dibuat & disambungkan otomatis:\n" +
                "• PauseMenu (DayCycle, IceBox)\n" +
                "• DayReport (DayCycle, FishMarket, BiteSystem)\n" +
                "• CatchLog (BiteSystem)\n\n" +
                "Langkah selanjutnya:\n" +
                "1. Tekan Ctrl+S untuk menyimpan scene.\n" +
                "2. Klik tombol Play (▶) di atas tengah untuk tes.\n" +
                "3. Cek tab Console di bawah — pastikan tidak ada error merah.",
                "Siap!");
        }

        private static T EnsureRootComponent<T>(string defaultGoName) where T : Component
        {
            T existing = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
            if (existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject(defaultGoName);
            Undo.RegisterCreatedObjectUndo(go, "Create " + defaultGoName);
            T comp = Undo.AddComponent<T>(go);
            return comp;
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
    }
}
