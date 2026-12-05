using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Nota akhir hari: muncul saat magrib (atau saat gagal), SEBELUM layar Setoran / Gagal.
// Isinya daftar ikan terjual hari ini per jenis, total uang, dan alasan hari berakhir.
// Taruh panel ini DI ATAS SetoranPanel dan EndPanel di Hierarchy, supaya menutupi keduanya sampai "Lanjut" diklik.
// Hanya MEMBACA DayReport dan DayCycle.
public class NotaUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private DayCycle dayCycle;
    [SerializeField] private DayReport report;

    [Header("Panel")]
    [SerializeField] private CanvasGroup group;
    [Tooltip("Tombol Lanjut: menutup nota, lalu layar Setoran / Gagal terlihat")]
    [SerializeField] private Button continueButton;

    [Header("Teks")]
    [Tooltip("Kolom kiri: nama ikan + jumlah, satu baris per jenis")]
    [SerializeField] private Text itemsText;
    [Tooltip("Kolom kanan: harga tiap baris (rata kanan)")]
    [SerializeField] private Text pricesText;
    [SerializeField] private Text totalText;
    [Tooltip("(Opsional) Judul nota, misal \"Hari 1\"")]
    [SerializeField] private Text titleText;
    [Tooltip("(Opsional) Alasan hari berakhir")]
    [SerializeField] private Text reasonText;
    [Tooltip("(Opsional) Ringkasan: ikan didapat dan lepas")]
    [SerializeField] private Text statsText;

    [Header("Label (placeholder, boleh diganti tim)")]
    [SerializeField] private string titleFormat = "Hari {0}";
    [SerializeField] private string reasonTimeUp = "Waktu habis";
    [SerializeField] private string reasonTackle = "Set pancing habis";
    [SerializeField] private string emptyLabel = "Tidak ada tangkapan";
    [Tooltip("{0} = ikan didapat, {1} = ikan lepas")]
    [SerializeField] private string statsFormat = "Didapat {0} ikan, lepas {1}";
    [Tooltip("{0} = nama ikan, {1} = jumlah")]
    [SerializeField] private string lineFormat = "{0} x{1}";

    private bool shownToday;

    private void OnEnable()
    {
        dayCycle.OnDayStarted += HandleDayStarted;
        dayCycle.OnMagrib += Show;
        dayCycle.OnLost += Show;
        continueButton.onClick.AddListener(Hide);
    }

    private void OnDisable()
    {
        dayCycle.OnDayStarted -= HandleDayStarted;
        dayCycle.OnMagrib -= Show;
        dayCycle.OnLost -= Show;
        continueButton.onClick.RemoveListener(Hide);
    }

    private void Start()
    {
        SetVisible(false);
    }

    private void HandleDayStarted(int day)
    {
        shownToday = false;
        SetVisible(false);
    }

    private void Show()
    {
        if (shownToday) return; // nota hanya sekali per hari
        shownToday = true;

        List<DayReport.Line> lines = report.GetLines();
        var items = new StringBuilder();
        var prices = new StringBuilder();
        if (lines.Count == 0)
        {
            items.Append(emptyLabel);
        }
        foreach (DayReport.Line line in lines)
        {
            items.AppendLine(string.Format(lineFormat, line.fish.fishName, line.count));
            prices.AppendLine(MoneyFormat.ToRupiah(line.total));
        }
        itemsText.text = items.ToString();
        pricesText.text = prices.ToString();
        totalText.text = MoneyFormat.ToRupiah(report.TotalEarned);

        if (titleText != null) titleText.text = string.Format(titleFormat, dayCycle.Day);
        if (reasonText != null) reasonText.text = dayCycle.EndedByTackle ? reasonTackle : reasonTimeUp;
        if (statsText != null) statsText.text = string.Format(statsFormat, report.FishCaught, report.FishLost);

        // Nota masuk dari bawah sambil sedikit miring, seperti kertas disodorkan.
        SetVisible(true);
        transform.DOKill(true);
        transform.localScale = Vector3.one * 0.9f;
        transform.localRotation = Quaternion.Euler(0f, 0f, -4f);
        transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetLink(gameObject);
        transform.DOLocalRotate(Vector3.zero, 0.3f).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    private void Hide()
    {
        group.DOKill();
        group.DOFade(0f, 0.2f).SetLink(gameObject).OnComplete(() => SetVisible(false));
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    private void SetVisible(bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }
}
