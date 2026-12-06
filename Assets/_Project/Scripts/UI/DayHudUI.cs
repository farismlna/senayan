using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// HUD hari: nomor hari, jam, indikator waktu memutar (radial clock) atau bar waktu, sisa utang, dan peringatan magrib.
// Hanya MEMBACA dan MENDENGAR DayCycle dan Debt.
public class DayHudUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private DayCycle dayCycle;
    [SerializeField] private Debt debt;

    [Header("Tampilan")]
    [SerializeField] private Text dayText;
    [Tooltip("(Opsional) Isi bar waktu lama (Pivot X = 0). Kosongkan jika memakai Jam Radial")]
    [SerializeField] private RectTransform timeFill;
    [SerializeField] private Image timeFillImage;
    [SerializeField] private Text debtText;
    [Tooltip("(Opsional) Teks jam, misal \"14.30\"")]
    [SerializeField] private Text clockText;

    [Header("Jam Waktu Berputar / Radial (opsional)")]
    [Tooltip("Image lingkaran (Image Type = Filled, Radial360, Top, Clockwise) di sebelah kanan DayHud")]
    [SerializeField] private Image clockDialFill;
    [Tooltip("Jarum jam yang berputar 0° -> -360° searah jarum jam dari pagi sampai magrib")]
    [SerializeField] private RectTransform clockHand;

    [Header("Peringatan Magrib (opsional)")]
    [Tooltip("Objek peringatan (misal banner \"17.00 Magrib\"). Nonaktif di awal, muncul sebentar saat jam 17.00")]
    [SerializeField] private GameObject magribWarning;
    [Tooltip("Lama peringatan tampil (detik)")]
    [SerializeField] private float warningDuration = 3f;

    [Header("Warna Waktu")]
    [SerializeField] private Color morningColor = new Color(0.965f, 0.788f, 0.431f); // #F6C96E
    [SerializeField] private Color magribColor = new Color(0.91f, 0.455f, 0.231f);   // #E8743B

    private void OnEnable()
    {
        dayCycle.OnDayStarted += HandleDayStarted;
        dayCycle.OnMagribWarning += HandleMagribWarning;
        debt.OnChanged += HandleDebtChanged;
    }

    private void OnDisable()
    {
        dayCycle.OnDayStarted -= HandleDayStarted;
        dayCycle.OnMagribWarning -= HandleMagribWarning;
        debt.OnChanged -= HandleDebtChanged;
    }

    private void Start()
    {
        debtText.text = MoneyFormat.ToRupiah(debt.Remaining);
        if (magribWarning != null) magribWarning.SetActive(false);
    }

    private void Update()
    {
        float t = dayCycle.DayProgress01;
        Color col = Color.Lerp(morningColor, magribColor, t);

        if (timeFill != null) timeFill.localScale = new Vector3(t, 1f, 1f);
        if (timeFillImage != null) timeFillImage.color = col;

        if (clockDialFill != null)
        {
            clockDialFill.fillAmount = t;
            clockDialFill.color = col;
        }
        if (clockHand != null)
        {
            clockHand.localRotation = Quaternion.Euler(0f, 0f, -t * 360f);
        }

        if (clockText != null) clockText.text = dayCycle.ClockText;
    }

    // Peringatan membal masuk, tampil sebentar, lalu hilang.
    private void HandleMagribWarning()
    {
        if (magribWarning == null) return;
        Transform w = magribWarning.transform;
        magribWarning.SetActive(true);
        w.DOKill();
        w.localScale = Vector3.zero;
        DOTween.Sequence()
            .Append(w.DOScale(1f, 0.35f).SetEase(Ease.OutBack))
            .Append(w.DOPunchScale(Vector3.one * 0.1f, 0.4f, 6))
            .AppendInterval(warningDuration)
            .Append(w.DOScale(0f, 0.25f).SetEase(Ease.InBack))
            .OnComplete(() => magribWarning.SetActive(false))
            .SetTarget(w)
            .SetLink(magribWarning);
    }

    private void HandleDayStarted(int day)
    {
        string zoneTag = dayCycle.LevelCount > 1
            ? (dayCycle.LevelIndex == 0 ? " · PANTAI" : " · LAUT")
            : "";
        dayText.text = $"HARI {day}/{dayCycle.TotalDays}{zoneTag}";
        dayText.transform.DOKill(true);
        dayText.transform.DOPunchScale(Vector3.one * 0.2f, 0.35f, 6).SetLink(dayText.gameObject);
    }

    private void HandleDebtChanged(int remaining)
    {
        debtText.text = MoneyFormat.ToRupiah(remaining);
        debtText.transform.DOKill(true);
        debtText.transform.DOPunchScale(Vector3.one * 0.2f, 0.3f, 6).SetLink(debtText.gameObject);
    }
}
