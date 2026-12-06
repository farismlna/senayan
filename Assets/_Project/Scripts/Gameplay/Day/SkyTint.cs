using UnityEngine;

// Warna background pelan-pelan berubah dari pagi ke jingga saat magrib, mengikuti jam DayCycle.
// Warna dikalikan dengan warna asli tiap gambar, jadi background dari artist cukup digambar dengan warna siang.
public class SkyTint : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private DayCycle dayCycle;

    [Header("Yang Diwarnai")]
    [Tooltip("Objek background (Env_Pantai, Env_Laut). Semua SpriteRenderer di dalamnya ikut berubah warna")]
    [SerializeField] private Transform[] roots;

    [Header("Warna")]
    [Tooltip("Kiri = pagi, kanan = magrib. Putih = warna asli gambar")]
    [SerializeField] private Gradient tint = DefaultTint();

    private SpriteRenderer[] renderers;
    private Color[] baseColors;

    private void Awake()
    {
        // Simpan warna asli semua gambar background (termasuk yang sedang nonaktif).
        var list = new System.Collections.Generic.List<SpriteRenderer>();
        foreach (Transform root in roots)
            foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.GetComponent<SkyGradient>() == null) list.Add(sr); // langit gradasi punya warna sendiri
        renderers = list.ToArray();
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].color;
    }

    private void Update()
    {
        Color c = tint.Evaluate(dayCycle.DayProgress01);
        for (int i = 0; i < renderers.Length; i++)
        {
            Color b = baseColors[i];
            renderers[i].color = new Color(b.r * c.r, b.g * c.g, b.b * c.b, b.a);
        }
    }

    // Warna bawaan: siang biasa sampai lebih dari separuh hari, lalu menguning, lalu jingga.
    private static Gradient DefaultTint()
    {
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 0.55f),
                new GradientColorKey(new Color(1f, 0.88f, 0.72f), 0.8f),
                new GradientColorKey(new Color(0.95f, 0.62f, 0.45f), 1f),
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }
}
