using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// HUD hari: nomor hari, jam, bar waktu menuju magrib, sisa utang, dan peringatan menjelang magrib.
// Hanya MEMBACA dan MENDENGAR DayCycle dan Debt.
public class DayHudUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private DayCycle dayCycle;
    [SerializeField] private Debt debt;

    [Header("Tampilan")]
    [SerializeField] private Text dayText;
    [Tooltip("Isi bar waktu (Pivot X harus 0). Penuh = magrib")]
    [SerializeField] private RectTransform timeFill;
    [SerializeField] private Image timeFillImage;
    [SerializeField] private Text debtText;
    [Tooltip("(Opsional) Teks jam, misal \"14.30\"")]
    [SerializeField] private Text clockText;

    [Header("Peringatan Magrib (opsional)")]
    [Tooltip("Objek peringatan (misal banner \"17.00 Magrib\"). Nonaktif di awal, muncul sebentar saat jam 17.00")]
    [SerializeField] private GameObject magribWarning;
    [Tooltip("Lama peringatan tampil (detik)")]
    [SerializeField] private float warningDuration = 3f;

    [Header("Warna Bar Waktu")]
    [SerializeField] private Color morningColor = new Color(1f, 0.85f, 0.4f);
    [SerializeField] private Color magribColor = new Color(0.9f, 0.35f, 0.2f);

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
        timeFill.localScale = new Vector3(t, 1f, 1f);
        timeFillImage.color = Color.Lerp(morningColor, magribColor, t);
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
        dayText.text = $"Hari {day}/{dayCycle.TotalDays}";
        dayText.transform.DOKill(true);
        dayText.transform.DOPunchScale(Vector3.one * 0.3f, 0.4f, 6).SetLink(dayText.gameObject);
    }

    private void HandleDebtChanged(int remaining)
    {
        debtText.text = MoneyFormat.ToRupiah(remaining);
        debtText.transform.DOKill(true);
        debtText.transform.DOPunchScale(Vector3.one * 0.2f, 0.3f, 6).SetLink(debtText.gameObject);
    }
}
