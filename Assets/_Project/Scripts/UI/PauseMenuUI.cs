using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Tampilan menu Istirahat (pause) + Kontrol + Konfirmasi keluar. Pengaturan memakai SettingsUI (panel terpisah).
// Hanya MENDENGAR PauseMenu dan memanggil Pause/Resume/QuitToMenu.
// Semua tween memakai SetUpdate(true) supaya tetap jalan saat Time.timeScale = 0.
public class PauseMenuUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private PauseMenu pauseMenu;

    [Header("Overlay")]
    [Tooltip("CanvasGroup di overlay gelap (induk panel Istirahat, Kontrol, Konfirmasi)")]
    [SerializeField] private CanvasGroup group;
    [Tooltip("Tombol pause kecil di HUD (untuk pemain yang pakai mouse)")]
    [SerializeField] private Button hudPauseButton;

    [Header("Panel (hanya satu yang tampil)")]
    [SerializeField] private RectTransform pausePanel;
    [SerializeField] private RectTransform controlsPanel;
    [SerializeField] private RectTransform confirmPanel;
    [Tooltip("Panel Pengaturan (SettingsUI). Taruh di luar overlay ini, supaya bisa dipakai Menu Utama juga")]
    [SerializeField] private SettingsUI settings;

    [Header("Tombol Panel Istirahat")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Ulang Tour (opsional)")]
    [SerializeField] private Tutorial tutorial;
    [Tooltip("Tombol Ulang Tour. Redup kalau tur tidak bisa diulang (misal di dermaga atau kail sedang di air)")]
    [SerializeField] private Button replayTourButton;

    [Header("Panel Kontrol")]
    [SerializeField] private Button controlsBackButton;

    [Header("Panel Konfirmasi Keluar")]
    [SerializeField] private Button confirmYesButton;
    [SerializeField] private Button confirmNoButton;

    private void Awake()
    {
        if (hudPauseButton != null) hudPauseButton.onClick.AddListener(pauseMenu.Pause);
        resumeButton.onClick.AddListener(pauseMenu.Resume);
        controlsButton.onClick.AddListener(() => ShowSub(controlsPanel));
        settingsButton.onClick.AddListener(OpenSettings);
        quitButton.onClick.AddListener(() => ShowSub(confirmPanel));
        controlsBackButton.onClick.AddListener(BackToPause);
        confirmNoButton.onClick.AddListener(BackToPause);
        confirmYesButton.onClick.AddListener(pauseMenu.QuitToMenu);
        if (replayTourButton != null && tutorial != null) replayTourButton.onClick.AddListener(ReplayTour);
    }

    // Tutup menu Pause dulu, lalu mulai tur dari awal.
    private void ReplayTour()
    {
        pauseMenu.Resume();
        tutorial.Replay();
    }

    private void OnEnable()
    {
        pauseMenu.OnPauseChanged += HandlePauseChanged;
        pauseMenu.OnBack += BackToPause;
        settings.OnClosed += HandleSettingsClosed;
    }

    private void OnDisable()
    {
        pauseMenu.OnPauseChanged -= HandlePauseChanged;
        pauseMenu.OnBack -= BackToPause;
        settings.OnClosed -= HandleSettingsClosed;
    }

    private void Start()
    {
        SetVisible(false);
    }

    private void Update()
    {
        // Tombol pause di HUD redup kalau sedang tidak bisa pause (opsional, boleh kosong jika pakai Esc/P saja).
        if (hudPauseButton != null) hudPauseButton.interactable = pauseMenu.CanPause;
        if (replayTourButton != null && tutorial != null) replayTourButton.interactable = tutorial.CanReplay;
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
            if (settings.IsOpen) settings.Close();
            SetVisible(false);
        }
    }

    private void OpenSettings()
    {
        pauseMenu.SubMenuOpen = true;
        ShowOnly(null); // sembunyikan panel Istirahat selama Pengaturan terbuka
        settings.Open();
    }

    // Pengaturan ditutup (tombol Kembali / Esc): kembali ke panel Istirahat kalau masih pause.
    private void HandleSettingsClosed()
    {
        if (!PauseMenu.IsPaused) return;
        pauseMenu.SubMenuOpen = false;
        ShowOnly(pausePanel);
    }

    private void ShowSub(RectTransform panel)
    {
        pauseMenu.SubMenuOpen = true;
        ShowOnly(panel);
    }

    private void BackToPause()
    {
        if (settings.IsOpen)
        {
            settings.Close(); // HandleSettingsClosed yang menampilkan panel Istirahat
            return;
        }
        pauseMenu.SubMenuOpen = false;
        ShowOnly(pausePanel);
    }

    // Tampilkan satu panel saja (null = semua disembunyikan), dengan animasi membal kecil.
    private void ShowOnly(RectTransform panel)
    {
        pausePanel.gameObject.SetActive(panel == pausePanel);
        controlsPanel.gameObject.SetActive(panel == controlsPanel);
        confirmPanel.gameObject.SetActive(panel == confirmPanel);
        if (panel == null) return;

        panel.DOKill();
        panel.localScale = Vector3.one * 0.9f;
        panel.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(panel.gameObject);
    }

    private void SetVisible(bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }
}
