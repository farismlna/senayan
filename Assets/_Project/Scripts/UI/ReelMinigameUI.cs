using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Tampilan minigame "Ikuti Ikan" (mengikuti panel IKUTI IKAN di Figma). Hanya MEMBACA dan MENDENGAR ReelMinigame.
// Bar tangkap (kiri), jalur dengan kotak tangkap + ikon ikan, bar tegangan senar (bawah), titik tier ikan (atas).
public class ReelMinigameUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private ReelMinigame minigame;

    [Header("Panel")]
    [Tooltip("CanvasGroup panel minigame, untuk menyembunyikan panel saat tidak menarik ikan")]
    [SerializeField] private CanvasGroup group;

    [Header("Bar Tangkap (Pivot Y harus 0)")]
    [SerializeField] private RectTransform barFill;

    [Header("Jalur")]
    [Tooltip("Jalur vertikal tempat kotak dan ikan bergerak")]
    [SerializeField] private RectTransform track;
    [Tooltip("Kotak tangkap. Anchor bawah-melebar, Pivot Y = 0")]
    [SerializeField] private RectTransform catchBox;
    [SerializeField] private Image catchBoxImage;
    [Tooltip("Ikon ikan. Anchor bawah-tengah, Pivot tengah")]
    [SerializeField] private RectTransform fishIcon;
    [Tooltip("(Opsional) Image di Fish Icon. Diisi gambar ikan yang sedang ditarik, dihitamkan jadi siluet misterius")]
    [SerializeField] private Image fishImage;
    [Tooltip("Warna siluet ikan (hitam = ikan misterius)")]
    [SerializeField] private Color silhouetteColor = Color.black;
    [SerializeField] private Color boxInColor = new Color(0.45f, 0.8f, 0.35f, 0.85f);
    [SerializeField] private Color boxOutColor = new Color(0.95f, 0.85f, 0.65f, 0.85f);

    [Header("Tegangan Senar (Pivot X harus 0)")]
    [SerializeField] private RectTransform tensionFill;
    [SerializeField] private Image tensionImage;
    [SerializeField] private Color tensionLowColor = new Color(1f, 0.85f, 0.35f);
    [SerializeField] private Color tensionHighColor = new Color(0.9f, 0.2f, 0.15f);

    [Header("Tier Ikan")]
    [Tooltip("Titik tier ikan (tier 2 = 2 titik menyala). Urut dari kiri")]
    [SerializeField] private Image[] tierPips;
    [SerializeField] private Color pipOnColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color pipOffColor = new Color(1f, 1f, 1f, 0.15f);

    [Header("Transisi ke Rhythm")]
    [Tooltip("Tulisan \"AMBIL!\" yang muncul saat bar penuh. Objeknya boleh nonaktif di awal")]
    [SerializeField] private RectTransform barFullBanner;

    private Vector2 panelPos;

    private void Awake()
    {
        panelPos = ((RectTransform)group.transform).anchoredPosition;
    }

    private void OnEnable()
    {
        minigame.OnFishInBoxChanged += HandleFishInBoxChanged;
        minigame.OnBarFull += HandleBarFull;
    }

    private void OnDisable()
    {
        minigame.OnFishInBoxChanged -= HandleFishInBoxChanged;
        minigame.OnBarFull -= HandleBarFull;
    }

    private void Update()
    {
        group.alpha = minigame.IsActive ? 1f : 0f;
        if (!minigame.IsActive) return;

        float h = track.rect.height;
        barFill.localScale = new Vector3(1f, minigame.Bar, 1f);

        // Kotak dan ikan di jalur (0 = bawah, 1 = atas).
        catchBox.anchoredPosition = new Vector2(catchBox.anchoredPosition.x, minigame.BoxPos * h);
        catchBox.sizeDelta = new Vector2(catchBox.sizeDelta.x, minigame.BoxSize * h);
        fishIcon.anchoredPosition = new Vector2(fishIcon.anchoredPosition.x, minigame.FishPos * h);
        catchBoxImage.color = minigame.FishInBox ? boxInColor : boxOutColor;

        // Siluet ikan: pakai gambar ikan yang sedang ditarik, diwarnai hitam.
        FishData fish = minigame.CurrentFish;
        if (fishImage != null && fish != null && fish.sprite != null && fishImage.sprite != fish.sprite)
        {
            fishImage.sprite = fish.sprite;
            fishImage.preserveAspect = true;
            fishImage.color = silhouetteColor;
        }

        // Tegangan: makin penuh makin merah, dan panel bergetar saat hampir putus.
        tensionFill.localScale = new Vector3(minigame.Tension, 1f, 1f);
        tensionImage.color = Color.Lerp(tensionLowColor, tensionHighColor, minigame.Tension);
        RectTransform panel = (RectTransform)group.transform;
        float shake = minigame.IsReady && minigame.Tension > 0.6f ? (minigame.Tension - 0.6f) * 15f : 0f;
        panel.anchoredPosition = panelPos + Random.insideUnitCircle * shake;

        for (int i = 0; i < tierPips.Length; i++)
            tierPips[i].color = minigame.CurrentFish != null && i < minigame.CurrentFish.tier ? pipOnColor : pipOffColor;
    }

    // Bar penuh: "AMBIL!" membal masuk, lalu mengecil hilang tepat sebelum fase rhythm.
    private void HandleBarFull()
    {
        if (barFullBanner == null) return;

        GameObject banner = barFullBanner.gameObject;
        barFullBanner.DOKill();
        banner.SetActive(true);
        barFullBanner.localScale = Vector3.zero;

        float hold = Mathf.Max(0f, minigame.RhythmIntroTime - 0.4f);
        DOTween.Sequence()
            .Append(barFullBanner.DOScale(1f, 0.25f).SetEase(Ease.OutBack))
            .AppendInterval(hold)
            .Append(barFullBanner.DOScale(0f, 0.15f).SetEase(Ease.InBack))
            .OnComplete(() => banner.SetActive(false))
            .SetTarget(barFullBanner)
            .SetLink(banner);
    }

    private void HandleFishInBoxChanged(bool inBox)
    {
        // Ikan masuk kotak: kotak "pop" kecil.
        if (!inBox) return;
        catchBox.DOKill(true);
        catchBox.DOPunchScale(new Vector3(0.15f, 0.05f, 0f), 0.2f, 6).SetLink(catchBox.gameObject);
    }
}
