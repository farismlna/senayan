using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Tampilan menu Istirahat (pause) + Pengaturan (volume) + Kontrol + Konfirmasi keluar.
// Hanya MENDENGAR PauseMenu dan memanggil Pause/Resume/QuitToMenu. Slider volume memanggil AudioManager.
// Semua tween memakai SetUpdate(true) supaya tetap jalan saat Time.timeScale = 0.
public class PauseMenuUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private PauseMenu pauseMenu;

    [Header("Overlay")]
    [Tooltip("CanvasGroup di overlay gelap (induk semua panel di bawah)")]
    [SerializeField] private CanvasGroup group;
    [Tooltip("Tombol pause kecil di HUD (untuk pemain yang pakai mouse)")]
    [SerializeField] private Button hudPauseButton;

    [Header("Panel (hanya satu yang tampil)")]
    [SerializeField] private RectTransform pausePanel;
    [SerializeField] private RectTransform settingsPanel;
    [SerializeField] private RectTransform controlsPanel;
    [SerializeField] private RectTransform confirmPanel;

    [Header("Tombol Panel Istirahat")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Panel Pengaturan")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [Tooltip("Teks angka 0-100 di kanan tiap slider (boleh kosong)")]
    [SerializeField] private Text masterValueText;
    [SerializeField] private Text musicValueText;
    [SerializeField] private Text sfxValueText;
    [SerializeField] private Button settingsBackButton;

    [Header("Panel Kontrol")]
    [SerializeField] private Button controlsBackButton;

    [Header("Panel Konfirmasi Keluar")]
    [SerializeField] private Button confirmYesButton;
    [SerializeField] private Button confirmNoButton;

    private void Awake()
    {
        hudPauseButton.onClick.AddListener(pauseMenu.Pause);
        resumeButton.onClick.AddListener(pauseMenu.Resume);
        controlsButton.onClick.AddListener(() => ShowSub(controlsPanel));
        settingsButton.onClick.AddListener(() => ShowSub(settingsPanel));
        quitButton.onClick.AddListener(() => ShowSub(confirmPanel));
        settingsBackButton.onClick.AddListener(BackToPause);
        controlsBackButton.onClick.AddListener(BackToPause);
        confirmNoButton.onClick.AddListener(BackToPause);
        confirmYesButton.onClick.AddListener(pauseMenu.QuitToMenu);

        masterSlider.onValueChanged.AddListener(v => { if (AudioManager.Instance != null) AudioManager.Instance.SetMasterVolume(v); RefreshValueTexts(); });
        musicSlider.onValueChanged.AddListener(v => { if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(v); RefreshValueTexts(); });
        sfxSlider.onValueChanged.AddListener(v => { if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(v); RefreshValueTexts(); });
    }

    private void OnEnable()
    {
        pauseMenu.OnPauseChanged += HandlePauseChanged;
        pauseMenu.OnBack += BackToPause;
    }

    private void OnDisable()
    {
        pauseMenu.OnPauseChanged -= HandlePauseChanged;
        pauseMenu.OnBack -= BackToPause;
    }

    private void Start()
    {
        SetVisible(false);
    }

    private void Update()
    {
        // Tombol pause di HUD redup kalau sedang tidak bisa pause (misal Box Es terbuka).
        hudPauseButton.interactable = pauseMenu.CanPause;
    }

    private void HandlePauseChanged(bool paused)
    {
        if (paused)
        {
            SetVisible(true);
            ShowOnly(pausePanel);
        }
        else
        {
            SaveVolumes();
            SetVisible(false);
        }
    }

    private void ShowSub(RectTransform panel)
    {
        if (panel == settingsPanel) LoadSliders();
        pauseMenu.SubMenuOpen = true;
        ShowOnly(panel);
    }

    private void BackToPause()
    {
        SaveVolumes();
        pauseMenu.SubMenuOpen = false;
        ShowOnly(pausePanel);
    }

    // Tampilkan satu panel saja, dengan animasi membal kecil.
    private void ShowOnly(RectTransform panel)
    {
        pausePanel.gameObject.SetActive(panel == pausePanel);
        settingsPanel.gameObject.SetActive(panel == settingsPanel);
        controlsPanel.gameObject.SetActive(panel == controlsPanel);
        confirmPanel.gameObject.SetActive(panel == confirmPanel);

        panel.DOKill();
        panel.localScale = Vector3.one * 0.9f;
        panel.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(panel.gameObject);
    }

    // Isi slider dengan volume sekarang tanpa memicu onValueChanged.
    private void LoadSliders()
    {
        AudioManager audio = AudioManager.Instance;
        if (audio == null) return;
        masterSlider.SetValueWithoutNotify(audio.MasterVolume);
        musicSlider.SetValueWithoutNotify(audio.MusicVolume);
        sfxSlider.SetValueWithoutNotify(audio.SfxVolume);
        RefreshValueTexts();
    }

    private void RefreshValueTexts()
    {
        SetPercent(masterValueText, masterSlider.value);
        SetPercent(musicValueText, musicSlider.value);
        SetPercent(sfxValueText, sfxSlider.value);
    }

    private static void SetPercent(Text text, float value)
    {
        if (text != null) text.text = Mathf.RoundToInt(value * 100f).ToString();
    }

    private static void SaveVolumes()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SaveVolumes();
    }

    private void SetVisible(bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }
}
