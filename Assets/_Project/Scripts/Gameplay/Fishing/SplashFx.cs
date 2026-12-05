using DG.Tweening;
using UnityEngine;

// Cipratan air (gambar diam dari artist) di posisi pelampung:
// saat pelampung jatuh ke air, saat ikan menyambar, dan saat ikan berhasil ditarik keluar.
// Muncul membesar lalu memudar. Hanya MENDENGAR CastController dan BiteSystem.
public class SplashFx : MonoBehaviour
{
    [Header("Sumber Event")]
    [SerializeField] private CastController cast;
    [SerializeField] private BiteSystem bite;
    [Tooltip("Pelampung: cipratan muncul di posisinya")]
    [SerializeField] private Transform bobber;

    [Header("Tampilan")]
    [Tooltip("SpriteRenderer berisi FX_Cipratan (anak objek ini). Sorting Order di atas pelampung")]
    [SerializeField] private SpriteRenderer splash;
    [Tooltip("Geser posisi cipratan dari titik pelampung (supaya pas di permukaan air)")]
    [SerializeField] private Vector2 offset = new Vector2(0f, 0.1f);

    [Header("Ukuran per Kejadian")]
    [SerializeField] private float landScale = 0.5f;
    [SerializeField] private float biteScale = 0.35f;
    [SerializeField] private float caughtScale = 0.7f;
    [Tooltip("Lama cipratan tampil sampai hilang (detik)")]
    [SerializeField] private float duration = 0.5f;

    private void Awake()
    {
        splash.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        cast.OnBobberLanded += HandleLanded;
        bite.OnFishBite += HandleBite;
        bite.OnFishCaught += HandleCaught;
    }

    private void OnDisable()
    {
        cast.OnBobberLanded -= HandleLanded;
        bite.OnFishBite -= HandleBite;
        bite.OnFishCaught -= HandleCaught;
    }

    private void HandleLanded(float depth) => Play(landScale);
    private void HandleBite() => Play(biteScale);
    private void HandleCaught(FishData fish, float weight) => Play(caughtScale);

    private void Play(float size)
    {
        Transform t = splash.transform;
        t.DOKill();
        splash.DOKill();
        t.position = bobber.position + (Vector3)offset;
        t.localScale = Vector3.one * size * 0.4f;
        splash.color = Color.white;
        splash.gameObject.SetActive(true);

        // Membesar cepat, lalu memudar.
        DOTween.Sequence()
            .Append(t.DOScale(size, duration * 0.4f).SetEase(Ease.OutBack))
            .Append(splash.DOFade(0f, duration * 0.6f))
            .OnComplete(() => splash.gameObject.SetActive(false))
            .SetTarget(t)
            .SetLink(splash.gameObject);
    }
}
