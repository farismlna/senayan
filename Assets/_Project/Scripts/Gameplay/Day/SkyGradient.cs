using UnityEngine;

// Langit gradasi (warna atas -> bawah) yang dibuat lewat kode, jadi artist tidak perlu menggambar langit.
// Warnanya berpindah halus antar waktu (pagi, siang, sore, magrib) mengikuti jam DayCycle.
// Pasang di objek dengan SpriteRenderer, taruh di BELAKANG gambar pemandangan (langit pemandangan transparan).
// Jangan masukkan objek ini ke daftar roots di SkyTint, supaya warnanya tidak diwarnai dua kali.
[RequireComponent(typeof(SpriteRenderer))]
public class SkyGradient : MonoBehaviour
{
    [System.Serializable]
    public class SkyKey
    {
        [Tooltip("Nama waktu, hanya untuk dibaca di Inspector")]
        public string name;
        [Tooltip("Jam game saat warna ini tampil penuh (6 = 06.00, 18 = 18.00)")]
        public float hour;
        [Tooltip("Warna langit paling atas")]
        public Color top;
        [Tooltip("Warna langit paling bawah (dekat cakrawala)")]
        public Color bottom;
    }

    [Header("Sumber Data")]
    [SerializeField] private DayCycle dayCycle;

    [Header("Ukuran Langit (satuan dunia)")]
    [Tooltip("Lebar x tinggi area langit. Kotak kuning di Scene view menunjukkan areanya")]
    [SerializeField] private Vector2 size = new Vector2(20f, 6f);

    [Header("Warna per Waktu (urut dari jam paling pagi)")]
    [SerializeField] private SkyKey[] keys =
    {
        new SkyKey { name = "Pagi",   hour = 6f,  top = Hex("#2581E5"), bottom = Hex("#FCBB75") },
        new SkyKey { name = "Siang",  hour = 10f, top = Hex("#5A9ED7"), bottom = Hex("#FFFFFF") },
        new SkyKey { name = "Sore",   hour = 14f, top = Hex("#5660B6"), bottom = Hex("#F47B52") },
        new SkyKey { name = "Magrib", hour = 17f, top = Hex("#0D3497"), bottom = Hex("#FB7854") },
    };

    private const int Res = 64;         // tinggi tekstur gradasi (piksel)
    private Texture2D texture;
    private Color[] pixels;
    private float lastHour = -1f;

    private void Awake()
    {
        // Buat tekstur 64x64 lalu jadikan sprite berukuran 1x1 satuan dunia.
        texture = new Texture2D(Res, Res, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        pixels = new Color[Res * Res];

        var sr = GetComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(texture, new Rect(0, 0, Res, Res), new Vector2(0.5f, 0.5f), Res);
        sr.color = Color.white;
        transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    private void Update()
    {
        float hour = dayCycle != null ? dayCycle.ClockHour : keys[0].hour;

        // Gambar ulang hanya kalau jam berubah cukup jauh (hemat untuk WebGL).
        if (Mathf.Abs(hour - lastHour) < 0.02f) return;
        lastHour = hour;

        GetColors(hour, out Color top, out Color bottom);
        for (int y = 0; y < Res; y++)
        {
            Color c = Color.Lerp(bottom, top, y / (Res - 1f)); // y = 0 di bawah
            for (int x = 0; x < Res; x++) pixels[y * Res + x] = c;
        }
        texture.SetPixels(pixels);
        texture.Apply();
    }

    // Cari dua waktu yang mengapit jam sekarang, lalu campur warnanya.
    private void GetColors(float hour, out Color top, out Color bottom)
    {
        if (hour <= keys[0].hour)
        {
            top = keys[0].top;
            bottom = keys[0].bottom;
            return;
        }

        for (int i = 0; i < keys.Length - 1; i++)
        {
            SkyKey a = keys[i];
            SkyKey b = keys[i + 1];
            if (hour <= b.hour)
            {
                float t = Mathf.InverseLerp(a.hour, b.hour, hour);
                top = Color.Lerp(a.top, b.top, t);
                bottom = Color.Lerp(a.bottom, b.bottom, t);
                return;
            }
        }

        SkyKey last = keys[keys.Length - 1];
        top = last.top;
        bottom = last.bottom;
    }

    private void OnDestroy()
    {
        if (texture != null) Destroy(texture);
    }

    // Kotak kuning di Scene view supaya mudah menaruh dan mengatur ukuran langit.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, new Vector3(size.x, size.y, 0f));
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }
}
