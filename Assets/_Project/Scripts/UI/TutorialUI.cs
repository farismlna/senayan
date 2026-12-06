using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Tampilan tutorial: CoachMark dinamis yang berpindah-pindah menunjuk elemen target + panah penunjuk,
// dengan freeze-frame + backdrop gelap saat dialog, dan mode ringkas tanpa backdrop gelap saat aksi.
// Semua animasi memakai SetUpdate(true) agar tetap mulus saat Time.timeScale = 0.
public class TutorialUI : MonoBehaviour
{
    public enum PointerSide { None, Right, Left, Bottom, Top }

    [System.Serializable]
    public class StepView
    {
        [Tooltip("Langkah tutorial yang memakai teks ini")]
        public Tutorial.Step step;
        [TextArea(2, 4)]
        [Tooltip("Teks langkah (placeholder, ditulis ulang oleh tim)")]
        public string text;
        [Tooltip("(Opsional) Bagian layar yang disorot bingkai. Kosong = tanpa sorotan")]
        public RectTransform highlightTarget;
        [Tooltip("Posisi kotak dialog (relatif terhadap tengah layar 1920x1080) agar berpindah menunjuk target")]
        public Vector2 panelPosition;
        [Tooltip("Arah panah penunjuk di pinggir kotak dialog")]
        public PointerSide pointerSide = PointerSide.None;
        [Tooltip("Sembunyikan panel di langkah ini (misal saat menunggu 1 detik pelampung disambar agar tidak spam)")]
        public bool hidePanel;
    }

    [Header("Sumber Data")]
    [SerializeField] private Tutorial tutorial;

    [Header("Panel")]
    [SerializeField] private CanvasGroup group;
    [Tooltip("(Opsional) Backdrop gelap semi-transparan di belakang dialog (hanya tampil saat freeze-frame)")]
    [SerializeField] private CanvasGroup dimOverlay;
    [Tooltip("(Opsional) Panah penunjuk di pinggir kotak dialog yang otomatis berputar ke arah target")]
    [SerializeField] private RectTransform pointerArrow;
    [SerializeField] private Text messageText;
    [Tooltip("Tombol Lanjut (opsional di langkah freeze-frame; pemain juga bisa langsung menekan tombol prompt)")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Button skipButton;
    [Tooltip("(Opsional) Penghitung langkah, misalnya \"Langkah 1/10\"")]
    [SerializeField] private Text stepCounterText;
    [Tooltip("{0} = langkah sekarang, {1} = jumlah langkah (placeholder, boleh diganti tim)")]
    [SerializeField] private string stepCounterFormat = "Langkah {0}/{1}";

    [Header("Sorotan")]
    [Tooltip("Bingkai berkedip. Harus satu Canvas dengan target. Pivot tengah")]
    [SerializeField] private RectTransform highlight;
    [Tooltip("Jarak tambahan di sekeliling target (px)")]
    [SerializeField] private float highlightPadding = 16f;

    [Header("Teks Tiap Langkah")]
    [SerializeField] private StepView[] steps;

    private RectTransform currentTarget;
    private RectTransform panelRect;

    private void Awake()
    {
        panelRect = (RectTransform)transform;
    }

    private void OnEnable()
    {
        tutorial.OnStepChanged += HandleStepChanged;
        nextButton.onClick.AddListener(tutorial.Next);
        skipButton.onClick.AddListener(tutorial.Skip);
    }

    private void OnDisable()
    {
        tutorial.OnStepChanged -= HandleStepChanged;
        nextButton.onClick.RemoveListener(tutorial.Next);
        skipButton.onClick.RemoveListener(tutorial.Skip);
    }

    private void Start()
    {
        SetVisible(false);
        SetDimVisible(false, instant: true);
        highlight.gameObject.SetActive(false);
        if (pointerArrow != null) pointerArrow.gameObject.SetActive(false);
        highlight.DOScale(1.06f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(highlight.gameObject);
    }

    private void LateUpdate()
    {
        if (currentTarget == null) return;
        bool show = currentTarget.gameObject.activeInHierarchy && IsTargetVisible(currentTarget);
        highlight.gameObject.SetActive(show);
        if (!show) return;

        Vector3 scale = currentTarget.lossyScale;
        Vector3 parentScale = ((RectTransform)highlight.parent).lossyScale;
        Rect r = currentTarget.rect;
        highlight.position = currentTarget.TransformPoint(r.center);
        highlight.sizeDelta = new Vector2(r.width * scale.x / parentScale.x, r.height * scale.y / parentScale.y)
                              + Vector2.one * highlightPadding * 2f;
    }

    private void HandleStepChanged(Tutorial.Step step)
    {
        StepView view = Find(step);

        if (step == Tutorial.Step.Done || (view != null && view.hidePanel))
        {
            currentTarget = null;
            highlight.gameObject.SetActive(false);
            SetDimVisible(false, instant: false);
            group.DOKill();
            group.DOFade(0f, 0.2f).SetUpdate(true).SetLink(gameObject).OnComplete(() => SetVisible(false));
            return;
        }

        messageText.text = view != null ? view.text : step.ToString();
        currentTarget = view != null ? view.highlightTarget : null;
        if (currentTarget == null) highlight.gameObject.SetActive(false);

        bool freezing = Tutorial.IsFreezing;
        bool showNext = freezing && tutorial.NeedsNextButton;
        nextButton.gameObject.SetActive(showNext);
        if (skipButton != null)
        {
            // Ratakan kanan tombol Lewati saat tombol Lanjut disembunyikan agar tidak mengambang di tengah!
            RectTransform skipRt = (RectTransform)skipButton.transform;
            Vector2 pos = skipRt.anchoredPosition;
            pos.x = showNext ? -160f : -16f;
            skipRt.anchoredPosition = pos;
        }
        SetDimVisible(freezing, instant: false);

        if (stepCounterText != null)
        {
            int idx = tutorial.DisplayStepIndex;
            bool inTour = idx > 0;
            stepCounterText.gameObject.SetActive(inTour);
            if (inTour) stepCounterText.text = string.Format(stepCounterFormat, idx, tutorial.DisplayStepTotal);
        }

        // Pindahkan kotak dialog secara halus ke dekat target langkah ini!
        Vector2 targetPos = view != null ? view.panelPosition : Vector2.zero;
        PointerSide side = view != null ? view.pointerSide : PointerSide.None;
        UpdatePointerArrow(side);

        bool wasHidden = group.alpha < 0.05f;
        SetVisible(true);
        group.DOKill();
        group.alpha = 1f;
        panelRect.DOKill();

        if (wasHidden)
        {
            panelRect.anchoredPosition = targetPos;
            panelRect.localScale = Vector3.one * 0.9f;
            panelRect.DOScale(1f, 0.22f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }
        else
        {
            panelRect.DOAnchorPos(targetPos, 0.26f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
            panelRect.DOPunchScale(Vector3.one * 0.05f, 0.22f, 4).SetUpdate(true).SetLink(gameObject);
        }
    }

    private void UpdatePointerArrow(PointerSide side)
    {
        if (pointerArrow == null) return;
        bool active = side != PointerSide.None;
        pointerArrow.gameObject.SetActive(active);
        if (!active) return;

        float halfW = panelRect.sizeDelta.x * 0.5f;
        float halfH = panelRect.sizeDelta.y * 0.5f;
        switch (side)
        {
            case PointerSide.Right:
                pointerArrow.anchoredPosition = new Vector2(halfW + 6f, 0f);
                pointerArrow.localRotation = Quaternion.Euler(0f, 0f, 45f);
                break;
            case PointerSide.Left:
                pointerArrow.anchoredPosition = new Vector2(-halfW - 6f, 0f);
                pointerArrow.localRotation = Quaternion.Euler(0f, 0f, 45f);
                break;
            case PointerSide.Bottom:
                pointerArrow.anchoredPosition = new Vector2(0f, -halfH - 6f);
                pointerArrow.localRotation = Quaternion.Euler(0f, 0f, 45f);
                break;
            case PointerSide.Top:
                pointerArrow.anchoredPosition = new Vector2(0f, halfH + 6f);
                pointerArrow.localRotation = Quaternion.Euler(0f, 0f, 45f);
                break;
        }
    }

    private void SetDimVisible(bool visible, bool instant)
    {
        if (dimOverlay == null) return;
        dimOverlay.DOKill();
        dimOverlay.interactable = visible;
        dimOverlay.blocksRaycasts = visible;
        if (instant)
        {
            dimOverlay.alpha = visible ? 1f : 0f;
            return;
        }
        dimOverlay.DOFade(visible ? 1f : 0f, 0.2f).SetUpdate(true).SetLink(dimOverlay.gameObject);
    }

    private StepView Find(Tutorial.Step step)
    {
        foreach (StepView view in steps)
            if (view.step == step) return view;
        return null;
    }

    private static bool IsTargetVisible(RectTransform target)
    {
        CanvasGroup cg = target.GetComponentInParent<CanvasGroup>();
        return cg == null || cg.alpha > 0.01f;
    }

    private void SetVisible(bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }
}
