using UnityEditor;

namespace Senayan.EditorTools
{
    /// <summary>
    /// Menu Fase 7 terpisah: memasang naskah final asli tim (20 slide di 4 cutscene),
    /// ilustrasi CG_MakanBersama.png + CG_Scroll.png horizontal (diputar 90°),
    /// dan daftar nama tim + kredit aset di CreditsPanel tanpa mengganggu Fase 4 & Fase 6!
    /// </summary>
    public static class SenayanFase7Setup
    {
        [MenuItem("Senayan/Fase 7 - Apply Final Story, Dining Scroll CG & Credits", false, 70)]
        public static void ApplyFinalStoryAndArt()
        {
            SenayanCutsceneSetup.SetupFase5();
        }
    }
}
