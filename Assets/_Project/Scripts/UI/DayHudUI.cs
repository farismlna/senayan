using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// HUD hari: nomor hari, bar waktu menuju magrib, dan sisa utang.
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

    [Header("Warna Bar Waktu")]
    [SerializeField] private Color morningColor = new Color(1f, 0.85f, 0.4f);
    [SerializeField] private Color magribColor = new Color(0.9f, 0.35f, 0.2f);

    private void OnEnable()
    {
        dayCycle.OnDayStarted += HandleDayStarted;
        debt.OnChanged += HandleDebtChanged;
    }

    private void OnDisable()
    {
        dayCycle.OnDayStarted -= HandleDayStarted;
        debt.OnChanged -= HandleDebtChanged;
    }

    private void Start()
    {
        debtText.text = MoneyFormat.ToRupiah(debt.Remaining);
    }

    private void Update()
    {
        float t = dayCycle.DayProgress01;
        timeFill.localScale = new Vector3(t, 1f, 1f);
        timeFillImage.color = Color.Lerp(morningColor, magribColor, t);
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
