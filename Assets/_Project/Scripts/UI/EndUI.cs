using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Layar akhir: Lunas (menang) atau Gagal (uang kurang dari minimum).
// Saat gagal, pemain bisa "Ulangi hari ini" (uang, utang, dan upgrade kembali seperti awal hari).
public class EndUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private DayCycle dayCycle;

    [Header("Panel")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Text titleText;
    [SerializeField] private Button retryDayButton;
    [SerializeField] private Button restartButton;

    [Tooltip("(Opsional) Alasan gagal, misalnya uang kurang dari minimum setor")]
    [SerializeField] private Text reasonText;
    [Tooltip("(Opsional) Tombol lanjut ke level berikutnya. Hanya tampil saat lunas dan masih ada level")]
    [SerializeField] private Button nextLevelButton;

    [Header("Teks (placeholder, boleh diganti tim)")]
    [SerializeField] private string wonTitle = "LUNAS!";
    [Tooltip("Judul saat lunas tapi masih ada level berikutnya (judul pendek supaya muat)")]
    [SerializeField] private string levelClearTitle = "LUNAS!";
    [Tooltip("Keterangan di bawah judul saat lunas dan masih ada level berikutnya")]
    [SerializeField] private string levelClearReason = "Lanjut ke level berikutnya";
    [SerializeField] private string lostTitle = "GAGAL";
    [Tooltip("{0} = uang pemain, {1} = minimum setor hari ini")]
    [SerializeField] private string lostReasonFormat = "Uang {0}, minimum setor {1}";

    private void OnEnable()
    {
        dayCycle.OnWon += HandleWon;
        dayCycle.OnLost += HandleLost;
        retryDayButton.onClick.AddListener(dayCycle.RetryDay);
        restartButton.onClick.AddListener(dayCycle.RestartGame);
        if (nextLevelButton != null) nextLevelButton.onClick.AddListener(dayCycle.NextLevel);
    }

    private void OnDisable()
    {
        dayCycle.OnWon -= HandleWon;
        dayCycle.OnLost -= HandleLost;
        retryDayButton.onClick.RemoveListener(dayCycle.RetryDay);
        restartButton.onClick.RemoveListener(dayCycle.RestartGame);
        if (nextLevelButton != null) nextLevelButton.onClick.RemoveListener(dayCycle.NextLevel);
    }

    private void Update()
    {
        bool visible = dayCycle.Current == DayCycle.Phase.Won || dayCycle.Current == DayCycle.Phase.Lost;
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    private void HandleWon() => Show(dayCycle.HasNextLevel ? levelClearTitle : wonTitle, false);
    private void HandleLost() => Show(lostTitle, true);

    private void Show(string title, bool canRetry)
    {
        titleText.text = title;
        retryDayButton.gameObject.SetActive(canRetry);
        // Lunas di level yang bukan terakhir: tampilkan tombol Lanjut, sembunyikan "Main lagi".
        bool next = !canRetry && dayCycle.HasNextLevel;
        if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(next);
        restartButton.gameObject.SetActive(!next || nextLevelButton == null);
        if (reasonText != null)
        {
            // Saat gagal: jelaskan kenapa (uang setelah box es terjual masih kurang dari minimum).
            // Saat lunas dan masih ada level: beri tahu ada level berikutnya.
            reasonText.text = canRetry
                ? string.Format(lostReasonFormat, MoneyFormat.ToRupiah(dayCycle.Money), MoneyFormat.ToRupiah(dayCycle.Minimum))
                : next ? levelClearReason : "";
        }

        titleText.transform.DOKill(true);
        titleText.transform.localScale = Vector3.zero;
        titleText.transform.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetLink(titleText.gameObject);
    }
}
