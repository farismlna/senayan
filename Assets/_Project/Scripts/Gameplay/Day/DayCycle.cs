using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Alur 3 hari: hari berjalan -> waktu habis -> magrib (pulang, box es terjual, layar setoran)
// -> setor ke Juragan -> bunga -> hari berikutnya. Berakhir Lunas (menang) atau Gagal.
public class DayCycle : MonoBehaviour
{
    public enum Phase { Playing, TimeUp, Setoran, Won, Lost, Title }

    // Satu level = satu zona + satu utang. Lunas di level terakhir = menang.
    [Serializable]
    public class Level
    {
        [Tooltip("Zona tempat memancing di level ini (tidak bisa pindah zona)")]
        public FishData.Zone zone;
        [Tooltip("Utang level ini (Rupiah)")]
        public int totalDebt = 300000;
        [Tooltip("Setoran minimum tiap magrib. Elemen 0 = hari 1. Hari terakhir = harus lunas")]
        public int[] minimumPerDay = { 30000, 50000 };
    }

    [Header("Referensi")]
    [SerializeField] private CastController cast;
    [SerializeField] private BiteSystem bite;
    [SerializeField] private ReelMinigame minigame;
    [SerializeField] private RhythmFinish rhythm;
    [SerializeField] private LocationController location;
    [SerializeField] private FishMarket market;
    [SerializeField] private IceBox iceBox;
    [SerializeField] private Wallet wallet;
    [SerializeField] private Debt debt;
    [SerializeField] private Shop shop;
    [SerializeField] private BaitBag baitBag;
    [SerializeField] private TackleStock tackle;

    [Header("Waktu")]
    [SerializeField] private int totalDays = 3;
    [Tooltip("Lama satu hari (detik)")]
    [SerializeField] private float dayDuration = 240f;

    [Header("Jam (untuk tampilan HUD)")]
    [Tooltip("Jam saat hari dimulai (6 = 06.00)")]
    [SerializeField] private float startHour = 6f;
    [Tooltip("Jam magrib, saat waktu habis (18 = 18.00)")]
    [SerializeField] private float endHour = 18f;
    [Tooltip("Jam munculnya peringatan magrib (17 = 17.00)")]
    [SerializeField] private float warningHour = 17f;

    [Header("Level")]
    [Tooltip("Urutan level. Lunas di satu level = lanjut ke level berikutnya (uang mulai dari 0, upgrade tetap). Kosong = 1 level memakai angka di Debt, zona bebas dipilih")]
    [SerializeField] private Level[] levels;

    [Header("Layar Judul")]
    [Tooltip("Tampilkan layar judul dulu (perlu klik supaya audio WebGL jalan). Matikan untuk tes cepat")]
    [SerializeField] private bool showTitle = true;

    public int Day { get; private set; }
    // Level sekarang (0 = level pertama).
    public int LevelIndex { get; private set; }
    public int LevelCount => levels != null && levels.Length > 0 ? levels.Length : 1;
    // Masih ada level berikutnya setelah lunas?
    public bool HasNextLevel => LevelIndex < LevelCount - 1;
    public int TotalDays => totalDays;
    public float WarningHour => warningHour;
    public bool ShowsTitle => showTitle;
    public Phase Current { get; private set; }
    // True selama magrib sedang antre menunggu tarikan terakhir / Box Es selesai (mencegah exploit buka box manual).
    public static bool IsTimeUpGlobal { get; private set; }
    public float TimeLeft { get; private set; }
    // Dinyalakan tutorial: waktu menuju magrib berhenti sementara.
    public bool TimePaused { get; set; }
    public float DayProgress01 => 1f - Mathf.Clamp01(TimeLeft / dayDuration); // 0 pagi, 1 magrib
    // Jam di dalam game, misal 14.5 = 14.30.
    public float ClockHour => Mathf.Lerp(startHour, endHour, DayProgress01);
    // Jam dalam teks "14.30" (dibulatkan ke bawah per 10 menit supaya tidak berkedip tiap frame).
    public string ClockText
    {
        get
        {
            int minutes = Mathf.FloorToInt(ClockHour * 6f) * 10;
            return $"{minutes / 60:00}.{minutes % 60:00}";
        }
    }
    // true kalau hari ini berakhir karena set pancing habis (bukan karena waktu habis).
    public bool EndedByTackle { get; private set; }
    public int Minimum => debt.GetMinimum(Day);
    public bool CanPayMinimum => wallet.Money >= Minimum;
    // Uang pemain sekarang (dibaca layar Gagal untuk menjelaskan alasannya).
    public int Money => wallet.Money;
    // Bunga malam ini (0 kalau ini hari terakhir).
    public bool HasInterestTonight => Day < totalDays;

    public event Action<int> OnDayStarted;   // nomor hari
    public event Action OnMagrib;
    public event Action OnMagribWarning; // sekali per hari, saat jam mencapai warningHour
    public event Action OnWon;
    public event Action OnLost;
    public event Action<int> OnLevelStarted; // nomor level (0 = pertama)

    // Keadaan di awal hari, untuk "Ulangi hari ini".
    private int savedMoney;
    private int savedDebt;
    private int[] savedLevels;
    private int[] savedBait;
    private bool savedLaut;
    private FishData.Zone savedZone;
    private bool warned; // peringatan magrib hari ini sudah dikirim
    private float timeUpCatchSettleTimer; // jeda singkat agar ikan terakhir mendarat & masuk inventory sebelum magrib

    private void Awake()
    {
        IsTimeUpGlobal = false;
        if (rhythm == null) rhythm = FindFirstObjectByType<RhythmFinish>();
    }

    private void OnDestroy()
    {
        IsTimeUpGlobal = false;
    }

    private void OnEnable()
    {
        tackle.OnEmpty += HandleTackleEmpty;
        if (bite != null) bite.OnFishCaught += HandleFishCaughtDuringTimeUp;
    }

    private void OnDisable()
    {
        tackle.OnEmpty -= HandleTackleEmpty;
        if (bite != null) bite.OnFishCaught -= HandleFishCaughtDuringTimeUp;
        IsTimeUpGlobal = false;
    }

    private void HandleFishCaughtDuringTimeUp(FishData fish, float weight)
    {
        if (Current != Phase.TimeUp) return;
        // Beri jeda 1.45 detik supaya animasi ikan mendarat di perahu & masuk Box Es tuntas sebelum layar Setoran!
        timeUpCatchSettleTimer = 1.45f;
    }

    // Set pancing habis: hari langsung berakhir (magrib dimulai setelah kail kembali).
    private void HandleTackleEmpty()
    {
        if (Current != Phase.Playing) return;
        Debug.Log("Set pancing habis! Hari berakhir lebih cepat.");
        EndedByTackle = true;
        TimeLeft = 0f;
    }

    private void Start()
    {
        ApplyLevel(0);

        if (!showTitle)
        {
            BeginDay(1);
            return;
        }

        // Tunggu pemain klik layar judul. Waktu belum jalan dan belum bisa melempar.
        Current = Phase.Title;
        TimeLeft = dayDuration;
        cast.CanCast = false;
    }

    // Dipanggil layar judul saat diklik.
    public void StartGame()
    {
        if (Current != Phase.Title) return;
        BeginDay(1);
    }

    private void Update()
    {
        switch (Current)
        {
            case Phase.Playing:
                if (!TimePaused) TimeLeft -= Time.deltaTime;
                if (!warned && TimeLeft > 0f && ClockHour >= warningHour)
                {
                    warned = true;
                    OnMagribWarning?.Invoke();
                }
                if (TimeLeft <= 0f)
                {
                    TimeLeft = 0f;
                    Current = Phase.TimeUp;
                    IsTimeUpGlobal = true;
                    timeUpCatchSettleTimer = 0f;
                    Debug.Log("Waktu habis! Magrib masuk antrean — selesaikan strike/ikan terakhir dulu.");
                }
                break;

            case Phase.TimeUp:
                // Tidak boleh melempar ulang atau buka box manual lagi.
                cast.CanCast = false;
                bool activeStrikeOrFight = bite.IsBiting || minigame.IsActive || (rhythm != null && rhythm.IsActive);
                // Hanya gulung pelampung jika belum ada sambaran/strike — jika sedang strike/minigame, biarkan selesai dulu!
                if (cast.State == CastController.CastState.Waiting && !activeStrikeOrFight)
                    bite.CancelAndReelIn();

                if (timeUpCatchSettleTimer > 0f)
                    timeUpCatchSettleTimer -= Time.deltaTime;

                // Prioritaskan Box Es jika penuh (Pending != null / masih terbuka), tunggu ikan masuk inventory selesai,
                // baru picu Magrib tanpa celah!
                bool readyForMagrib = !activeStrikeOrFight
                    && cast.State == CastController.CastState.Idle
                    && !iceBox.IsOpen
                    && iceBox.Pending == null
                    && timeUpCatchSettleTimer <= 0f
                    && !Tutorial.IsFreezing
                    && !Tutorial.IsJunkDialogPending;
                if (readyForMagrib) StartMagrib();
                break;
        }
    }

    private void BeginDay(int day)
    {
        Day = day;
        TimeLeft = dayDuration;
        Current = Phase.Playing;
        IsTimeUpGlobal = false;
        timeUpCatchSettleTimer = 0f;
        warned = false;
        EndedByTackle = false;
        tackle.Refill(); // stok set pancing penuh lagi tiap pagi
        bite.ClearLiveBait(); // umpan hidup tidak terbawa ke hari berikutnya

        // Hari 1 langsung di laut. Hari berikutnya mulai di dermaga supaya bisa belanja dulu.
        location.SetPlaceInstant(day == 1 ? LocationController.Place.Sea : LocationController.Place.Dock);
        SaveDayStart();

        Debug.Log($"Hari {day} dimulai. Utang {MoneyFormat.ToRupiah(debt.Remaining)}, uang {MoneyFormat.ToRupiah(wallet.Money)}");
        OnDayStarted?.Invoke(day);
    }

    private void StartMagrib()
    {
        IsTimeUpGlobal = false;
        // Pulang otomatis, isi box es terjual.
        location.SetPlaceInstant(LocationController.Place.Dock);
        market.SellAll();

        if (!CanPayMinimum)
        {
            Lose();
            return;
        }

        Current = Phase.Setoran;
        Debug.Log($"Magrib hari {Day}. Minimum setor {MoneyFormat.ToRupiah(Minimum)}");
        OnMagrib?.Invoke();
    }

    // Dipanggil layar setoran. Jumlah harus >= minimum dan <= uang pemain.
    public void Deposit(int amount)
    {
        if (Current != Phase.Setoran) return;
        if (amount < Minimum || amount > wallet.Money) return;

        debt.Pay(amount);

        if (debt.IsPaidOff)
        {
            Current = Phase.Won;
            Debug.Log("LUNAS! Menang.");
            OnWon?.Invoke();
            return;
        }

        if (Day >= totalDays)
        {
            Lose(); // tidak terjadi kalau minimum hari terakhir = sisa utang, tapi jaga-jaga
            return;
        }

        int interest = debt.ApplyInterest(); // bunga 0 = utang tidak bertambah
        if (interest > 0) Debug.Log($"Bunga malam ini {MoneyFormat.ToRupiah(interest)}. Sisa utang {MoneyFormat.ToRupiah(debt.Remaining)}");
        BeginDay(Day + 1);
    }

    private void Lose()
    {
        Current = Phase.Lost;
        Debug.Log($"GAGAL di hari {Day}. Uang {MoneyFormat.ToRupiah(wallet.Money)}, butuh {MoneyFormat.ToRupiah(Minimum)}");
        OnLost?.Invoke();
    }

    // Tombol "Lanjut" di layar Lunas: pindah ke level berikutnya, mulai lagi dari hari 1.
    // Uang kembali 0, upgrade dan umpan tetap tersimpan.
    public void NextLevel()
    {
        if (Current != Phase.Won || !HasNextLevel) return;

        iceBox.TakeAll(); // box es kosong (isinya sudah terjual saat magrib)
        wallet.SetMoney(0);
        ApplyLevel(LevelIndex + 1);
        BeginDay(1);
    }

    // Pasang utang dan zona sesuai level. Tanpa daftar level: tidak mengubah apa-apa.
    private void ApplyLevel(int index)
    {
        LevelIndex = index;
        if (levels == null || levels.Length == 0) return;

        Level level = levels[index];
        debt.SetLevel(level.totalDebt, level.minimumPerDay);
        location.ZoneLocked = true;
        location.SetZone(level.zone);
        Debug.Log($"Level {index + 1}: zona {level.zone}, utang {MoneyFormat.ToRupiah(level.totalDebt)}");
        OnLevelStarted?.Invoke(index);
    }

    // Kembalikan uang, utang, dan upgrade seperti awal hari ini, lalu main lagi hari ini.
    public void RetryDay()
    {
        if (Current != Phase.Lost) return;

        wallet.SetMoney(savedMoney);
        debt.SetRemaining(savedDebt);
        var types = (Shop.UpgradeType[])Enum.GetValues(typeof(Shop.UpgradeType));
        for (int i = 0; i < types.Length; i++) shop.SetLevel(types[i], savedLevels[i]);
        baitBag.SetCounts(savedBait);
        location.SetLautUnlocked(savedLaut);
        location.SetZone(savedZone);
        iceBox.TakeAll(); // box es kosong lagi

        BeginDay(Day);
    }

    // Mulai dari hari 1 (muat ulang scene).
    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void SaveDayStart()
    {
        savedMoney = wallet.Money;
        savedDebt = debt.Remaining;
        var types = (Shop.UpgradeType[])Enum.GetValues(typeof(Shop.UpgradeType));
        savedLevels = new int[types.Length];
        for (int i = 0; i < types.Length; i++) savedLevels[i] = shop.Get(types[i]).level;
        savedBait = baitBag.GetCounts();
        savedLaut = location.LautUnlocked;
        savedZone = location.CurrentZone;
    }
}
