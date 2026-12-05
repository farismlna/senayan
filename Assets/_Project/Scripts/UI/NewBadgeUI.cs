using DG.Tweening;
using UnityEngine;

// Label "Baru!" yang membal muncul saat pertama kali mendapat suatu jenis ikan, lalu hilang bersamaan dengan reveal.
// Pasang di objek label itu sendiri (di dalam CatchPopup).
// PENTING: biarkan objeknya AKTIF di scene. Script ini yang menyembunyikannya saat game mulai.
// Hanya MENDENGAR CatchLog.
public class NewBadgeUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private CatchLog catchLog;

    [Header("Tampilan")]
    [Tooltip("Jeda sebelum muncul agar selaras dengan reveal saat ikan masuk kapal")]
    [SerializeField] private float revealDelay = 1.3f;
    [Tooltip("Lama label tampil (detik). Samakan dengan showTime CatchPopupUI")]
    [SerializeField] private float showDuration = 2.2f;

    private Sequence badgeSeq;

    private void Awake()
    {
        // Mendengar dari Awake (bukan OnEnable), karena objek ini dinonaktifkan saat tidak tampil.
        catchLog.OnFishLogged += HandleLogged;
        transform.localScale = Vector3.zero;
    }

    private void OnDestroy()
    {
        badgeSeq?.Kill();
        if (catchLog != null) catchLog.OnFishLogged -= HandleLogged;
    }

    private void Start()
    {
        gameObject.SetActive(false);
    }

    private void HandleLogged(FishData fish, float weight, bool isNew)
    {
        if (!isNew) return;

        badgeSeq?.Kill();
        gameObject.SetActive(true);
        transform.DOKill();
        transform.localScale = Vector3.zero;
        transform.localRotation = Quaternion.Euler(0f, 0f, -12f);

        badgeSeq = DOTween.Sequence()
            .AppendInterval(Mathf.Max(0f, revealDelay))
            .Append(transform.DOScale(1f, 0.28f).SetEase(Ease.OutBack))
            .Join(transform.DOLocalRotate(Vector3.zero, 0.28f).SetEase(Ease.OutBack))
            .AppendInterval(showDuration + 0.35f) // tunggu sampai CanvasGroup induk selesai fadeout bersamaan
            .OnComplete(() => gameObject.SetActive(false))
            .SetTarget(transform)
            .SetLink(gameObject);
    }
}
