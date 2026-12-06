using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Layar judul / Menu Utama. Klik tombol Mulai juga dibutuhkan supaya audio di WebGL bisa jalan
// (browser baru mengizinkan suara setelah pemain berinteraksi).
// Tombol Mulai boleh selebar layar ("klik di mana saja") atau tombol biasa.
// Tombol Pengaturan dan Keluar opsional. Tombol Keluar otomatis disembunyikan di WebGL (browser tidak bisa ditutup game).
public class TitleUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private DayCycle dayCycle;

    [Header("Panel")]
    [SerializeField] private CanvasGroup group;
    [Tooltip("Tombol Mulai (boleh selebar layar: klik di mana saja untuk mulai)")]
    [SerializeField] private Button startButton;
    [Tooltip("(Opsional) Judul yang membal masuk")]
    [SerializeField] private Text titleText;
    [Tooltip("(Opsional) Teks \"Klik untuk mulai\" yang berkedip pelan")]
    [SerializeField] private Text hintText;

    [Header("Menu Utama (opsional)")]
    [Tooltip("Tombol Pengaturan. Butuh panel SettingsUI di bawah")]
    [SerializeField] private Button settingsButton;
    [Tooltip("Panel Pengaturan (sama dengan yang dipakai menu Istirahat)")]
    [SerializeField] private SettingsUI settings;
    [Tooltip("Tombol Keluar game. Disembunyikan otomatis di build WebGL")]
    [SerializeField] private Button quitButton;
    [Tooltip("(Opsional) Induk karakter nelayan di Menu Utama untuk napas pelan seperti di in-game")]
    [SerializeField] private RectTransform characterRoot;
    [Tooltip("(Opsional) Cutscene pembuka sebelum Hari 1 dimulai")]
    [SerializeField] private CutsceneUI cutscene;

    private void OnEnable()
    {
        startButton.onClick.AddListener(HandleClick);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (quitButton != null) quitButton.onClick.AddListener(Quit);
    }

    private void OnDisable()
    {
        startButton.onClick.RemoveListener(HandleClick);
        if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
        if (quitButton != null) quitButton.onClick.RemoveListener(Quit);
    }

    private void Start()
    {
        if (!dayCycle.ShowsTitle)
        {
            Hide();
            return;
        }

        if (quitButton != null && Application.platform == RuntimePlatform.WebGLPlayer)
            quitButton.gameObject.SetActive(false);

        // Judul membal masuk, teks petunjuk berkedip pelan.
        if (titleText != null)
        {
            titleText.transform.localScale = Vector3.zero;
            titleText.transform.DOScale(1f, 0.6f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(titleText.gameObject);
        }
        if (hintText != null)
            hintText.DOFade(0.3f, 0.8f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(hintText.gameObject);
        if (characterRoot != null)
        {
            float baseY = characterRoot.localScale.y;
            characterRoot.DOScaleY(baseY * 1.015f, 1.25f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLink(characterRoot.gameObject);
        }
    }

    private void OpenSettings()
    {
        if (settings != null) settings.Open();
    }

    private void Quit()
    {
        Application.Quit(); // tidak berpengaruh di Editor
    }

    private void HandleClick()
    {
        startButton.interactable = false;
        WebFocus.FocusCanvas(); // supaya Spasi langsung berfungsi tanpa klik lagi
        // Pudarkan layar Menu Utama dulu sampai bersih (SetUpdate(true) agar tidak ikut freeze),
        // lalu putar Cutscene Premis Awal (jika ada), baru mulai Hari 1 & tutorial!
        group.DOKill();
        group.DOFade(0f, 0.35f).SetUpdate(true).SetLink(gameObject).OnComplete(() =>
        {
            Hide();
            if (cutscene != null)
                cutscene.Play(CutsceneUI.StoryId.Opening, () => dayCycle.StartGame());
            else
                dayCycle.StartGame();
        });
    }

    private void Hide()
    {
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        if (hintText != null) hintText.DOKill();
        if (characterRoot != null) characterRoot.DOKill();
    }
}
