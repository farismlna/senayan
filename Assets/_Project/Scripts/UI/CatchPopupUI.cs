using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Popup singkat di atas layar untuk hasil memancing: dapat ikan, ikan lepas, jadi Umpan Hidup, senar putus, terlambat.
// Hanya MENDENGAR BiteSystem. Pesan baru langsung menggantikan pesan lama.
public class CatchPopupUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private BiteSystem bite;

    [Header("Tampilan")]
    [Tooltip("CanvasGroup popup, untuk memunculkan dan memudarkan popup")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Text messageText;
    [Tooltip("Lama popup tampil sebelum memudar (detik)")]
    [SerializeField] private float showTime = 2.2f;

    [Header("Warna")]
    [SerializeField] private Color goodColor = new Color(0.6f, 0.95f, 0.5f);
    [SerializeField] private Color liveBaitColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color badColor = new Color(1f, 0.5f, 0.4f);

    [Header("Teks (placeholder, boleh diganti tim)")]
    [Tooltip("{0} = nama ikan, {1} = berat (kg), {2} = harga")]
    [SerializeField] private string caughtFormat = "Dapat {0}! {1:0.0} kg  {2}";
    [Tooltip("{0} = nama sampah, {2} = harga")]
    [SerializeField] private string junkFormat = "Dapat sampah: {0}  {2}";
    [Tooltip("{0} = nama ikan yang lepas")]
    [SerializeField] private string liveBaitFormat = "{0} terluka, jadi UMPAN HIDUP! Ikan lebih besar datang...";
    [Tooltip("{0} = nama ikan yang lepas")]
    [SerializeField] private string escapedFormat = "{0} lepas.";
    [SerializeField] private string snappedText = "Senar putus! Set pancing berkurang.";
    [SerializeField] private string missedText = "Terlambat! Ikannya pergi.";

    private void OnEnable()
    {
        bite.OnFishCaught += HandleCaught;
        bite.OnLiveBait += HandleLiveBait;
        bite.OnFishEscaped += HandleEscaped;
        bite.OnLineSnapped += HandleSnapped;
        bite.OnFishMissed += HandleMissed;
    }

    private void OnDisable()
    {
        bite.OnFishCaught -= HandleCaught;
        bite.OnLiveBait -= HandleLiveBait;
        bite.OnFishEscaped -= HandleEscaped;
        bite.OnLineSnapped -= HandleSnapped;
        bite.OnFishMissed -= HandleMissed;
    }

    private void Start()
    {
        group.alpha = 0f;
    }

    private void HandleCaught(FishData fish, float weight)
    {
        string format = fish.isJunk ? junkFormat : caughtFormat;
        Show(string.Format(format, fish.fishName, weight, MoneyFormat.ToRupiah(fish.GetPrice(weight))), goodColor);
    }

    private void HandleLiveBait(FishData fish) => Show(string.Format(liveBaitFormat, fish.fishName), liveBaitColor);

    private void HandleEscaped(FishData fish) => Show(string.Format(escapedFormat, fish.fishName), badColor);

    private void HandleSnapped() => Show(snappedText, badColor);

    private void HandleMissed() => Show(missedText, badColor);

    private void Show(string message, Color color)
    {
        messageText.text = message;
        messageText.color = color;

        // Muncul membal, tahan sebentar, lalu memudar.
        transform.DOKill();
        group.DOKill();
        group.alpha = 1f;
        transform.localScale = Vector3.one * 0.8f;
        transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetLink(gameObject);
        group.DOFade(0f, 0.4f).SetDelay(showTime).SetLink(gameObject);
    }
}
