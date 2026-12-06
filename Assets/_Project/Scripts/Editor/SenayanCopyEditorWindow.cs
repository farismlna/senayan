using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Senayan.EditorTools
{
    /// <summary>
    /// Jendela Editor praktis untuk mengedit semua teks First Tour (TutorialUI)
    /// dan seluruh label placeholder di 10 script UI dari satu tempat.
    /// Folder Editor tidak ikut masuk ke build WebGL/Windows.
    /// </summary>
    public class SenayanCopyEditorWindow : EditorWindow
    {
        private int activeTab;
        private Vector2 scrollPos;

        private static readonly string[] TabLabels =
        {
            "1. First Tour (Tutorial)",
            "2. Label Placeholder UI",
            "3. Cutscene & Credits"
        };

        private static readonly Dictionary<Tutorial.Step, string> StepTriggers = new Dictionary<Tutorial.Step, string>
        {
            { Tutorial.Step.IntroCast,    "FREEZE DIALOG: tekan SPASI atau klik Lanjut untuk mulai melempar" },
            { Tutorial.Step.Cast,         "Aksi (tanpa gelap): maju saat pelampung mendarat di air" },
            { Tutorial.Step.WaitBite,     "Aksi (tanpa gelap): maju saat ikan menyambar" },
            { Tutorial.Step.Hook,         "Aksi (tanpa gelap): maju saat pemain menekan Spasi & ikan terkait" },
            { Tutorial.Step.ReelIntro,    "FREEZE DIALOG: tepat saat ikan pertama terkait (Spasi / Lanjut)" },
            { Tutorial.Step.Reel,         "Aksi (tanpa gelap): ikan pertama cepat -> lepas jadi Umpan Hidup; ke-2 normal" },
            { Tutorial.Step.LiveBait,     "FREEZE DIALOG: penjelasan Umpan Hidup setelah ikan pertama lepas (Spasi / Lanjut)" },
            { Tutorial.Step.LiveBaitCast, "Aksi (tanpa gelap): lempar ulang dengan pelampung kuning (Umpan Hidup)" },
            { Tutorial.Step.Rhythm,       "Aksi (tanpa gelap): maju saat tarikan selesai" },
            { Tutorial.Step.OpenBox,      "FREEZE DIALOG: tekan I atau klik Lanjut untuk membuka Box Es" },
            { Tutorial.Step.UseBox,       "Aksi (tanpa gelap): maju saat pemain menutup Box Es" },
            { Tutorial.Step.Dock,         "FREEZE DIALOG: tekan Spasi/Enter atau Lanjut (Tour selesai)" },
            { Tutorial.Step.LiveBaitHint, "FREEZE DIALOG (di luar tour): muncul sekali saat umpan hidup pertama" },
            { Tutorial.Step.JunkCaught,       "BRANCHING FREEZE DIALOG (sekali per sesi): saat pertama kali dapat sampah" },
            { Tutorial.Step.TackleBrokenHint,   "FREEZE DIALOG (sekali per sesi): pengingat upgrade saat pertama kali set pancing putus" },
            { Tutorial.Step.LiveBaitStreakHint, "FREEZE DIALOG (sekali per sesi): pengingat Umpan Hidup setelah 3x tangkapan berturut tanpa Umpan Hidup" },
        };

        private struct FieldSpec
        {
            public string fieldName;
            public string label;
            public string hint;
            public string[] requiredTokens;

            public FieldSpec(string fieldName, string label, string hint = "", params string[] requiredTokens)
            {
                this.fieldName = fieldName;
                this.label = label;
                this.hint = hint;
                this.requiredTokens = requiredTokens;
            }
        }

        [MenuItem("Senayan/Edit Teks Tour & Placeholder", false, 5)]
        public static void OpenWindow()
        {
            SenayanCopyEditorWindow win = GetWindow<SenayanCopyEditorWindow>("Senayan — Edit Teks UI");
            win.minSize = new Vector2(640f, 520f);
            win.Show();
        }

        private void OnGUI()
        {
            DrawHeader();

            if (EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox(
                    "Matikan Play Mode (klik tombol Play ▶ di atas tengah) terlebih dahulu agar perubahan tersimpan ke scene.",
                    MessageType.Warning);
                return;
            }

            activeTab = GUILayout.Toolbar(activeTab, TabLabels, GUILayout.Height(30f));
            EditorGUILayout.Space(6f);

            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
            if (activeTab == 0) DrawTourTab();
            else if (activeTab == 1) DrawPlaceholdersTab();
            else DrawCutsceneAndCreditsTab();
            EditorGUILayout.EndScrollView();

            DrawFooter();
        }

        private void DrawHeader()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Senayan — Editor Teks First Tour & Placeholder", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "Klik tombol di bawah untuk mengisi draft instruksi UX ke semua langkah Tour & label UI, lalu audit/ubah sesukamu sebelum Simpan Scene.",
                EditorStyles.wordWrappedMiniLabel);

            EditorGUILayout.Space(4f);
            GUI.backgroundColor = new Color(0.96f, 0.79f, 0.43f);
            if (GUILayout.Button("Isi Draft Instruksi UX (Tour + Label UI) untuk Diaudit", GUILayout.Height(28f)))
            {
                ApplyUxDraftTexts();
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(4f);
        }

        private void ApplyUxDraftTexts()
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Senayan - Isi Draft Instruksi UX");
            int undoGroup = Undo.GetCurrentGroup();

            // 1. First Tour (9 langkah)
            TutorialUI tutUI = FindFirstObjectByType<TutorialUI>(FindObjectsInactive.Include);
            if (tutUI != null)
            {
                var tourDrafts = new Dictionary<Tutorial.Step, string>
                {
                    { Tutorial.Step.Cast,     "Tahan SPASI untuk mengatur kedalaman lemparan, lalu lepas untuk melempar kail." },
                    { Tutorial.Step.WaitBite, "Tunggu pelampung tenggelam tanda ikan menyambar. Tekan SPASI jika ingin menarik kail lebih cepat." },
                    { Tutorial.Step.Hook,     "Ada sambaran! Segera tekan SPASI sekarang untuk mengait ikan!" },
                    { Tutorial.Step.Reel,     "Tahan SPASI agar kotak naik, lepas agar turun. Jaga ikan di dalam kotak sampai bar penuh — awas senar terlalu tegang!" },
                    { Tutorial.Step.Rhythm,   "Tarikan terakhir! Tekan SPASI tepat saat not masuk ke lingkaran target." },
                    { Tutorial.Step.LiveBait, "Tips: Jika gagal menarik ikan kecil, ikan itu bisa menjadi UMPAN HIDUP (pelampung kuning) yang memancing ikan lebih besar." },
                    { Tutorial.Step.OpenBox,  "Tangkapan masuk ke Box Es. Tekan I atau klik tombol Box Es untuk menata ikan." },
                    { Tutorial.Step.UseBox,   "Klik kiri ikan untuk memindahkan, Q atau Klik Kanan untuk memutar 90°. Tekan I / Esc atau Tutup jika selesai." },
                    { Tutorial.Step.Dock,     "Jual hasil tangkapan dan upgrade alat di Dermaga. Sebelum magrib, siapkan uang setoran untuk Juragan. Waktu mulai berjalan!" },
                };

                SerializedObject so = new SerializedObject(tutUI);
                so.Update();
                SerializedProperty stepsProp = so.FindProperty("steps");
                if (stepsProp != null && stepsProp.isArray)
                {
                    for (int i = 0; i < stepsProp.arraySize; i++)
                    {
                        SerializedProperty elem = stepsProp.GetArrayElementAtIndex(i);
                        Tutorial.Step stepEnum = (Tutorial.Step)elem.FindPropertyRelative("step").enumValueIndex;
                        if (tourDrafts.TryGetValue(stepEnum, out string draft))
                        {
                            elem.FindPropertyRelative("text").stringValue = draft;
                        }
                    }
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(tutUI);
                }
            }

            // 2. Label Placeholder di 10 Script UI (mempertahankan semua token {0}/{1}/{2})
            SetField<BaitHudUI>("tackleLabel", "Set Pancing");

            SetField<CatchPopupUI>("caughtFormat",   "Dapat {0}! {1:0.0} kg — {2}");
            SetField<CatchPopupUI>("junkFormat",     "Dapat sampah: {0} ({2})");
            SetField<CatchPopupUI>("liveBaitFormat", "{0} jadi UMPAN HIDUP! Ikan lebih besar mendekat...");
            SetField<CatchPopupUI>("escapedFormat",  "{0} berhasil lepas.");
            SetField<CatchPopupUI>("snappedText",    "Senar putus! Set pancing berkurang.");
            SetField<CatchPopupUI>("missedText",     "Terlambat! Ikan keburu pergi.");

            SetField<DepthPanelUI>("chargingLabel", "LEMPAR");
            SetField<DepthPanelUI>("waitingLabel",  "MENUNGGU");
            SetField<DepthPanelUI>("bitingLabel",   "DISAMBAR!");
            SetField<DepthPanelUI>("liveBaitLabel", "UMPAN HIDUP");
            SetField<DepthPanelUI>("chargingHint",  "Lepas SPASI untuk lempar");
            SetField<DepthPanelUI>("waitingHint",   "SPASI = tarik kail");
            SetField<DepthPanelUI>("bitingHint",    "TEKAN SPASI!");
            SetField<DepthPanelUI>("liveBaitHint",  "Ikan besar mendekat!");

            SetField<RhythmUI>("missLabel", "Meleset!");

            SetField<HudUI>("toLautText",     "Ke Zona Laut");
            SetField<HudUI>("toPantaiText",   "Ke Zona Pantai");
            SetField<HudUI>("lautLockedText", "Zona Laut (Terkunci)");

            SetField<IceBoxUI>("titleLabel", "BOX ES");
            SetField<IceBoxUI>("valueLabel", "Estimasi Nilai");

            SetField<NotaUI>("titleFormat",  "Hari {0}");
            SetField<NotaUI>("reasonTimeUp", "Waktu habis — Magrib tiba");
            SetField<NotaUI>("reasonTackle", "Set pancing habis");
            SetField<NotaUI>("emptyLabel",   "Belum ada ikan terjual");
            SetField<NotaUI>("statsFormat",  "Didapat {0} ikan · Lepas {1}");
            SetField<NotaUI>("lineFormat",   "{0} x{1}");

            SetField<EndUI>("wonTitle",  "UTANG LUNAS!");
            SetField<EndUI>("lostTitle", "GAGAL SETOR");

            SetFieldAll<ShopRowUI>("maxLabel", "MAKS");
            SetFieldAll<ShopItemRowUI>("soldOutLabel", "TERBUKA");

            Undo.CollapseUndoOperations(undoGroup);
            MarkActiveSceneDirty();
            Repaint();
            ShowNotification(new GUIContent("Draft UX terisi! Silakan audit lalu Simpan Scene."));
        }

        private static void SetField<T>(string fieldName, string value) where T : Component
        {
            T comp = FindFirstObjectByType<T>(FindObjectsInactive.Include);
            if (comp == null) return;
            SerializedObject so = new SerializedObject(comp);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop == null) return;
            prop.stringValue = value;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(comp);
        }

        private static void SetFieldAll<T>(string fieldName, string value) where T : Component
        {
            T[] comps = FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (T comp in comps)
            {
                SerializedObject so = new SerializedObject(comp);
                SerializedProperty prop = so.FindProperty(fieldName);
                if (prop == null) continue;
                prop.stringValue = value;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(comp);
            }
        }

        private void DrawFooter()
        {
            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

            if (GUILayout.Button("Refresh", GUILayout.Height(32f), GUILayout.Width(110f)))
            {
                Repaint();
            }

            GUILayout.FlexibleSpace();

            GUI.backgroundColor = new Color(0.91f, 0.455f, 0.231f);
            if (GUILayout.Button("Simpan Scene (Ctrl+S)", GUILayout.Height(32f), GUILayout.Width(200f)))
            {
                bool saved = EditorSceneManager.SaveOpenScenes();
                if (saved)
                {
                    ShowNotification(new GUIContent("Main.unity tersimpan!"));
                }
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndHorizontal();
        }

        // =====================================================================
        // TAB 1: FIRST TOUR (TutorialUI)
        // =====================================================================
        private void DrawTourTab()
        {
            TutorialUI tutUI = FindFirstObjectByType<TutorialUI>(FindObjectsInactive.Include);
            if (tutUI == null)
            {
                EditorGUILayout.HelpBox("Komponen TutorialUI tidak ditemukan. Pastikan scene Main.unity sedang terbuka.", MessageType.Error);
                return;
            }

            SerializedObject so = new SerializedObject(tutUI);
            so.Update();

            SerializedProperty stepsProp = so.FindProperty("steps");
            if (stepsProp == null || !stepsProp.isArray)
            {
                EditorGUILayout.HelpBox("Field 'steps' pada TutorialUI tidak ditemukan.", MessageType.Error);
                return;
            }

            // Hitung berapa langkah yang masih mengandung [Placeholder]
            int remainingPlaceholders = 0;
            for (int i = 0; i < stepsProp.arraySize; i++)
            {
                string txt = stepsProp.GetArrayElementAtIndex(i).FindPropertyRelative("text").stringValue ?? "";
                if (txt.IndexOf("Placeholder", StringComparison.OrdinalIgnoreCase) >= 0) remainingPlaceholders++;
            }

            if (remainingPlaceholders > 0)
            {
                EditorGUILayout.HelpBox(
                    $"Masih ada {remainingPlaceholders} langkah Tour yang bertanda [Placeholder]. Hapus tag [Placeholder] dan tulis instruksi yang nyaman dibaca pemain.",
                    MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox("Semua langkah Tour sudah bebas dari tag [Placeholder]!", MessageType.None);
            }

            EditorGUILayout.Space(4f);

            GUIStyle textAreaStyle = new GUIStyle(EditorStyles.textArea) { wordWrap = true };

            bool changed = false;
            for (int i = 0; i < stepsProp.arraySize; i++)
            {
                SerializedProperty elem = stepsProp.GetArrayElementAtIndex(i);
                SerializedProperty stepProp = elem.FindPropertyRelative("step");
                SerializedProperty textProp = elem.FindPropertyRelative("text");
                SerializedProperty targetProp = elem.FindPropertyRelative("highlightTarget");

                Tutorial.Step stepEnum = (Tutorial.Step)stepProp.enumValueIndex;
                string triggerInfo = StepTriggers.TryGetValue(stepEnum, out string info) ? info : "";

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Langkah {i + 1}: {stepEnum}", EditorStyles.boldLabel, GUILayout.Width(190f));
                EditorGUILayout.LabelField(triggerInfo, EditorStyles.miniLabel);
                EditorGUILayout.EndHorizontal();

                string currentText = textProp.stringValue ?? "";
                if (currentText.IndexOf("Placeholder", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    GUI.contentColor = new Color(1f, 0.78f, 0.35f);
                    EditorGUILayout.LabelField("⚠ Masih mengandung [Placeholder]", EditorStyles.miniBoldLabel);
                    GUI.contentColor = Color.white;
                }

                EditorGUI.BeginChangeCheck();
                string newText = EditorGUILayout.TextArea(currentText, textAreaStyle, GUILayout.MinHeight(48f));
                if (EditorGUI.EndChangeCheck())
                {
                    textProp.stringValue = newText;
                    changed = true;
                }

                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(targetProp, new GUIContent("Highlight Target (Opsional)"));
                if (EditorGUI.EndChangeCheck()) changed = true;

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(4f);
            }

            if (changed)
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(tutUI);
                MarkActiveSceneDirty();
            }
        }

        // =====================================================================
        // TAB 2: LABEL PLACEHOLDER (10 SCRIPT UI)
        // =====================================================================
        private void DrawPlaceholdersTab()
        {
            EditorGUILayout.HelpBox(
                "Penting: pertahankan kode format seperti {0}, {1}, {2} — kode itu otomatis diganti nama ikan, berat, atau angka oleh game.",
                MessageType.Info);
            EditorGUILayout.Space(4f);

            DrawSingleComponentSection<BaitHudUI>("BaitHudUI (HUD Umpan & Set Pancing)", new[]
            {
                new FieldSpec("tackleLabel", "Label Set Pancing", "Ditampilkan sebelum angka, misal: 'Set pancing 3/3'"),
            });

            DrawSingleComponentSection<CatchPopupUI>("CatchPopupUI (Popup Hasil Tangkapan)", new[]
            {
                new FieldSpec("caughtFormat",   "Ikan Didapat",     "{0} = nama ikan, {1:0.0} = berat (kg), {2} = harga", "{0}"),
                new FieldSpec("junkFormat",     "Dapat Sampah",     "{0} = nama sampah, {2} = harga", "{0}"),
                new FieldSpec("liveBaitFormat", "Jadi Umpan Hidup", "{0} = nama ikan kecil yang jadi umpan hidup", "{0}"),
                new FieldSpec("escapedFormat",  "Ikan Lepas",       "{0} = nama ikan", "{0}"),
                new FieldSpec("snappedText",    "Senar Putus",      "Muncul saat tegangan penuh dan senar putus"),
                new FieldSpec("missedText",     "Terlambat Kait",   "Muncul saat telat tekan Spasi waktu disambar"),
            });

            DrawSingleComponentSection<DepthPanelUI>("DepthPanelUI (Panel Lempar / Kedalaman)", new[]
            {
                new FieldSpec("chargingLabel", "Status Ancang-ancang"),
                new FieldSpec("waitingLabel",  "Status Menunggu"),
                new FieldSpec("bitingLabel",   "Status Disambar"),
                new FieldSpec("liveBaitLabel", "Status Umpan Hidup"),
                new FieldSpec("chargingHint",  "Petunjuk Ancang-ancang"),
                new FieldSpec("waitingHint",   "Petunjuk Menunggu"),
                new FieldSpec("bitingHint",    "Petunjuk Disambar"),
                new FieldSpec("liveBaitHint",  "Petunjuk Umpan Hidup"),
            });

            DrawSingleComponentSection<RhythmUI>("RhythmUI (Ultimatum Ritme)", new[]
            {
                new FieldSpec("missLabel", "Teks Saat Meleset"),
            });

            DrawSingleComponentSection<HudUI>("HudUI (Tombol Pindah Zona)", new[]
            {
                new FieldSpec("toLautText",     "Tombol ke Zona Laut"),
                new FieldSpec("toPantaiText",   "Tombol ke Zona Pantai"),
                new FieldSpec("lautLockedText", "Teks Zona Laut Terkunci"),
            });

            DrawSingleComponentSection<IceBoxUI>("IceBoxUI (Panel Box Es)", new[]
            {
                new FieldSpec("titleLabel", "Judul Box Es", "Diikuti jumlah slot, misal 'BOX ES 3/12'"),
                new FieldSpec("valueLabel", "Label Total Nilai", "Diikuti rupiah, misal 'Nilai: Rp20.000'"),
            });

            DrawSingleComponentSection<NotaUI>("NotaUI (Nota Akhir Hari)", new[]
            {
                new FieldSpec("titleFormat",  "Judul Nota",       "{0} = nomor hari", "{0}"),
                new FieldSpec("reasonTimeUp", "Alasan Waktu Habis"),
                new FieldSpec("reasonTackle", "Alasan Set Pancing Habis"),
                new FieldSpec("emptyLabel",   "Jika Tidak Ada Ikan Terjual"),
                new FieldSpec("statsFormat",  "Ringkasan Statistik", "{0} = ikan didapat, {1} = ikan lepas", "{0}", "{1}"),
                new FieldSpec("lineFormat",   "Format Baris Ikan",   "{0} = nama ikan, {1} = jumlah", "{0}", "{1}"),
            });

            DrawSingleComponentSection<EndUI>("EndUI (Layar Menang / Gagal)", new[]
            {
                new FieldSpec("wonTitle",  "Judul Menang (Lunas)"),
                new FieldSpec("lostTitle", "Judul Gagal"),
            });

            DrawMultiComponentSection<ShopRowUI>("ShopRowUI (Semua Baris Upgrade Toko)", new[]
            {
                new FieldSpec("maxLabel", "Label Level Maksimal", "Diterapkan ke semua baris upgrade (Joran, Kail, Senar, Box Es)"),
            });

            DrawMultiComponentSection<ShopItemRowUI>("ShopItemRowUI (Semua Baris Item Toko)", new[]
            {
                new FieldSpec("soldOutLabel", "Label Sudah Dibeli / Terbuka", "Diterapkan ke semua baris item toko"),
            });
        }

        private void DrawSingleComponentSection<T>(string title, FieldSpec[] fields) where T : Component
        {
            T comp = FindFirstObjectByType<T>(FindObjectsInactive.Include);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);

            if (comp == null)
            {
                EditorGUILayout.LabelField("(Tidak ditemukan di scene aktif)", EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(4f);
                return;
            }

            SerializedObject so = new SerializedObject(comp);
            so.Update();
            bool changed = false;

            foreach (FieldSpec spec in fields)
            {
                SerializedProperty prop = so.FindProperty(spec.fieldName);
                if (prop == null) continue;

                if (!string.IsNullOrEmpty(spec.hint))
                {
                    EditorGUILayout.LabelField(spec.hint, EditorStyles.miniLabel);
                }

                EditorGUI.BeginChangeCheck();
                string val = EditorGUILayout.TextField(spec.label, prop.stringValue ?? "");
                if (EditorGUI.EndChangeCheck())
                {
                    prop.stringValue = val;
                    changed = true;
                }

                CheckMissingTokens(val, spec.requiredTokens);
            }

            if (changed)
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(comp);
                MarkActiveSceneDirty();
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(4f);
        }

        private void DrawMultiComponentSection<T>(string title, FieldSpec[] fields) where T : Component
        {
            T[] comps = FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField($"{title} ({comps.Length} objek)", EditorStyles.boldLabel);

            if (comps.Length == 0)
            {
                EditorGUILayout.LabelField("(Tidak ditemukan di scene aktif)", EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(4f);
                return;
            }

            SerializedObject firstSo = new SerializedObject(comps[0]);
            firstSo.Update();

            foreach (FieldSpec spec in fields)
            {
                SerializedProperty firstProp = firstSo.FindProperty(spec.fieldName);
                if (firstProp == null) continue;

                if (!string.IsNullOrEmpty(spec.hint))
                {
                    EditorGUILayout.LabelField(spec.hint, EditorStyles.miniLabel);
                }

                EditorGUI.BeginChangeCheck();
                string newVal = EditorGUILayout.TextField(spec.label, firstProp.stringValue ?? "");
                if (EditorGUI.EndChangeCheck())
                {
                    foreach (T c in comps)
                    {
                        SerializedObject so = new SerializedObject(c);
                        SerializedProperty p = so.FindProperty(spec.fieldName);
                        if (p != null)
                        {
                            p.stringValue = newVal;
                            so.ApplyModifiedProperties();
                            EditorUtility.SetDirty(c);
                        }
                    }
                    MarkActiveSceneDirty();
                }
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(4f);
        }

        private static void CheckMissingTokens(string value, string[] requiredTokens)
        {
            if (requiredTokens == null || requiredTokens.Length == 0) return;
            foreach (string token in requiredTokens)
            {
                if (!value.Contains(token))
                {
                    EditorGUILayout.HelpBox($"Kode format '{token}' hilang! Pertahankan '{token}' agar angka/nama tampil otomatis.", MessageType.Warning);
                }
            }
        }

        // =====================================================================
        // TAB 3: CUTSCENE (4 CERITA) & CREDIT SCENE
        // =====================================================================
        private void DrawCutsceneAndCreditsTab()
        {
            CutsceneUI cutsceneUI = FindFirstObjectByType<CutsceneUI>(FindObjectsInactive.Include);
            CreditsUI creditsUI = FindFirstObjectByType<CreditsUI>(FindObjectsInactive.Include);

            if (cutsceneUI == null)
            {
                EditorGUILayout.HelpBox(
                    "CutscenePanel belum terpasang di scene. Jalankan menu 'Senayan > Fase 5 - Setup Cutscene, Credits & Ekonomi Bebas' terlebih dahulu!",
                    MessageType.Warning);
            }
            else
            {
                SerializedObject so = new SerializedObject(cutsceneUI);
                so.Update();

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField("Ilustrasi Utama Meja Makan Keluarga (1 Slot untuk Semua Scene Meja Makan)", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(so.FindProperty("familyDiningCg"), new GUIContent("Family Dining CG"));
                EditorGUILayout.EndVertical();

                EditorGUILayout.Space(6f);

                DrawCutsceneListBox(so, "openingSlides",     "1. Cutscene Premis Awal (Setelah Klik Mulai Melaut)");
                DrawCutsceneListBox(so, "level1ClearSlides", "2. Cutscene Lunas Level 1 (Setelah Klik LANJUT -> Masuk Level 2 Laut)");
                DrawCutsceneListBox(so, "level2WonSlides",   "3. Cutscene Lunas Level 2 (Setelah Klik LANJUT -> Credits -> Menu Utama)");
                DrawCutsceneListBox(so, "lostSlides",        "4. Cutscene Gagal Hari 3 (Lose to Win: Pulang Makan Bersama Keluarga)");

                if (so.ApplyModifiedProperties())
                {
                    EditorUtility.SetDirty(cutsceneUI);
                    MarkActiveSceneDirty();
                }
            }

            EditorGUILayout.Space(8f);

            if (creditsUI != null)
            {
                SerializedObject cso = new SerializedObject(creditsUI);
                cso.Update();

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField("Credit Scene (Setelah Cutscene Lunas Level 2 -> Kembali ke Menu Utama)", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Tambahkan nama anggota tim & peran di bagian atas teks credit di bawah:", EditorStyles.wordWrappedMiniLabel);
                SerializedProperty bodyProp = cso.FindProperty("creditsBody");
                if (bodyProp != null)
                {
                    EditorGUI.BeginChangeCheck();
                    string next = EditorGUILayout.TextArea(bodyProp.stringValue ?? "", GUILayout.MinHeight(240f));
                    if (EditorGUI.EndChangeCheck())
                    {
                        bodyProp.stringValue = next;
                        cso.ApplyModifiedProperties();
                        EditorUtility.SetDirty(creditsUI);
                        MarkActiveSceneDirty();
                    }
                }
                EditorGUILayout.EndVertical();
            }
        }

        private static void DrawCutsceneListBox(SerializedObject so, string propName, string title)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null) return;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.PropertyField(prop, new GUIContent(title), true);
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(4f);
        }

        private static void MarkActiveSceneDirty()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.IsValid()) EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
