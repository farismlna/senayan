using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Layar Credit Scene setelah Ending Lunas Level 2:
// Menggulung naik secara halus (tahan klik/Spasi untuk mempercepat, tombol Lewati untuk langsung ke Menu Utama).
public class CreditsUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform scrollContent;
    [SerializeField] private Text creditsText;
    [SerializeField] private Button skipButton;

    [Header("Pengaturan")]
    [Tooltip("Kecepatan gulung teks (px per detik)")]
    [SerializeField] private float scrollSpeed = 68f;
    [Tooltip("Pengali kecepatan saat pemain menahan Spasi atau klik mouse")]
    [SerializeField] private float fastForwardMultiplier = 3.2f;
    [Tooltip("Jeda di akhir credit sebelum kembali ke Menu Utama (detik)")]
    [SerializeField] private float endHoldSeconds = 1.4f;

    [Header("Isi Credit (Tim + Aset Non-AI)")]
    [TextArea(12, 30)]
    [SerializeField] private string creditsBody =
        "SENAYAN\n" +
        "Gamitech Game Jam 2026\n\n\n" +
        "— TIM PENGEMBANG —\n" +
        "Game Designer & UI/UX\n" +
        "Faris Maulana Al Ba I  ·  Naufal Aqil Nasrullah\n\n" +
        "Programmer\n" +
        "Faris Maulana Al Ba I\n\n" +
        "2D Artist\n" +
        "Bekhyun Aditya\n\n" +
        "Audio & Produksi\n" +
        "Naufal Aqil Nasrullah\n\n\n" +
        "— LIBRARY, FONT & REFERENSI VISUAL —\n" +
        "DOTween — Demigiant\n" +
        "Silkscreen — Jason Kottke (OFL 1.1)\n" +
        "Pixelify Sans — Stefie Justprince (OFL 1.1)\n" +
        "Background Pegunungan & Es Batu (Vector) — Freepik / Magnific\n\n\n" +
        "— MUSIK & EFEK SUARA (NON-AI) —\n" +
        "Tiny Fishing SFX (01-32) — jedimeisterx\n" +
        "Free Cozy UI SFX — lolurio (CC BY 4.0)\n" +
        "Town Theme RPG — Cynicmusic (CC0)\n" +
        "Warm Sunset — MusicLFiles (CC BY 4.0)\n" +
        "Path to Lake Land — Alexandr Zhelanov (CC BY 3.0)\n" +
        "Motor Loop SFX — OpenGameArt Contributor (CC0)\n" +
        "Sea & River Wave Sounds — Snabisch (CC0)\n" +
        "Gong / Bell Vibrant — PDSounds (CC0)\n" +
        "Point Bell — qubodup (CC0)\n" +
        "Win Jingle — Fupi (CC0)\n" +
        "Game Over Bad Chest — Oiboo (CC0)\n\n\n\n" +
        "Terima kasih telah melaut bersama Senayan!\n" +
        "Pulanglah sebelum magrib tiba.";

    public static bool IsPlaying { get; private set; }

    private Action onCompleteCallback;
    private bool finishing;
    private float startY;
    private float endY;
    private float holdTimer;

    private void Awake()
    {
        IsPlaying = false;
    }

    private void OnDestroy()
    {
        IsPlaying = false;
    }

    private void OnEnable()
    {
        if (skipButton != null) skipButton.onClick.AddListener(Finish);
    }

    private void OnDisable()
    {
        if (skipButton != null) skipButton.onClick.RemoveListener(Finish);
        IsPlaying = false;
    }

    private void Start()
    {
        SetVisible(false);
    }

    private void Update()
    {
        if (!IsPlaying || finishing || PauseMenu.IsPaused) return;

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool fast = (kb != null && (kb.spaceKey.isPressed || kb.enterKey.isPressed))
                    || (mouse != null && mouse.leftButton.isPressed);

        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            Finish();
            return;
        }

        if (scrollContent == null) return;
        Vector2 pos = scrollContent.anchoredPosition;
        if (pos.y < endY)
        {
            float mult = fast ? fastForwardMultiplier : 1f;
            pos.y += scrollSpeed * mult * Time.unscaledDeltaTime;
            scrollContent.anchoredPosition = pos;
        }
        else
        {
            holdTimer += Time.unscaledDeltaTime;
            if (holdTimer >= endHoldSeconds) Finish();
        }
    }

    public void Play(Action onFinished)
    {
        onCompleteCallback = onFinished;
        IsPlaying = true;
        finishing = false;
        holdTimer = 0f;
        GameAudio.PlayStoryMusic();

        if (creditsText != null)
        {
            creditsText.text = creditsBody;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(creditsText.rectTransform);
        }

        float contentHeight = creditsText != null ? Mathf.Max(900f, creditsText.preferredHeight + 160f) : 1400f;
        if (scrollContent != null)
        {
            scrollContent.sizeDelta = new Vector2(scrollContent.sizeDelta.x, contentHeight);
            startY = -620f;
            endY = contentHeight + 120f;
            scrollContent.anchoredPosition = new Vector2(0f, startY);
        }

        group.DOKill();
        group.alpha = 0f;
        group.interactable = true;
        group.blocksRaycasts = true;
        group.DOFade(1f, 0.45f).SetUpdate(true).SetLink(gameObject);
    }

    public void Finish()
    {
        if (!IsPlaying || finishing) return;
        finishing = true;

        group.DOKill();
        group.DOFade(0f, 0.4f).SetUpdate(true).SetLink(gameObject).OnComplete(() =>
        {
            SetVisible(false);
            IsPlaying = false;
            finishing = false;
            Action cb = onCompleteCallback;
            onCompleteCallback = null;
            cb?.Invoke();
        });
    }

    private void SetVisible(bool visible)
    {
        if (group == null) return;
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }
}
