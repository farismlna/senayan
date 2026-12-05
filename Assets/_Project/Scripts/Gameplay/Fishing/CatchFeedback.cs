using DG.Tweening;
using UnityEngine;

// Efek "juice" saat memancing: ikan melompat keluar air ke perahu saat didapat, dan layar bergoyang.
// Hanya MENDENGAR BiteSystem dan memainkan animasi. Tidak mengubah hasil tangkapan.
public class CatchFeedback : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private BiteSystem bite;
    [SerializeField] private Bobber bobber;
    [Tooltip("Titik tujuan ikan melompat (perahu nelayan)")]
    [SerializeField] private Transform catchTarget;
    [Tooltip("SpriteRenderer untuk ikan yang melompat. Objeknya boleh nonaktif di awal")]
    [SerializeField] private SpriteRenderer jumpSprite;
    [Tooltip("Kamera yang digoyang")]
    [SerializeField] private Transform cameraTransform;

    [Header("Ukuran Ikan Melompat")]
    [Tooltip("Skala ikan tier 1 (gambar 400x200 px = 4x2 unit di skala 1)")]
    [SerializeField] private float tier1Scale = 0.3f;
    [Tooltip("Skala ikan tier 4")]
    [SerializeField] private float tier4Scale = 0.5f;
    [SerializeField] private float junkScale = 0.35f;

    [Header("Gerakan")]
    [Tooltip("Seberapa tinggi ikan muncul dari air sebelum melompat (unit)")]
    [SerializeField] private float riseHeight = 0.8f;
    [Tooltip("Tinggi lengkungan lompatan ke perahu (unit)")]
    [SerializeField] private float jumpPower = 2f;
    [SerializeField] private float jumpDuration = 0.7f;

    [Header("Layar Goyang")]
    [Tooltip("Goyang kecil saat pelampung disambar")]
    [SerializeField] private float biteShake = 0.08f;
    [Tooltip("Goyang besar saat dapat ikan besar")]
    [SerializeField] private float bigCatchShake = 0.25f;
    [Tooltip("Tier minimal untuk goyang besar")]
    [SerializeField] private int bigCatchTier = 3;

    private Vector3 cameraHome;

    private void Awake()
    {
        cameraHome = cameraTransform.position;
        jumpSprite.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        bite.OnFishBite += HandleBite;
        bite.OnFishCaught += HandleCaught;
    }

    private void OnDisable()
    {
        bite.OnFishBite -= HandleBite;
        bite.OnFishCaught -= HandleCaught;
    }

    private void HandleBite() => Shake(biteShake, 0.2f);

    private void HandleCaught(FishData fish, float weight)
    {
        if (!fish.isJunk && fish.tier >= bigCatchTier) Shake(bigCatchShake, 0.35f);
        if (fish.sprite != null) PlayJump(fish, weight);
    }

    private void PlayJump(FishData fish, float weight)
    {
        Transform t = jumpSprite.transform;
        t.DOKill();

        // Ukuran ikut tier, lalu sedikit lebih besar kalau ikannya berat.
        float scale = junkScale;
        if (!fish.isJunk)
        {
            float tierT = (fish.tier - 1) / 3f;
            float weightT = Mathf.InverseLerp(fish.minWeight, fish.maxWeight, weight);
            scale = Mathf.Lerp(tier1Scale, tier4Scale, tierT) * Mathf.Lerp(0.85f, 1.15f, weightT);
        }

        Vector3 start = bobber.transform.position;
        jumpSprite.sprite = fish.sprite;
        jumpSprite.flipX = catchTarget.position.x < start.x; // gambar menghadap kanan, balik kalau melompat ke kiri
        jumpSprite.gameObject.SetActive(true);
        t.position = start;
        t.rotation = Quaternion.identity;
        t.localScale = Vector3.zero;

        // Muncul dari air -> menggeliat -> melompat berputar ke perahu -> mengecil hilang.
        DOTween.Sequence()
            .Append(t.DOScale(scale, 0.2f).SetEase(Ease.OutBack))
            .Join(t.DOMoveY(start.y + riseHeight, 0.3f).SetEase(Ease.OutQuad))
            .Append(t.DOPunchRotation(new Vector3(0f, 0f, 25f), 0.35f, 8))
            .Append(t.DOJump(catchTarget.position, jumpPower, 1, jumpDuration).SetEase(Ease.Linear))
            .Join(t.DORotate(new Vector3(0f, 0f, jumpSprite.flipX ? 360f : -360f), jumpDuration, RotateMode.FastBeyond360))
            .Append(t.DOScale(0f, 0.15f).SetEase(Ease.InBack))
            .OnComplete(() => jumpSprite.gameObject.SetActive(false))
            .SetTarget(t)
            .SetLink(jumpSprite.gameObject);
    }

    private void Shake(float strength, float duration)
    {
        if (strength <= 0f) return;
        // Hentikan goyangan sebelumnya dan kembalikan kamera ke posisi awal, supaya kamera tidak bergeser.
        cameraTransform.DOKill();
        cameraTransform.position = cameraHome;
        cameraTransform.DOShakePosition(duration, strength, 20)
            .OnComplete(() => cameraTransform.position = cameraHome)
            .SetLink(cameraTransform.gameObject);
    }
}
