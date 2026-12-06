using UnityEditor;

namespace Senayan.EditorTools
{
    /// <summary>
    /// Menu Fase 4 terpisah: menerapkan SEMUA update Tutorial (font 21 tegas, posisi Rhythm bebas tabrakan,
    /// freeze-frame pelampung kuning, branching Sampah vs Ikan) SEKALIGUS mempertahankan/membangun
    /// Menu Utama S-02 (opaque + rig karakter in-game lengkap) dalam 1 klik tanpa saling menimpa!
    /// </summary>
    public static class SenayanFase4Setup
    {
        [MenuItem("Senayan/Fase 4 - Apply Tutorial Polish & Title Screen (All-in-One)", false, 40)]
        public static void ApplyAllFase4()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Senayan Fase 4", "Matikan Play Mode dulu (klik ▶) sebelum menjalankan Fase 4.", "OK");
                return;
            }

            // Jalankan Tutorial Polish dulu, lalu pastikan Dedicated Title Screen (S-02) & urutan layer tetap utuh di atas!
            SenayanTutorialSetup.RunSetup(showDialog: false);
            SenayanTitleSetup.RunSetup(showDialog: false);

            EditorUtility.DisplayDialog(
                "Fase 4 Selesai!",
                "Semua perbaikan sudah dipasang rapi dalam 1 klik (tanpa saling menimpa):\n\n" +
                "1. Tutorial Interaktif Dinamis:\n" +
                "   • Font tegas 21px & kotak 600x178 (tidak mengecil lagi)\n" +
                "   • Dialog Rhythm bersih 47px di atas bar Rhythm\n" +
                "   • Freeze-frame aktif pada sambaran lemparan 1 & 2 (pelampung kuning)\n" +
                "   • Branching Sampah pertama kali vs Ikan Asli\n\n" +
                "2. Menu Utama (S-02) Utuh:\n" +
                "   • 100% opaque + rig karakter in-game lengkap (Rod, Body, ArmReel, HandGrip)\n" +
                "   • Urutan layer rapi (TitlePanel di atas HUD & Tutorial, di bawah Pause & Settings)\n\n" +
                "Tekan Ctrl+S lalu klik Play (▶) untuk tes!",
                "Siap!");
        }
    }
}
