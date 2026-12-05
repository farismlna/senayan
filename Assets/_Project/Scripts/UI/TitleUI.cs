using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Layar judul "Klik untuk mulai". Klik ini juga dibutuhkan supaya audio di WebGL bisa jalan
// (browser baru mengizinkan suara setelah pemain berinteraksi).
public class TitleUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private DayCycle dayCycle;

    [Header("Panel")]
    [SerializeField] private CanvasGroup group;
    [Tooltip("Tombol selebar layar: klik di mana saja untuk mulai")]
    [SerializeField] private Button startButton;
    [SerializeField] private Text titleText;
    [Tooltip("Teks \"Klik untuk mulai\" yang berkedip pelan")]
    [SerializeField] private Text hintText;

    private void OnEnable()
    {
        startButton.onClick.AddListener(HandleClick);
    }

    private void OnDisable()
    {
        startButton.onClick.RemoveListener(HandleClick);
    }

    private void Start()
    {
        if (!dayCycle.ShowsTitle)
        {
            Hide();
            return;
        }

        // Judul membal masuk, teks petunjuk berkedip pelan.
        titleText.transform.localScale = Vector3.zero;
        titleText.transform.DOScale(1f, 0.6f).SetEase(Ease.OutBack).SetLink(titleText.gameObject);
        hintText.DOFade(0.3f, 0.8f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(hintText.gameObject);
    }

    private void HandleClick()
    {
        startButton.interactable = false;
        WebFocus.FocusCanvas(); // supaya Spasi langsung berfungsi tanpa klik lagi
        dayCycle.StartGame();
        group.DOFade(0f, 0.4f).SetLink(gameObject).OnComplete(Hide);
    }

    private void Hide()
    {
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        hintText.DOKill();
    }
}
