using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Pause ("Istirahat"): Esc atau P menghentikan game dengan Time.timeScale = 0.
// Script gameplay lain mengecek PauseMenu.IsPaused supaya tombol Spasi dll. tidak ikut terbaca saat pause.
// Jalan lebih dulu dari IceBox, supaya Esc yang menutup Box Es tidak ikut membuka pause di frame yang sama.
[DefaultExecutionOrder(-50)]
public class PauseMenu : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private DayCycle dayCycle;
    [SerializeField] private IceBox iceBox;

    // Dibaca script lain: true selama game di-pause.
    public static bool IsPaused { get; private set; }

    // Hanya bisa pause saat sedang memancing / di dermaga, dan Box Es tertutup (Esc di sana untuk menutup box).
    public bool CanPause =>
        !IsPaused
        && (dayCycle.Current == DayCycle.Phase.Playing || dayCycle.Current == DayCycle.Phase.TimeUp)
        && !iceBox.IsOpen;

    // Diisi UI: true kalau sedang membuka sub-menu (Pengaturan, Kontrol, Konfirmasi).
    // Saat itu Esc berarti "kembali", bukan "lanjut main".
    public bool SubMenuOpen { get; set; }

    public event Action<bool> OnPauseChanged; // true = pause, false = lanjut
    public event Action OnBack;               // Esc ditekan saat sub-menu terbuka

    private void Awake()
    {
        // Mulai scene selalu dalam keadaan tidak pause (timeScale bersifat global, ikut terbawa antar scene).
        IsPaused = false;
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        if (IsPaused)
        {
            IsPaused = false;
            Time.timeScale = 1f;
        }
    }

    private void Update()
    {
        if (Tutorial.IsFreezing || CutsceneUI.IsPlaying || CreditsUI.IsPlaying) return;
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (!kb.escapeKey.wasPressedThisFrame && !kb.pKey.wasPressedThisFrame) return;

        if (!IsPaused) Pause();
        else if (SubMenuOpen) OnBack?.Invoke();
        else Resume();
    }

    public void Pause()
    {
        if (!CanPause) return;
        SetPaused(true);
    }

    public void Resume()
    {
        if (!IsPaused) return;
        SetPaused(false);
    }

    // Kembali ke layar judul (scene dimuat ulang, progres hilang).
    public void QuitToMenu()
    {
        SetPaused(false);
        dayCycle.RestartGame();
    }

    private void SetPaused(bool paused)
    {
        IsPaused = paused;
        SubMenuOpen = false;
        Time.timeScale = paused ? 0f : 1f;
        OnPauseChanged?.Invoke(paused);
    }
}
