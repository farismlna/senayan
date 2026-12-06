using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Sistem Cutscene bergaya Visual Novel / Motion-Comic yang ringan untuk WebGL:
// - 1 panel reusable untuk 4 cerita: Opening, Lunas Level 1, Lunas Level 2, dan Gagal Hari 3 (Lose to Win)
// - Latar belakang per slide: Pantai (reuse), Laut (reuse), FamilyDiningCG (1 ilustrasi meja makan), atau Gelap
// - Karakter kiri (Fisher) & kanan (Juragan) memakai rig part body in-game asli dengan sorotan pembicara
// - Animasi Ken Burns (slow zoom CG), typewriter teks, klik/Spasi lanjut, dan tombol Lewati.
public class CutsceneUI : MonoBehaviour
{
    public enum StoryId { Opening, Level1Clear, Level2Won, Lost }
    public enum BgType { Pantai, Laut, FamilyDiningCG, Dark }
    public enum FisherPoseType { None, Default, Sedih, Senang, Marah, TaruhIkan }
    public enum JuraganPoseType { None, Default, Senang }
    public enum SpeakerSide { Narrator, LeftFisher, RightJuragan }

    [Serializable]
    public class Slide
    {
        public BgType background = BgType.Pantai;
        [Tooltip("(Opsional) Ilustrasi khusus slide ini. Kosong = pakai Family Dining CG utama saat background = FamilyDiningCG")]
        public Sprite customSprite;
        [Tooltip("Nuansa warna latar (misal hangat senja untuk Gagal, cerah keemasan untuk Menang)")]
        public Color bgTint = Color.white;
        public FisherPoseType fisherPose = FisherPoseType.None;
        public JuraganPoseType juraganPose = JuraganPoseType.None;
        public SpeakerSide speakerSide = SpeakerSide.Narrator;
        public string speakerName = "Narator";
        [TextArea(2, 5)]
        public string dialogue = "[Naskah Tim]";
    }

    [Header("Panel & Kontrol")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Button advanceButton;
    [SerializeField] private Button skipButton;
    [SerializeField] private GameObject speakerBadge;
    [SerializeField] private Text speakerNameText;
    [SerializeField] private Text dialogueText;
    [SerializeField] private Text promptText;
    [SerializeField] private Text counterText;

    [Header("Latar Belakang")]
    [SerializeField] private GameObject pantaiBgGroup;
    [SerializeField] private GameObject lautBgGroup;
    [SerializeField] private Image darkBgImage;
    [SerializeField] private Image customCgImage;
    [Tooltip("Placeholder teks yang tampil otomatis hanya jika Family Dining CG belum diisi")]
    [SerializeField] private GameObject cgPlaceholderBadge;
    [Tooltip("1 ilustrasi utama Meja Makan Keluarga (otomatis dipakai di semua slide FamilyDiningCG)")]
    [SerializeField] private Sprite familyDiningCg;

    [Header("Karakter In-Game (Kiri = Nelayan, Kanan = Juragan)")]
    [SerializeField] private RectTransform fisherRoot;
    [SerializeField] private GameObject fisherDefault;
    [SerializeField] private GameObject fisherSedih;
    [SerializeField] private GameObject fisherSenang;
    [SerializeField] private GameObject fisherMarah;
    [SerializeField] private GameObject fisherTaruhIkan;

    [SerializeField] private RectTransform juraganRoot;
    [SerializeField] private GameObject juraganDefault;
    [SerializeField] private GameObject juraganSenang;

    [Header("Pengaturan Animasi")]
    [SerializeField] private float charsPerSecond = 48f;
    [SerializeField] private float fadeDuration = 0.35f;

    [Header("Naskah 4 Cutscene (Isi / Edit oleh Tim)")]
    [SerializeField] private Slide[] openingSlides;
    [SerializeField] private Slide[] level1ClearSlides;
    [SerializeField] private Slide[] level2WonSlides;
    [SerializeField] private Slide[] lostSlides;

    public static bool IsPlaying { get; private set; }

    private Slide[] activeSlides;
    private int slideIndex;
    private Action onCompleteCallback;
    private string fullDialogue = "";
    private float revealedChars;
    private bool isTyping;
    private bool transitioning;
    private Vector3 fisherBaseScale = Vector3.one;
    private Vector3 juraganBaseScale = Vector3.one;

    private static readonly Color DimTint = new Color(0.58f, 0.58f, 0.65f, 1f);

    private void Awake()
    {
        IsPlaying = false;
        if (fisherRoot != null) fisherBaseScale = fisherRoot.localScale;
        if (juraganRoot != null) juraganBaseScale = juraganRoot.localScale;
    }

    private void OnDestroy()
    {
        IsPlaying = false;
    }

    private void OnEnable()
    {
        if (advanceButton != null) advanceButton.onClick.AddListener(HandleAdvance);
        if (skipButton != null) skipButton.onClick.AddListener(Skip);
    }

    private void OnDisable()
    {
        if (advanceButton != null) advanceButton.onClick.RemoveListener(HandleAdvance);
        if (skipButton != null) skipButton.onClick.RemoveListener(Skip);
        IsPlaying = false;
    }

    private void Start()
    {
        SetVisible(false);
    }

    private void Update()
    {
        if (!IsPlaying || transitioning || PauseMenu.IsPaused) return;

        if (isTyping)
        {
            revealedChars += charsPerSecond * Time.unscaledDeltaTime;
            int count = Mathf.Clamp(Mathf.FloorToInt(revealedChars), 0, fullDialogue.Length);
            if (dialogueText != null) dialogueText.text = fullDialogue.Substring(0, count);
            if (count >= fullDialogue.Length)
            {
                isTyping = false;
                if (promptText != null) promptText.text = "Klik / Spasi untuk lanjut ▶";
            }
        }

        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
        {
            HandleAdvance();
        }
    }

    public void Play(StoryId id, Action onFinished)
    {
        Slide[] slides = GetSlides(id);
        if (slides == null || slides.Length == 0)
        {
            onFinished?.Invoke();
            return;
        }

        activeSlides = slides;
        slideIndex = 0;
        onCompleteCallback = onFinished;
        IsPlaying = true;
        transitioning = true;

        ShowSlide(0);

        group.DOKill();
        group.alpha = 0f;
        group.interactable = true;
        group.blocksRaycasts = true;
        group.DOFade(1f, fadeDuration).SetUpdate(true).SetLink(gameObject).OnComplete(() =>
        {
            transitioning = false;
        });
    }

    private Slide[] GetSlides(StoryId id) => id switch
    {
        StoryId.Opening     => openingSlides,
        StoryId.Level1Clear => level1ClearSlides,
        StoryId.Level2Won   => level2WonSlides,
        StoryId.Lost        => lostSlides,
        _                   => null
    };

    private void HandleAdvance()
    {
        if (!IsPlaying || transitioning || PauseMenu.IsPaused) return;

        if (isTyping)
        {
            isTyping = false;
            revealedChars = fullDialogue.Length;
            if (dialogueText != null) dialogueText.text = fullDialogue;
            if (promptText != null) promptText.text = "Klik / Spasi untuk lanjut ▶";
            return;
        }

        slideIndex++;
        if (activeSlides == null || slideIndex >= activeSlides.Length)
        {
            Finish();
            return;
        }

        ShowSlide(slideIndex);
    }

    public void Skip()
    {
        if (!IsPlaying || transitioning) return;
        Finish();
    }

    private void Finish()
    {
        transitioning = true;
        StopCharacterTweens();

        group.DOKill();
        group.DOFade(0f, fadeDuration).SetUpdate(true).SetLink(gameObject).OnComplete(() =>
        {
            SetVisible(false);
            IsPlaying = false;
            transitioning = false;
            Action cb = onCompleteCallback;
            onCompleteCallback = null;
            cb?.Invoke();
        });
    }

    private void ShowSlide(int index)
    {
        Slide s = activeSlides[index];

        // 1. Latar belakang + Ken Burns slow zoom untuk CG Meja Makan
        if (pantaiBgGroup != null) pantaiBgGroup.SetActive(s.background == BgType.Pantai);
        if (lautBgGroup != null) lautBgGroup.SetActive(s.background == BgType.Laut);

        bool isCg = s.background == BgType.FamilyDiningCG;
        Sprite cgSprite = s.customSprite != null ? s.customSprite : familyDiningCg;
        if (customCgImage != null)
        {
            customCgImage.gameObject.SetActive(isCg && cgSprite != null);
            if (isCg && cgSprite != null)
            {
                customCgImage.sprite = cgSprite;
                customCgImage.color = s.bgTint;
                RectTransform cgRt = customCgImage.rectTransform;
                cgRt.DOKill();
                cgRt.localScale = Vector3.one;
                cgRt.DOScale(1.07f, 9f).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(customCgImage.gameObject);
            }
        }
        if (cgPlaceholderBadge != null)
        {
            cgPlaceholderBadge.SetActive(isCg && cgSprite == null);
        }
        if (darkBgImage != null)
        {
            // Untuk latar Dark atau CG yang belum diisi gambarnya, tampilkan latar hangat gelap
            Color baseDark = isCg ? new Color(0.18f, 0.13f, 0.11f, 1f) : new Color(0.08f, 0.12f, 0.2f, 1f);
            darkBgImage.color = s.background == BgType.Dark ? baseDark * s.bgTint : baseDark;
        }

        // 2. Karakter Kiri (Fisher) & Kanan (Juragan)
        ApplyFisher(s.fisherPose, s.speakerSide);
        ApplyJuragan(s.juraganPose, s.speakerSide);

        // 3. Nama pembicara, counter, dan teks dialog typewriter
        bool hasSpeaker = !string.IsNullOrWhiteSpace(s.speakerName);
        if (speakerBadge != null) speakerBadge.SetActive(hasSpeaker);
        if (speakerNameText != null) speakerNameText.text = hasSpeaker ? s.speakerName.ToUpperInvariant() : "";

        if (counterText != null) counterText.text = $"{index + 1} / {activeSlides.Length}";

        fullDialogue = s.dialogue ?? "";
        revealedChars = 0f;
        isTyping = fullDialogue.Length > 0;
        if (dialogueText != null) dialogueText.text = "";
        if (promptText != null) promptText.text = isTyping ? "Klik / Spasi..." : "Klik / Spasi untuk lanjut ▶";
    }

    private void ApplyFisher(FisherPoseType pose, SpeakerSide speaker)
    {
        if (fisherRoot == null) return;
        bool visible = pose != FisherPoseType.None;
        fisherRoot.gameObject.SetActive(visible);
        if (!visible) return;

        if (fisherDefault != null)   fisherDefault.SetActive(pose == FisherPoseType.Default);
        if (fisherSedih != null)     fisherSedih.SetActive(pose == FisherPoseType.Sedih);
        if (fisherSenang != null)    fisherSenang.SetActive(pose == FisherPoseType.Senang);
        if (fisherMarah != null)     fisherMarah.SetActive(pose == FisherPoseType.Marah);
        if (fisherTaruhIkan != null) fisherTaruhIkan.SetActive(pose == FisherPoseType.TaruhIkan);

        bool speaking = speaker == SpeakerSide.LeftFisher;
        bool dim = speaker == SpeakerSide.RightJuragan;
        TintCharacter(fisherRoot, dim ? DimTint : Color.white);

        fisherRoot.DOKill();
        float mult = speaking ? 1.04f : 0.98f;
        fisherRoot.localScale = new Vector3(fisherBaseScale.x * mult, fisherBaseScale.y * mult, 1f);
        if (speaking)
        {
            fisherRoot.DOPunchScale(Vector3.one * 0.03f, 0.25f, 4).SetUpdate(true).SetLink(fisherRoot.gameObject);
        }
    }

    private void ApplyJuragan(JuraganPoseType pose, SpeakerSide speaker)
    {
        if (juraganRoot == null) return;
        bool visible = pose != JuraganPoseType.None;
        juraganRoot.gameObject.SetActive(visible);
        if (!visible) return;

        if (juraganDefault != null) juraganDefault.SetActive(pose == JuraganPoseType.Default);
        if (juraganSenang != null)  juraganSenang.SetActive(pose == JuraganPoseType.Senang);

        bool speaking = speaker == SpeakerSide.RightJuragan;
        bool dim = speaker == SpeakerSide.LeftFisher;
        TintCharacter(juraganRoot, dim ? DimTint : Color.white);

        juraganRoot.DOKill();
        float mult = speaking ? 1.04f : 0.98f;
        juraganRoot.localScale = new Vector3(juraganBaseScale.x * mult, juraganBaseScale.y * mult, 1f);
        if (speaking)
        {
            juraganRoot.DOPunchScale(Vector3.one * 0.03f, 0.25f, 4).SetUpdate(true).SetLink(juraganRoot.gameObject);
        }
    }

    private static void TintCharacter(Transform root, Color tint)
    {
        Image[] imgs = root.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < imgs.Length; i++)
            imgs[i].color = tint;
    }

    private void StopCharacterTweens()
    {
        if (fisherRoot != null) fisherRoot.DOKill();
        if (juraganRoot != null) juraganRoot.DOKill();
        if (customCgImage != null) customCgImage.rectTransform.DOKill();
    }

    private void SetVisible(bool visible)
    {
        if (group == null) return;
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }
}
