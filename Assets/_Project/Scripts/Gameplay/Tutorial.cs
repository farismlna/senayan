using System;
using UnityEngine;

// Tutorial tur hari ke-1. Pemain langsung mencoba tiap langkah; langkah selesai saat aksinya benar-benar terjadi.
// Waktu menuju magrib berhenti selama tutorial. Hanya muncul sekali per sesi main ("Main lagi" tidak mengulang).
// Teks tiap langkah ada di TutorialUI (ditulis tim), skrip ini hanya mengatur urutan langkah.
public class Tutorial : MonoBehaviour
{
    public enum Step
    {
        Cast,        // tahan dan lepas Spasi
        WaitBite,    // tunggu pelampung tenggelam
        Hook,        // tekan Spasi saat disambar
        Reel,        // minigame Ikuti Ikan
        Rhythm,      // fase rhythm
        LiveBait,    // info Umpan Hidup (tombol Lanjut)
        OpenBox,     // tekan I
        UseBox,      // atur ikan, lalu tutup box
        Dock,        // info dermaga dan setoran (tombol Lanjut)
        Done,
        LiveBaitHint // BUKAN bagian tour: petunjuk sekali-muncul saat umpan hidup pertama kali terjadi (lempar ulang)
    }

    [Header("Sumber Event")]
    [SerializeField] private DayCycle dayCycle;
    [SerializeField] private CastController cast;
    [SerializeField] private BiteSystem bite;
    [SerializeField] private ReelMinigame minigame;
    [SerializeField] private RhythmFinish rhythm;
    [SerializeField] private IceBox iceBox;

    [Header("Pengaturan")]
    [Tooltip("Matikan untuk tes cepat tanpa tutorial")]
    [SerializeField] private bool enableTutorial = true;

    // static: tetap ingat walau scene dimuat ulang lewat "Main lagi".
    private static bool finishedThisSession;
    // static: petunjuk umpan hidup cukup sekali per sesi main.
    private static bool liveBaitHintShown;

    public bool IsActive { get; private set; }
    public Step Current { get; private set; } = Step.Done;
    // Langkah info ditutup dengan tombol Lanjut, bukan dengan aksi di game.
    public bool NeedsNextButton => Current == Step.LiveBait || Current == Step.Dock || Current == Step.LiveBaitHint;
    // Petunjuk umpan hidup sedang tampil (di luar tour).
    public bool IsShowingHint => Current == Step.LiveBaitHint;

    public event Action<Step> OnStepChanged;

    private void OnEnable()
    {
        dayCycle.OnDayStarted += HandleDayStarted;
        cast.OnBobberLanded += HandleBobberLanded;
        cast.OnReeledIn += HandleReeledIn;
        bite.OnFishBite += HandleBite;
        bite.OnFishMissed += HandleMissed;
        bite.OnFishHooked += HandleHooked;
        bite.OnFishCaught += HandleFightEnded;
        bite.OnFishEscaped += HandleEscaped;
        bite.OnLiveBait += HandleLiveBait;
        bite.OnLineSnapped += HandleSnapped;
        minigame.OnBarFull += HandleBarFull;
        rhythm.OnFailed += HandleRhythmFailed;
        iceBox.OnOpenChanged += HandleBoxOpenChanged;
    }

    private void OnDisable()
    {
        dayCycle.OnDayStarted -= HandleDayStarted;
        cast.OnBobberLanded -= HandleBobberLanded;
        cast.OnReeledIn -= HandleReeledIn;
        bite.OnFishBite -= HandleBite;
        bite.OnFishMissed -= HandleMissed;
        bite.OnFishHooked -= HandleHooked;
        bite.OnFishCaught -= HandleFightEnded;
        bite.OnFishEscaped -= HandleEscaped;
        bite.OnLiveBait -= HandleLiveBait;
        bite.OnLineSnapped -= HandleSnapped;
        minigame.OnBarFull -= HandleBarFull;
        rhythm.OnFailed -= HandleRhythmFailed;
        iceBox.OnOpenChanged -= HandleBoxOpenChanged;
    }

    private void HandleDayStarted(int day)
    {
        if (day != 1 || !enableTutorial || finishedThisSession) return;
        IsActive = true;
        dayCycle.TimePaused = true;
        GoTo(Step.Cast);
    }

    // Tombol Lanjut di langkah info.
    public void Next()
    {
        if (Current == Step.LiveBait) GoTo(Step.OpenBox);
        else if (Current == Step.Dock) Finish();
        else if (Current == Step.LiveBaitHint) HideHint();
    }

    // Tur bisa diulang dari menu Pause kalau sedang memancing di laut dan kail tidak di air.
    public bool CanReplay => !IsActive && dayCycle.Current == DayCycle.Phase.Playing
                             && cast.State == CastController.CastState.Idle && cast.CanCast;

    // Tombol "Ulang Tour" di menu Pause: mulai lagi dari langkah melempar.
    public void Replay()
    {
        if (!CanReplay) return;
        IsActive = true;
        dayCycle.TimePaused = true;
        GoTo(Step.Cast);
    }

    // Tombol Lewati.
    public void Skip()
    {
        if (IsActive) Finish();
        else if (IsShowingHint) HideHint();
    }

    // Umpan hidup: di dalam tour = langkah info Umpan Hidup seperti biasa.
    // Di luar tour = petunjuk lempar ulang, sekali per sesi main.
    private void HandleLiveBait(FishData fish)
    {
        if (IsActive)
        {
            if (Current == Step.Hook || Current == Step.Reel || Current == Step.Rhythm) liveBaitHintShown = true;
            HandleEscaped(fish);
            return;
        }
        if (liveBaitHintShown || !enableTutorial) return;
        liveBaitHintShown = true;
        dayCycle.TimePaused = true;
        GoTo(Step.LiveBaitHint);
    }

    // Tutup petunjuk umpan hidup dan jalankan waktu lagi.
    private void HideHint()
    {
        dayCycle.TimePaused = false;
        GoTo(Step.Done);
    }

    private void Finish()
    {
        IsActive = false;
        finishedThisSession = true;
        dayCycle.TimePaused = false;
        GoTo(Step.Done);
    }

    private void GoTo(Step step)
    {
        Current = step;
        OnStepChanged?.Invoke(step);
    }

    // Pindah ke 'to' hanya kalau tutorial sedang di salah satu langkah 'from'.
    private void Advance(Step to, params Step[] from)
    {
        if (!IsActive) return;
        if (Array.IndexOf(from, Current) >= 0) GoTo(to);
    }

    private void HandleBobberLanded(float depth)
    {
        if (IsShowingHint) HideHint(); // pemain sudah melempar ulang: petunjuk tidak diperlukan lagi
        Advance(Step.WaitBite, Step.Cast);
    }
    // Kail digulung sebelum ada ikan: ulangi dari melempar.
    private void HandleReeledIn() => Advance(Step.Cast, Step.WaitBite, Step.Hook);
    private void HandleBite() => Advance(Step.Hook, Step.WaitBite);
    private void HandleMissed() => Advance(Step.WaitBite, Step.Hook);
    private void HandleHooked(FishData fish, float weight) => Advance(Step.Reel, Step.Hook);
    private void HandleBarFull() => Advance(Step.Rhythm, Step.Reel);
    private void HandleRhythmFailed() => Advance(Step.Reel, Step.Rhythm);

    // Tarikan selesai (dapat ikan, sampah, lepas, atau putus): jelaskan Umpan Hidup.
    private void HandleFightEnded(FishData fish, float weight) => Advance(Step.LiveBait, Step.Hook, Step.Reel, Step.Rhythm);
    private void HandleEscaped(FishData fish) => Advance(Step.LiveBait, Step.Hook, Step.Reel, Step.Rhythm);
    private void HandleSnapped() => Advance(Step.LiveBait, Step.Hook, Step.Reel, Step.Rhythm);

    private void HandleBoxOpenChanged(bool open)
    {
        if (open) Advance(Step.UseBox, Step.OpenBox);
        else Advance(Step.Dock, Step.UseBox);
    }
}
