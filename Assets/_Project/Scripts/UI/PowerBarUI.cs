using UnityEngine;

// Power bar vertikal. Hanya MEMBACA CastController, tidak menjalankan logika game.
// Tinggi penuh bar = laut paling dalam. Area terang = batas Joran sekarang.
// Isian bar = kedalaman yang akan didapat kalau Spasi dilepas sekarang.
public class PowerBarUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private CastController cast;

    [Header("Bagian Bar (Pivot Y harus 0)")]
    [Tooltip("Area yang bisa dijangkau Joran sekarang")]
    [SerializeField] private RectTransform joranArea;
    [Tooltip("Isian power")]
    [SerializeField] private RectTransform fill;

    [Header("Tampil/Sembunyi")]
    [Tooltip("CanvasGroup di objek PowerBar, untuk menyembunyikan bar saat tidak mengisi power")]
    [SerializeField] private CanvasGroup group;

    private void Update()
    {
        bool isCharging = cast.State == CastController.CastState.Charging;
        group.alpha = isCharging ? 1f : 0f;

        // Skala Y 0..1 membuat bar tumbuh dari bawah (karena Pivot Y = 0).
        joranArea.localScale = new Vector3(1f, cast.MaxDepth, 1f);
        fill.localScale = new Vector3(1f, cast.Power * cast.MaxDepth, 1f);
    }
}
