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

    private SpriteRenderer spriteRenderer;

    // Dipakai FishingLine untuk tahu kapan senar perlu digambar.
    public bool IsVisible => spriteRenderer.enabled;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.enabled = false;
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

    private void StartBobbing(float scale)
    {
        // Cipratan kecil saat menyentuh air.
        transform.DOPunchScale(Vector3.one * scale * 0.3f, 0.3f, 6).SetLink(gameObject);

        // Naik turun terus (Yoyo) sampai di-DOKill saat digulung.
        transform.DOMoveY(transform.position.y - bobHeight, bobDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(gameObject);
    }
}
