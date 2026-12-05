using DG.Tweening;
using UnityEngine;

// Label "Baru!" yang membal muncul saat pertama kali mendapat suatu jenis ikan, lalu hilang sendiri.
// Pasang di objek label itu sendiri (misal di dalam CatchPopup).
// PENTING: biarkan objeknya AKTIF di scene. Script ini yang menyembunyikannya saat game mulai.
// Hanya MENDENGAR CatchLog.
public class NewBadgeUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private CatchLog catchLog;

    [Header("Tampilan")]
    [Tooltip("Lama label tampil (detik). Samakan kira-kira dengan lama popup tangkapan")]
    [SerializeField] private float showDuration = 2.5f;

    private void Awake()
    {
        // Mendengar dari Awake (bukan OnEnable), karena objek ini dinonaktifkan saat tidak tampil.
        catchLog.OnFishLogged += HandleLogged;
        transform.localScale = Vector3.zero;
    }

    private void OnDestroy()
    {
        if (catchLog != null) catchLog.OnFishLogged -= HandleLogged;
    }

    private void Start()
    {
        gameObject.SetActive(false);
    }

    private void HandleLogged(FishData fish, float weight, bool isNew)
    {
        if (!isNew) return;

        gameObject.SetActive(true);
        transform.DOKill();
        transform.localScale = Vector3.zero;
        transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
        DOTween.Sequence()
            .Append(transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack))
            .Join(transform.DOLocalRotate(Vector3.zero, 0.3f).SetEase(Ease.OutBack))
            .AppendInterval(showDuration)
            .Append(transform.DOScale(0f, 0.2f).SetEase(Ease.InBack))
            .OnComplete(() => gameObject.SetActive(false))
            .SetTarget(transform)
            .SetLink(gameObject);
    }
}
