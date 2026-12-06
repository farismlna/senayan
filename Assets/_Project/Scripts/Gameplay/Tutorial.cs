using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Tutorial interaktif hari ke-1 dengan mode Freeze-Frame Dialog (game berhenti + backdrop gelap)
// & scripted Umpan Hidup (ikan pertama dibuat cepat hingga lepas jadi Umpan Hidup agar pemain mengalami langsung!).
// Berjalan sebelum PauseMenu (-50) dan input gameplay (0) agar tombol prompt (Spasi / I) bisa langsung lanjut.
[DefaultExecutionOrder(-60)]
public class Tutorial : MonoBehaviour
{
    // PENTING: Jangan mengubah urutan nilai 0..10 agar serialisasi Main.unity tetap utuh!
    public enum Step
    {
        Cast = 0,         // aksi: tahan dan lepas Spasi
        WaitBite = 1,     // aksi: tunggu pelampung tenggelam
        Hook = 2,         // aksi: tekan Spasi saat disambar
        Reel = 3,         // aksi: minigame Ikuti Ikan
        Rhythm = 4,       // aksi: fase rhythm
        LiveBait = 5,     // DIALOG FREEZE: penjelasan saat ikan pertama gagal & jadi Umpan Hidup
        OpenBox = 6,      // DIALOG FREEZE / AKSI: buka Box Es (tekan I atau klik Lanjut)
        UseBox = 7,       // aksi: atur ikan di Box Es, lalu tutup
        Dock = 8,         // DIALOG FREEZE: info dermaga dan setoran (Lanjut / Spasi)
        Done = 9,
        LiveBaitHint = 10,// petunjuk sekali-muncul di luar tour
        IntroCast = 11,   // DIALOG FREEZE: intro sebelum lemparan pertama (Spasi / Lanjut)
        ReelIntro = 12,   // DIALOG FREEZE: tepat saat ikan pertama terkait (Spasi / Lanjut)
        LiveBaitCast = 13,// aksi: lempar ulang dengan pelampung kuning (Umpan Hidup)
        JunkCaught = 14,  // BRANCHING DIALOG FREEZE (sekali per sesi): saat pertama kali dapat sampah!
        TackleBrokenHint = 15, // DIALOG FREEZE (sekali per sesi): pengingat upgrade alat saat pertama kali senar/set pancing putus!
        LiveBaitStreakHint = 16 // DIALOG FREEZE (sekali per sesi): pengingat Umpan Hidup setelah 3x tangkapan berturut tanpa Umpan Hidup!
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
    private static bool liveBaitHintShown;
    private static bool junkHintShown;
    private static bool tackleBrokenHintShown;
    private static bool liveBaitStreakHintShown;

    // True selama dialog freeze-frame sedang menahan game (Time.timeScale = 0).
    public static bool IsFreezing { get; private set; }
    // True saat sedang menunggu animasi sampah mendarat ke karakter sebelum dialog JunkCaught muncul.
    public static bool IsJunkDialogPending { get; private set; }
    // Mencegah tombol Spasi penutup dialog (misal di langkah Dock) ikut memicu lemparan di frame yang sama.
    public static int ConsumeSpaceFrame { get; private set; } = -1;

    public bool IsActive { get; private set; }
    public Step Current { get; private set; } = Step.Done;

    // Langkah dialog yang membekukan game + meredupkan latar (backdrop gelap) + menyediakan tombol Lanjut opsional.
    // Freeze-frame aktif pada sambaran lemparan ke-1 DAN lemparan ke-2 (pelampung kuning) agar pemain tidak mungkin miss!
    public bool IsFreezeStep =>
        Current == Step.IntroCast
        || (Current == Step.Hook && (scriptedLiveBaitPending || inLiveBaitDemoCatch))
        || Current == Step.ReelIntro
        || Current == Step.LiveBait
        || Current == Step.JunkCaught
        || Current == Step.TackleBrokenHint
        || Current == Step.LiveBaitStreakHint
        || Current == Step.OpenBox
        || Current == Step.Dock
        || Current == Step.LiveBaitHint;

    // Tombol Lanjut tampil di semua langkah dialog freeze-frame (sebagai opsi selain menekan tombol prompt).
    public bool NeedsNextButton => IsFreezeStep;
    public bool IsShowingHint =>
        Current == Step.LiveBaitHint
        || Current == Step.LiveBaitStreakHint
        || (Current == Step.JunkCaught && !IsActive)
        || (Current == Step.TackleBrokenHint && !IsActive);

    // Nomor langkah berurutan untuk penghitung UI ("Langkah X/Y").
    public int DisplayStepIndex => Current switch
    {
        Step.IntroCast    => 1,
        Step.Cast         => 1,
        Step.WaitBite     => 2,
        Step.Hook         => 3,
        Step.ReelIntro    => 4,
        Step.Reel         => 4,
        Step.LiveBait     => 5,
        Step.LiveBaitCast => 6,
        Step.Rhythm       => 7,
        Step.OpenBox      => 8,
        Step.UseBox       => 9,
        Step.Dock         => 10,
        _                 => 0
    };
    public int DisplayStepTotal => 10;

    public event Action<Step> OnStepChanged;

    // True pada lemparan tutorial pertama: ikan pasti Tier 1 & dibuat sangat cepat agar lepas jadi Umpan Hidup.
    private bool scriptedLiveBaitPending;
    // True selama pemain sedang menarik ikan pertama yang di-script lepas.
    private bool inScriptedFirstFight;
    // True setelah pemain sudah melewati momen Umpan Hidup dan sekarang menangkap ikan besar.
    private bool inLiveBaitDemoCatch;
    // Jeda menunggu ikan mendarat di perahu & CatchPopup selesai 100% sebelum memunculkan dialog Box Es.
    private bool waitingOpenBox;
    private float pendingOpenBoxTimer;
    // Jeda menunggu sampah melompat sampai ke karakter (~1.35 detik) sebelum memunculkan dialog Sampah pertama kali.
    private float pendingJunkTimer;
    private bool junkOutsideTourPending;
    // Jeda singkat setelah set pancing pertama kali putus sebelum muncul dialog pengingat upgrade di Dermaga.
    private bool waitingTackleHint;
    private float pendingTackleHintTimer;
    private bool tackleOutsideTourPending;
    // Penghitung tangkapan berturut-turut tanpa buff Umpan Hidup -> ingatkan setelah 3x!
    private int nonLiveBaitCatchStreak;
    private bool waitingStreakHint;
    private float pendingStreakHintTimer;

    private void Awake()
    {
        IsFreezing = false;
        IsJunkDialogPending = false;
        ConsumeSpaceFrame = -1;
    }

    private void OnDestroy()
    {
        SetFreeze(false);
        IsJunkDialogPending = false;
        ClearScriptedFlags();
    }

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

    private void Update()
    {
        if (IsJunkDialogPending && !PauseMenu.IsPaused)
        {
            pendingJunkTimer -= Time.deltaTime;
            if (pendingJunkTimer <= 0f)
            {
                IsJunkDialogPending = false;
                pendingJunkTimer = 0f;
                if (junkOutsideTourPending)
                {
                    junkOutsideTourPending = false;
                    dayCycle.TimePaused = true;
                }
                GoTo(Step.JunkCaught);
            }
            return;
        }

        if (waitingTackleHint && !PauseMenu.IsPaused)
        {
            pendingTackleHintTimer -= Time.deltaTime;
            if (pendingTackleHintTimer <= 0f)
            {
                waitingTackleHint = false;
                pendingTackleHintTimer = 0f;
                if (tackleOutsideTourPending)
                {
                    tackleOutsideTourPending = false;
                    dayCycle.TimePaused = true;
                }
                GoTo(Step.TackleBrokenHint);
            }
            return;
        }

        if (waitingStreakHint && !PauseMenu.IsPaused)
        {
            pendingStreakHintTimer -= Time.deltaTime;
            if (pendingStreakHintTimer <= 0f && !CatchPopupUI.IsBigRevealPlaying)
            {
                waitingStreakHint = false;
                pendingStreakHintTimer = 0f;
                if (!IsActive && dayCycle.Current == DayCycle.Phase.Playing)
                {
                    dayCycle.TimePaused = true;
                    GoTo(Step.LiveBaitStreakHint);
                }
            }
            return;
        }

        if (waitingOpenBox && !PauseMenu.IsPaused)
        {
            pendingOpenBoxTimer -= Time.deltaTime;
            // Tunggu sampai timer selesai DAN Reveal Besar 100% selesai memudar (tidak pernah tumpang tindih!)
            if (pendingOpenBoxTimer <= 0f && !CatchPopupUI.IsBigRevealPlaying)
            {
                waitingOpenBox = false;
                pendingOpenBoxTimer = 0f;
                if (IsActive) GoTo(Step.OpenBox);
            }
            return;
        }

        if (!IsFreezing || PauseMenu.IsPaused) return;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        // Pemain bisa langsung menekan tombol sesuai prompt untuk melanjutkan dialog!
        switch (Current)
        {
            case Step.IntroCast:
            case Step.ReelIntro:
            case Step.LiveBait:
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                {
                    Next();
                }
                break;

            case Step.Hook:
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                {
                    ConsumeSpaceFrame = Time.frameCount;
                    Next();
                }
                break;

            case Step.OpenBox:
                if (kb.iKey.wasPressedThisFrame)
                {
                    // Unfreeze di frame ini sehingga IceBox.Update() langsung membuka Box Es!
                    Next();
                }
                break;

            case Step.Dock:
            case Step.LiveBaitHint:
            case Step.JunkCaught:
            case Step.TackleBrokenHint:
            case Step.LiveBaitStreakHint:
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                {
                    ConsumeSpaceFrame = Time.frameCount;
                    Next();
                }
                break;
        }
    }

    private void HandleDayStarted(int day)
    {
        if (day != 1 || !enableTutorial || finishedThisSession) return;
        StartTour();
    }

    private void StartTour()
    {
        IsActive = true;
        scriptedLiveBaitPending = true;
        inScriptedFirstFight = false;
        inLiveBaitDemoCatch = false;
        waitingOpenBox = false;
        pendingOpenBoxTimer = 0f;
        IsJunkDialogPending = false;
        pendingJunkTimer = 0f;
        junkOutsideTourPending = false;
        waitingTackleHint = false;
        pendingTackleHintTimer = 0f;
        tackleOutsideTourPending = false;
        waitingStreakHint = false;
        pendingStreakHintTimer = 0f;
        bite.TutorialForceTier1 = true;
        minigame.TutorialForceEscape = false;
        dayCycle.TimePaused = true;
        GoTo(Step.IntroCast);
    }

    // Tombol Lanjut (juga dipanggil saat pemain menekan tombol prompt yang diminta).
    public void Next()
    {
        switch (Current)
        {
            case Step.IntroCast:
                GoTo(Step.Cast);
                break;
            case Step.Hook:
                // Pasti langsung mengait ikan ke mode tarik ikan (tidak bisa lepas karena telat!)
                SetFreeze(false);
                bite.TutorialHookNow();
                break;
            case Step.ReelIntro:
                GoTo(Step.Reel);
                break;
            case Step.LiveBait:
                inLiveBaitDemoCatch = true;
                GoTo(Step.LiveBaitCast);
                break;
            case Step.JunkCaught:
            case Step.TackleBrokenHint:
                if (IsActive)
                {
                    // Masih di dalam tour: kembali melempar sampai dapat IKAN ASLI baru lanjut ke Box Es!
                    GoTo(bite.LiveBaitTier > 0 ? Step.LiveBaitCast : Step.Cast);
                }
                else
                {
                    // Dipicu di luar tour: tutup dialog & lanjutkan waktu.
                    HideHint();
                }
                break;
            case Step.OpenBox:
                // Lepas freeze agar pemain bebas klik tombol Box Es atau tekan I.
                SetFreeze(false);
                OnStepChanged?.Invoke(Current);
                break;
            case Step.Dock:
                Finish();
                break;
            case Step.LiveBaitHint:
            case Step.LiveBaitStreakHint:
                HideHint();
                break;
        }
    }

    // Tur bisa diulang dari menu Pause kalau sedang memancing di laut dan kail tidak di air.
    public bool CanReplay => !IsActive && dayCycle.Current == DayCycle.Phase.Playing
                             && cast.State == CastController.CastState.Idle && cast.CanCast;

    // Tombol "Ulang Tour" di menu Pause: mulai lagi dari dialog awal.
    public void Replay()
    {
        if (!CanReplay) return;
        StartTour();
    }

    // Tombol Lewati.
    public void Skip()
    {
        if (IsActive) Finish();
        else if (IsShowingHint) HideHint();
    }

    // Umpan hidup: di dalam tour = dialog freeze penjelasan Umpan Hidup!
    // Di luar tour = petunjuk lempar ulang, sekali per sesi main.
    private void HandleLiveBait(FishData fish)
    {
        if (IsActive)
        {
            inScriptedFirstFight = false;
            scriptedLiveBaitPending = false;
            bite.TutorialForceTier1 = false;
            minigame.TutorialForceEscape = false;
            liveBaitHintShown = true;
            GoTo(Step.LiveBait);
            return;
        }
        if (liveBaitHintShown || !enableTutorial) return;
        liveBaitHintShown = true;
        dayCycle.TimePaused = true;
        GoTo(Step.LiveBaitHint);
    }

    private void HideHint()
    {
        SetFreeze(false);
        dayCycle.TimePaused = false;
        GoTo(Step.Done);
    }

    private void Finish()
    {
        IsActive = false;
        finishedThisSession = true;
        ClearScriptedFlags();
        SetFreeze(false);
        dayCycle.TimePaused = false;
        GoTo(Step.Done);
    }

    private void ClearScriptedFlags()
    {
        scriptedLiveBaitPending = false;
        inScriptedFirstFight = false;
        inLiveBaitDemoCatch = false;
        waitingOpenBox = false;
        pendingOpenBoxTimer = 0f;
        IsJunkDialogPending = false;
        pendingJunkTimer = 0f;
        junkOutsideTourPending = false;
        waitingTackleHint = false;
        pendingTackleHintTimer = 0f;
        tackleOutsideTourPending = false;
        waitingStreakHint = false;
        pendingStreakHintTimer = 0f;
        if (bite != null) bite.TutorialForceTier1 = false;
        if (minigame != null) minigame.TutorialForceEscape = false;
    }

    private void GoTo(Step step)
    {
        Current = step;
        SetFreeze(IsFreezeStep);
        OnStepChanged?.Invoke(step);
    }

    private void SetFreeze(bool freeze)
    {
        IsFreezing = freeze;
        if (!PauseMenu.IsPaused)
            Time.timeScale = freeze ? 0f : 1f;
    }

    private void Advance(Step to, params Step[] from)
    {
        if (!IsActive) return;
        if (Array.IndexOf(from, Current) >= 0) GoTo(to);
    }

    private void HandleBobberLanded(float depth)
    {
        if (IsShowingHint) HideHint();
        Advance(Step.WaitBite, Step.Cast, Step.LiveBaitCast);
    }

    private void HandleReeledIn()
    {
        if (!IsActive || IsJunkDialogPending || waitingOpenBox || waitingTackleHint) return;
        if (Current == Step.WaitBite || Current == Step.Hook)
            GoTo(inLiveBaitDemoCatch ? Step.LiveBaitCast : Step.Cast);
    }

    private void HandleBite() => Advance(Step.Hook, Step.WaitBite);
    private void HandleMissed() => Advance(Step.WaitBite, Step.Hook);

    private void HandleHooked(FishData fish, float weight)
    {
        if (!IsActive || Current != Step.Hook) return;
        // Sampah tidak masuk minigame tarik ikan — langsung ditangani oleh cabang sampah di HandleFightEnded.
        if (fish != null && fish.isJunk) return;

        if (scriptedLiveBaitPending)
        {
            // Lemparan pertama: aktifkan ikan cepat (pasti lepas jadi Umpan Hidup) & freeze-frame dialog cara tarik ikan!
            inScriptedFirstFight = true;
            minigame.TutorialForceEscape = true;
            GoTo(Step.ReelIntro);
        }
        else
        {
            // Lemparan kedua (Umpan Hidup): tarik normal tanpa freeze intro lagi!
            inLiveBaitDemoCatch = false;
            minigame.TutorialForceEscape = false;
            GoTo(Step.Reel);
        }
    }

    private void HandleBarFull() => Advance(Step.Rhythm, Step.Reel);
    private void HandleRhythmFailed() => Advance(Step.Reel, Step.Rhythm);

    // Branching dinamis saat tarikan/kaitan selesai:
    // - Cabang SAMPAH: tampilkan dialog khusus pertama kali saja, JANGAN ke Box Es — lempar ulang sampai dapat ikan asli!
    // - Cabang IKAN ASLI: tunggu ikan mendarat di perahu & Reveal Besar selesai, BARU tunjukkan Box Es!
    private void HandleFightEnded(FishData fish, float weight)
    {
        bool isJunk = fish != null && fish.isJunk;

        if (isJunk)
        {
            if (IsActive)
            {
                if (!junkHintShown)
                {
                    // Tunggu sampah selesai melompat sampai ke karakter (~1.35s) baru munculkan dialog freeze-frame!
                    junkHintShown = true;
                    SetFreeze(false);
                    OnStepChanged?.Invoke(Step.Done);
                    IsJunkDialogPending = true;
                    junkOutsideTourPending = false;
                    pendingJunkTimer = 1.35f;
                }
                else
                {
                    // Sampah ke-2 dst di dalam tour: tidak spam dialog lagi, cukup lempar lagi sampai dapat ikan asli.
                    GoTo(bite.LiveBaitTier > 0 ? Step.LiveBaitCast : Step.Cast);
                }
                return;
            }

            // Di luar tour: kalau ini pertama kali dapat sampah dalam sesi, tunggu sampah sampai ke karakter dulu!
            if (!junkHintShown && enableTutorial)
            {
                junkHintShown = true;
                IsJunkDialogPending = true;
                junkOutsideTourPending = true;
                pendingJunkTimer = 1.35f;
            }
            return;
        }

        if (!IsActive)
        {
            // Di luar tour: lacak 3x berturut-turut menangkap ikan tanpa buff Umpan Hidup -> ingatkan fitur Umpan Hidup!
            if (enableTutorial && !liveBaitStreakHintShown && fish != null && !fish.isJunk)
            {
                if (bite != null && bite.LastCatchUsedLiveBait)
                {
                    nonLiveBaitCatchStreak = 0;
                }
                else
                {
                    nonLiveBaitCatchStreak++;
                    if (nonLiveBaitCatchStreak >= 3)
                    {
                        liveBaitStreakHintShown = true;
                        waitingStreakHint = true;
                        pendingStreakHintTimer = 4.35f;
                    }
                }
            }
            return;
        }
        ClearScriptedFlags();
        if (Current == Step.Hook || Current == Step.Reel || Current == Step.ReelIntro || Current == Step.Rhythm)
        {
            SetFreeze(false);
            OnStepChanged?.Invoke(Step.Done); // sembunyikan CoachMark sementara selama ikan lompat & Reveal Besar
            waitingOpenBox = true;
            pendingOpenBoxTimer = 4.35f;
        }
    }

    private void HandleEscaped(FishData fish)
    {
        if (!IsActive) return;
        if (inScriptedFirstFight)
        {
            // Fallback jika zona tidak punya tier di atasnya: lempar ulang untuk dapat ikan asli
            inScriptedFirstFight = false;
            scriptedLiveBaitPending = false;
            bite.TutorialForceTier1 = false;
            minigame.TutorialForceEscape = false;
            GoTo(Step.Cast);
            return;
        }
        // Belum dapat ikan asli: tetap di loop lempar sampai berhasil menangkap ikan agar Box Es tidak kosong!
        if (Current == Step.Hook || Current == Step.Reel || Current == Step.Rhythm)
            GoTo(bite.LiveBaitTier > 0 ? Step.LiveBaitCast : Step.Cast);
    }

    private void HandleSnapped()
    {
        // Pertama kali set pancing/senar putus dalam sesi: munculkan dialog pengingat upgrade di Dermaga!
        if (!tackleBrokenHintShown && enableTutorial)
        {
            tackleBrokenHintShown = true;
            if (IsActive)
            {
                SetFreeze(false);
                OnStepChanged?.Invoke(Step.Done);
            }
            waitingTackleHint = true;
            tackleOutsideTourPending = !IsActive;
            pendingTackleHintTimer = 0.55f;
            return;
        }

        if (!IsActive) return;
        if (Current == Step.Hook || Current == Step.Reel || Current == Step.Rhythm)
            GoTo(bite.LiveBaitTier > 0 ? Step.LiveBaitCast : Step.Cast);
    }

    private void HandleBoxOpenChanged(bool open)
    {
        if (!IsActive) return;
        if (open)
        {
            if (waitingOpenBox)
            {
                waitingOpenBox = false;
                pendingOpenBoxTimer = 0f;
                GoTo(Step.UseBox);
                return;
            }
            if (Current == Step.OpenBox) GoTo(Step.UseBox);
        }
        else
        {
            if (Current == Step.UseBox) GoTo(Step.Dock);
        }
    }
}
