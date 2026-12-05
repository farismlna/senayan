using System;
using DG.Tweening;
using UnityEngine;

// Pelampung: terbang melengkung ke air, mengapung naik turun, lalu bisa digulung kembali.
// Disembunyikan (SpriteRenderer mati) saat tidak sedang dilempar.
[RequireComponent(typeof(SpriteRenderer))]
public class Bobber : MonoBehaviour
{
    [Header("Skala (efek jauh-dekat)")]
    [Tooltip("Skala pelampung di titik paling dekat")]
    [SerializeField] private float nearScale = 0.35f;
    [Tooltip("Skala pelampung di titik paling jauh (makin jauh makin kecil)")]
    [SerializeField] private float farScale = 0.15f;

    [Header("Mengapung")]
    [Tooltip("Seberapa jauh pelampung naik turun di air")]
    [SerializeField] private float bobHeight = 0.05f;
    [Tooltip("Lama satu kali turun (detik)")]
    [SerializeField] private float bobDuration = 0.8f;

    [Header("Disambar Ikan")]
    [Tooltip("Seberapa dalam pelampung tenggelam saat ikan menyambar")]
    [SerializeField] private float biteDip = 0.15f;

    [Header("Umpan Hidup")]
    [Tooltip("Warna pelampung saat ada umpan hidup")]
    [SerializeField] private Color liveBaitColor = new Color(1f, 0.8f, 0.2f);
    [Tooltip("(Opsional) Tanda bintang di atas pelampung, aktif saat ada umpan hidup. Objek anak Bobber")]
    [SerializeField] private GameObject liveBaitMark;

    private SpriteRenderer spriteRenderer;
    private Color normalColor;
    private Vector3 restPosition; // posisi pelampung saat diam di air
    private float restScale;

    // Dipakai FishingLine untuk tahu kapan senar perlu digambar.
    public bool IsVisible => spriteRenderer.enabled;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.enabled = false;
        normalColor = spriteRenderer.color;
        if (liveBaitMark != null) liveBaitMark.SetActive(false);
    }

    // Terbang dari 'from' ke 'to' dengan lengkungan. depth (0..1) mengatur ukuran akhir.
    public void FlyTo(Vector3 from, Vector3 to, float depth, float duration, float jumpPower, Action onLanded)
    {
        transform.DOKill();
        spriteRenderer.enabled = true;
        transform.position = from;
        transform.localScale = Vector3.one * nearScale;

        float endScale = Mathf.Lerp(nearScale, farScale, depth);
        transform.DOScale(endScale, duration).SetLink(gameObject);
        transform.DOJump(to, jumpPower, 1, duration)
            .SetEase(Ease.Linear)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                StartBobbing(endScale);
                onLanded?.Invoke();
            });
    }

    // Ditarik kembali ke ujung joran, lalu disembunyikan.
    public void ReturnTo(Vector3 to, float duration, Action onDone)
    {
        transform.DOKill();
        transform.DOScale(nearScale, duration).SetLink(gameObject);
        transform.DOMove(to, duration)
            .SetEase(Ease.InQuad)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                spriteRenderer.enabled = false;
                onDone?.Invoke();
            });
    }

    // Umpan hidup aktif: pelampung berganti warna (dan tanda bintang muncul kalau ada).
    public void SetLiveBait(bool on)
    {
        spriteRenderer.color = on ? liveBaitColor : normalColor;
        if (liveBaitMark != null) liveBaitMark.SetActive(on);
    }

    // Ikan menyambar: pelampung tenggelam cepat lalu bergetar.
    public void PlayBite()
    {
        ResetToRest();
        transform.DOPunchScale(Vector3.one * restScale * 0.4f, 0.25f, 8).SetLink(gameObject);
        transform.DOMoveY(restPosition.y - biteDip, 0.08f)
            .SetLink(gameObject)
            .OnComplete(() =>
                transform.DOMoveY(restPosition.y - biteDip * 1.5f, 0.06f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetLink(gameObject));
    }

    // Sambaran selesai (dikait atau terlambat): kembali mengapung biasa.
    public void StopBite()
    {
        ResetToRest();
        BobLoop();
    }

    private void StartBobbing(float scale)
    {
        restPosition = transform.position;
        restScale = scale;

        // Cipratan kecil saat menyentuh air.
        transform.DOPunchScale(Vector3.one * scale * 0.3f, 0.3f, 6).SetLink(gameObject);
        BobLoop();
    }

    // Naik turun terus (Yoyo) sampai di-DOKill.
    private void BobLoop()
    {
        transform.DOMoveY(restPosition.y - bobHeight, bobDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(gameObject);
    }

    // Hentikan semua tween dan kembalikan pelampung ke posisi dan ukuran diamnya.
    private void ResetToRest()
    {
        transform.DOKill();
        transform.position = restPosition;
        transform.localScale = Vector3.one * restScale;
    }
}
