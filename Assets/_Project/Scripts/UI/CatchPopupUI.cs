using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Reveal besar asimetris (khusus saat mendapat ikan, muncul tepat saat ikan masuk kapal, fadeout 1 komponen)
// + Alert kecil (toast ringkas untuk ikan lepas, senar putus, terlambat, sampah, umpan hidup).
// Hanya MENDENGAR BiteSystem.
public class CatchPopupUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private BiteSystem bite;

    [Header("Reveal Besar (Khusus Dapat Ikan)")]
    [Tooltip("CanvasGroup induk reveal besar — semua garis miring, panel, ikon, badge, dan teks memudar bersamaan")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Text messageText;
    [Tooltip("Gambar ikan yang baru didapat")]
    [SerializeField] private Image fishIcon;
    [Tooltip("Bingkai di sekeliling gambar ikan")]
    [SerializeField] private GameObject fishIconFrame;
    [Tooltip("Jeda sebelum reveal muncul agar pas saat ikan mendarat di perahu (CatchFeedback ~1.3 detik)")]
    [SerializeField] private float revealDelay = 1.3f;
    [Tooltip("Lama reveal besar tampil sebelum memudar bersamaan (detik)")]
    [SerializeField] private float showTime = 2.2f;

    [Header("Alert Kecil (Lepas / Putus / Terlambat / Sampah / Umpan Hidup)")]
    [SerializeField] private CanvasGroup smallAlertGroup;
    [SerializeField] private Text smallAlertText;
    [SerializeField] private float smallAlertTime = 2.0f;

    [Header("Warna")]
    [SerializeField] private Color goodColor = new Color(0.965f, 0.937f, 0.886f);
    [SerializeField] private Color liveBaitColor = new Color(0.965f, 0.788f, 0.431f);
    [SerializeField] private Color badColor = new Color(0.95f, 0.48f, 0.42f);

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

    private Sequence revealSeq;
    private Sequence alertSeq;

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
        group.interactable = false;
        group.blocksRaycasts = false;

        if (smallAlertGroup != null)
        {
            smallAlertGroup.alpha = 0f;
            smallAlertGroup.interactable = false;
            smallAlertGroup.blocksRaycasts = false;
        }
    }

    private void HandleCaught(FishData fish, float weight)
    {
        string price = MoneyFormat.ToRupiah(fish.GetPrice(weight));
        if (fish.isJunk)
        {
            // Sampah pakai alert kecil, bukan reveal besar
            ShowSmallAlert(string.Format(junkFormat, fish.fishName, weight, price), badColor);
            return;
        }

        // Ikan asli -> Reveal Besar tepat saat ikan masuk perahu!
        string msg = string.Format(caughtFormat, fish.fishName, weight, price);
        ShowBigReveal(msg, goodColor, fish.sprite);
    }

    private void HandleLiveBait(FishData fish) => ShowSmallAlert(string.Format(liveBaitFormat, fish.fishName), liveBaitColor);
    private void HandleEscaped(FishData fish) => ShowSmallAlert(string.Format(escapedFormat, fish.fishName), badColor);
    private void HandleSnapped() => ShowSmallAlert(snappedText, badColor);
    private void HandleMissed() => ShowSmallAlert(missedText, badColor);

    private void ShowBigReveal(string message, Color color, Sprite sprite)
    {
        revealSeq?.Kill();
        group.DOKill();
        transform.DOKill();

        group.alpha = 0f;

        revealSeq = DOTween.Sequence()
            .AppendInterval(Mathf.Max(0f, revealDelay))
            .AppendCallback(() =>
            {
                messageText.text = message;
                messageText.color = color;

                bool hasSprite = sprite != null;
                if (fishIcon != null)
                {
                    fishIcon.sprite = sprite;
                    fishIcon.enabled = hasSprite;
                }
                if (fishIconFrame != null) fishIconFrame.SetActive(hasSprite);

                transform.localScale = Vector3.one * 0.94f;
            })
            .Append(group.DOFade(1f, 0.22f).SetEase(Ease.OutQuad))
            .Join(transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack))
            .AppendInterval(showTime)
            // Satu komponen CanvasGroup memudar bersamaan — tidak ada garis yang tertinggal!
            .Append(group.DOFade(0f, 0.35f).SetEase(Ease.InQuad))
            .SetLink(gameObject);
    }

    private void ShowSmallAlert(string message, Color color)
    {
        if (smallAlertGroup == null || smallAlertText == null)
        {
            ShowBigReveal(message, color, null);
            return;
        }

        alertSeq?.Kill();
        smallAlertGroup.DOKill();
        Transform t = smallAlertGroup.transform;
        t.DOKill();

        smallAlertText.text = message;
        smallAlertText.color = color;
        smallAlertGroup.alpha = 0f;
        t.localScale = Vector3.one * 0.88f;

        alertSeq = DOTween.Sequence()
            .Append(smallAlertGroup.DOFade(1f, 0.16f))
            .Join(t.DOScale(1f, 0.2f).SetEase(Ease.OutBack))
            .AppendInterval(smallAlertTime)
            .Append(smallAlertGroup.DOFade(0f, 0.3f))
            .SetLink(smallAlertGroup.gameObject);
    }
}
