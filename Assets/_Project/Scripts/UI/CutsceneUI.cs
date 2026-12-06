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
    [Tooltip("Tirai hitam penuh untuk jeda transisi fade-out ke hitam saat masuk/keluar adegan Meja Makan di rumah")]
    [SerializeField] private CanvasGroup transitionCurtain;
    [SerializeField] private Button advanceButton;
    [SerializeField] private Button skipButton;
    [SerializeField] private GameObject dialogueBox;
    [SerializeField] private GameObject speakerBadge;
    [SerializeField] private Text speakerNameText;
    [SerializeField] private Text dialogueText;
    [SerializeField] private Text promptText;
    [SerializeField] private Text counterText;
    [Tooltip("Mode Narator layar hitam penuh dengan teks besar di tengah (otomatis aktif saat background = Dark)")]
    [SerializeField] private GameObject narratorCenterGroup;
    [SerializeField] private Text narratorCenterText;
    [SerializeField] private Text narratorPromptText;

    [Header("Latar Belakang")]
    [SerializeField] private GameObject pantaiBgGroup;
    [SerializeField] private GameObject lautBgGroup;
    [SerializeField] private Image darkBgImage;
    [Tooltip("Latar Scroll horizontal (Scroll.png diputar 90°) di belakang ilustrasi Meja Makan")]
    [SerializeField] private Image scrollBackdropImage;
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
    private bool wasShowingCg;
    private BgType lastBackground;
    private bool hasShownFirstSlide;
    private bool isNarratorMode;
    private Sequence transitionSeq;

    private static readonly Color DimTint = new Color(0.58f, 0.58f, 0.65f, 1f);

    private void Awake()
    {
        IsPlaying = false;
        if (fisherRoot != null) fisherBaseScale = fisherRoot.localScale;
        if (juraganRoot != null) juraganBaseScale = juraganRoot.localScale;
        // Pastikan area klik penuh AdvanceButton selalu menerima klik mouse!
        if (advanceButton != null && advanceButton.targetGraphic != null)
            advanceButton.targetGraphic.raycastTarget = true;

        // Pastikan font dialog & narator besar dan sangat mudah dibaca (termasuk di jendela WebGL kecil!)
        if (dialogueBox != null)
        {
            RectTransform dRt = (RectTransform)dialogueBox.transform;
            dRt.anchoredPosition = new Vector2(0f, 36f);
            dRt.sizeDelta = new Vector2(1660f, 292f);
        }
        if (dialogueText != null)
        {
            dialogueText.fontSize = 40;
            dialogueText.lineSpacing = 1.12f;
            dialogueText.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform tRt = dialogueText.rectTransform;
            tRt.offsetMin = new Vector2(40f, 48f);
            tRt.offsetMax = new Vector2(-40f, -46f);
        }
        if (speakerNameText != null) speakerNameText.fontSize = 28;
        if (promptText != null) promptText.fontSize = 25;
        if (counterText != null) counterText.fontSize = 24;
        if (narratorCenterText != null)
        {
            narratorCenterText.fontSize = 44;
            narratorCenterText.lineSpacing = 1.28f;
            narratorCenterText.verticalOverflow = VerticalWrapMode.Overflow;
        }
        if (narratorPromptText != null) narratorPromptText.fontSize = 26;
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
            Text activeText = isNarratorMode && narratorCenterText != null ? narratorCenterText : dialogueText;
            Text activePrompt = isNarratorMode && narratorPromptText != null ? narratorPromptText : promptText;
            if (activeText != null) activeText.text = fullDialogue.Substring(0, count);
            if (count >= fullDialogue.Length)
            {
                isTyping = false;
                if (activePrompt != null) activePrompt.text = "Klik / Spasi untuk lanjut ▶";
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
        wasShowingCg = false;
        hasShownFirstSlide = false;
        onCompleteCallback = onFinished;
        IsPlaying = true;
        transitioning = true;
        // Jangan timpa SFX gagal dengan musik pada Cutscene Gagal (Lost)!
        if (id != StoryId.Lost) GameAudio.PlayStoryMusic();

        if (transitionCurtain != null)
        {
            transitionCurtain.DOKill();
            transitionCurtain.alpha = 0f;
            transitionCurtain.blocksRaycasts = false;
        }

        ApplySlideVisuals(0);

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
            Text activeText = isNarratorMode && narratorCenterText != null ? narratorCenterText : dialogueText;
            Text activePrompt = isNarratorMode && narratorPromptText != null ? narratorPromptText : promptText;
            if (activeText != null) activeText.text = fullDialogue;
            if (activePrompt != null) activePrompt.text = "Klik / Spasi untuk lanjut ▶";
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
        transitionSeq?.Kill();
        if (transitionCurtain != null)
        {
            transitionCurtain.DOKill();
            transitionCurtain.alpha = 0f;
            transitionCurtain.blocksRaycasts = false;
        }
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
        Slide next = activeSlides[index];
        // Setiap transisi pindah ke/dari Meja Makan di rumah ATAU pindah ke/dari Layar Hitam Narator:
        // fade out ke hitam -> jeda sinematik 0.55 detik -> tampilkan adegan baru!
        bool bgChanged = hasShownFirstSlide && next.background != lastBackground;
        bool involvesFadeScene = next.background == BgType.FamilyDiningCG || lastBackground == BgType.FamilyDiningCG
                                 || next.background == BgType.Dark || lastBackground == BgType.Dark;
        bool needsFadeToBlack = bgChanged && involvesFadeScene && transitionCurtain != null;

        if (!needsFadeToBlack)
        {
            ApplySlideVisuals(index);
            return;
        }

        transitioning = true;
        isTyping = false;
        transitionSeq?.Kill();
        transitionCurtain.DOKill();
        transitionCurtain.blocksRaycasts = true;

        transitionSeq = DOTween.Sequence()
            .Append(transitionCurtain.DOFade(1f, 0.38f).SetEase(Ease.InQuad))
            .AppendInterval(0.55f)
            .AppendCallback(() => ApplySlideVisuals(index))
            .Append(transitionCurtain.DOFade(0f, 0.42f).SetEase(Ease.OutQuad))
            .OnComplete(() =>
            {
                transitionCurtain.blocksRaycasts = false;
                transitioning = false;
            })
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    private void ApplySlideVisuals(int index)
    {
        hasShownFirstSlide = true;
        Slide s = activeSlides[index];

        // 1. Latar belakang + Ken Burns slow zoom untuk CG Meja Makan
        if (pantaiBgGroup != null) pantaiBgGroup.SetActive(s.background == BgType.Pantai);
        if (lautBgGroup != null) lautBgGroup.SetActive(s.background == BgType.Laut);

        bool isCg = s.background == BgType.FamilyDiningCG;
        Sprite cgSprite = s.customSprite != null ? s.customSprite : familyDiningCg;

        // Latar Scroll horizontal di belakang ilustrasi Meja Makan (terbuka halus saat pertama masuk scene CG!)
        if (scrollBackdropImage != null)
        {
            scrollBackdropImage.gameObject.SetActive(isCg);
            if (isCg)
            {
                scrollBackdropImage.color = s.bgTint;
                if (!wasShowingCg)
                {
                    RectTransform sRt = scrollBackdropImage.rectTransform;
                    sRt.DOKill();
                    sRt.localScale = new Vector3(1f, 0.25f, 1f); // karena rotasi 90°, scale Y = melebar horizontal!
                    sRt.DOScaleY(1f, 0.45f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(scrollBackdropImage.gameObject);
                }
            }
        }

        if (customCgImage != null)
        {
            customCgImage.gameObject.SetActive(isCg && cgSprite != null);
            if (isCg && cgSprite != null)
            {
                customCgImage.sprite = cgSprite;
                customCgImage.color = s.bgTint;
                if (!wasShowingCg)
                {
                    RectTransform cgRt = customCgImage.rectTransform;
                    cgRt.DOKill();
                    cgRt.localScale = Vector3.one * 0.96f;
                    cgRt.DOScale(1.04f, 10f).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(customCgImage.gameObject);
                }
            }
        }
        wasShowingCg = isCg;
        lastBackground = s.background;
        isNarratorMode = s.background == BgType.Dark && narratorCenterGroup != null;

        if (cgPlaceholderBadge != null)
        {
            cgPlaceholderBadge.SetActive(isCg && cgSprite == null);
        }
        if (darkBgImage != null)
        {
            // Layar Narator = hitam murni; CG = cokelat hangat gelap; lainnya = navy gelap
            darkBgImage.color = isNarratorMode
                ? Color.black
                : (isCg ? new Color(0.18f, 0.13f, 0.11f, 1f) : new Color(0.08f, 0.12f, 0.2f, 1f));
        }

        // 2. Karakter Kiri (Fisher) & Kanan (Juragan)
        ApplyFisher(isNarratorMode ? FisherPoseType.None : s.fisherPose, s.speakerSide);
        ApplyJuragan(isNarratorMode ? JuraganPoseType.None : s.juraganPose, s.speakerSide);

        // 3. Pisahkan tampilan Mode Narator (teks besar tengah layar hitam) vs Mode Dialog Box bawah
        if (dialogueBox != null) dialogueBox.SetActive(!isNarratorMode);
        if (narratorCenterGroup != null) narratorCenterGroup.SetActive(isNarratorMode);

        bool hasSpeaker = !string.IsNullOrWhiteSpace(s.speakerName);
        if (speakerBadge != null) speakerBadge.SetActive(!isNarratorMode && hasSpeaker);
        if (speakerNameText != null) speakerNameText.text = hasSpeaker ? s.speakerName.ToUpperInvariant() : "";

        if (counterText != null) counterText.text = $"{index + 1} / {activeSlides.Length}";

        fullDialogue = s.dialogue ?? "";
        revealedChars = 0f;
        isTyping = fullDialogue.Length > 0;

        Text activeText = isNarratorMode && narratorCenterText != null ? narratorCenterText : dialogueText;
        Text activePrompt = isNarratorMode && narratorPromptText != null ? narratorPromptText : promptText;
        if (activeText != null) activeText.text = "";
        if (activePrompt != null) activePrompt.text = isTyping ? "Klik / Spasi..." : "Klik / Spasi untuk lanjut ▶";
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
        if (scrollBackdropImage != null) scrollBackdropImage.rectTransform.DOKill();
        wasShowingCg = false;
    }

    private void SetVisible(bool visible)
    {
        if (group == null) return;
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }
}
