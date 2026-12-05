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

    [Header("Teks (placeholder, boleh diganti tim)")]
    [SerializeField] private string wonTitle = "LUNAS!";
    [SerializeField] private string lostTitle = "GAGAL";
    [Tooltip("{0} = uang pemain, {1} = minimum setor hari ini")]
    [SerializeField] private string lostReasonFormat = "Uang {0}, minimum setor {1}";

    private void OnEnable()
    {
        dayCycle.OnWon += HandleWon;
        dayCycle.OnLost += HandleLost;
        retryDayButton.onClick.AddListener(dayCycle.RetryDay);
        restartButton.onClick.AddListener(dayCycle.RestartGame);
    }

    private void OnDisable()
    {
        dayCycle.OnWon -= HandleWon;
        dayCycle.OnLost -= HandleLost;
        retryDayButton.onClick.RemoveListener(dayCycle.RetryDay);
        restartButton.onClick.RemoveListener(dayCycle.RestartGame);
    }

    private void Update()
    {
        bool visible = dayCycle.Current == DayCycle.Phase.Won || dayCycle.Current == DayCycle.Phase.Lost;
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    private void HandleWon() => Show(wonTitle, false);
    private void HandleLost() => Show(lostTitle, true);

    private void Show(string title, bool canRetry)
    {
        titleText.text = title;
        retryDayButton.gameObject.SetActive(canRetry);
        if (reasonText != null)
        {
            // Saat gagal: jelaskan kenapa (uang setelah box es terjual masih kurang dari minimum).
            reasonText.text = canRetry
                ? string.Format(lostReasonFormat, MoneyFormat.ToRupiah(dayCycle.Money), MoneyFormat.ToRupiah(dayCycle.Minimum))
                : "";
        }

        titleText.transform.DOKill(true);
        titleText.transform.localScale = Vector3.zero;
        titleText.transform.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetLink(titleText.gameObject);
    }
}
