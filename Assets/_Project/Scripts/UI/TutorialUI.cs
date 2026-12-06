using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Tampilan tutorial: panel teks + tombol Lanjut/Lewati + bingkai berkedip yang menyorot bagian layar.
// Hanya MENDENGAR Tutorial dan memanggil Next()/Skip() saat tombol diklik.
public class TutorialUI : MonoBehaviour
{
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
    }

    [Header("Sumber Data")]
    [SerializeField] private Tutorial tutorial;

    [Header("Panel")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Text messageText;
    [Tooltip("Tombol Lanjut, hanya muncul di langkah info")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Button skipButton;
    [Tooltip("(Opsional) Penghitung langkah, misalnya \"Langkah 1/9\"")]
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
        highlight.gameObject.SetActive(false);
        // Bingkai berdenyut pelan terus-menerus (hanya terlihat saat aktif).
        highlight.DOScale(1.06f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(highlight.gameObject);
    }

    private void LateUpdate()
    {
        // Bingkai mengikuti target setiap frame (target bisa bergerak atau baru muncul).
        if (currentTarget == null) return;
        bool show = currentTarget.gameObject.activeInHierarchy && IsTargetVisible(currentTarget);
        highlight.gameObject.SetActive(show);
        if (!show) return;

        Vector3 scale = currentTarget.lossyScale;
        Vector3 parentScale = ((RectTransform)highlight.parent).lossyScale;
        Rect r = currentTarget.rect;
        // Pusat target di dunia, lalu ukuran target dikonversi ke skala parent bingkai.
        highlight.position = currentTarget.TransformPoint(r.center);
        highlight.sizeDelta = new Vector2(r.width * scale.x / parentScale.x, r.height * scale.y / parentScale.y)
                              + Vector2.one * highlightPadding * 2f;
    }

    private void HandleStepChanged(Tutorial.Step step)
    {
        if (step == Tutorial.Step.Done)
        {
            currentTarget = null;
            highlight.gameObject.SetActive(false);
            group.DOFade(0f, 0.3f).SetLink(gameObject).OnComplete(() => SetVisible(false));
            return;
        }

        StepView view = Find(step);
        messageText.text = view != null ? view.text : step.ToString();
        currentTarget = view != null ? view.highlightTarget : null;
        if (currentTarget == null) highlight.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(tutorial.NeedsNextButton);
        // Urutan enum Step = urutan langkah; Done adalah sesudah langkah terakhir.
        if (stepCounterText != null)
        {
            // Petunjuk di luar tour (sesudah Done) tidak memakai penghitung langkah.
            bool inTour = step < Tutorial.Step.Done;
            stepCounterText.gameObject.SetActive(inTour);
            if (inTour) stepCounterText.text = string.Format(stepCounterFormat, (int)step + 1, (int)Tutorial.Step.Done);
        }

        // Panel membal tiap ganti langkah supaya pemain sadar ada instruksi baru.
        SetVisible(true);
        group.DOKill();
        group.alpha = 1f;
        transform.DOKill();
        transform.localScale = Vector3.one * 0.9f;
        transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    private StepView Find(Tutorial.Step step)
    {
        foreach (StepView view in steps)
            if (view.step == step) return view;
        return null;
    }

    // Panel lain (minigame, panel kedalaman) disembunyikan lewat CanvasGroup alpha 0, jadi cek juga itu.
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
