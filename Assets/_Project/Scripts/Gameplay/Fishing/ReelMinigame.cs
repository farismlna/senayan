using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

// Minigame tarik ikan "Ikuti Ikan":
// ikan bergerak naik-turun di jalur vertikal. Tahan Spasi supaya kotak tangkap naik, lepas supaya turun.
// Ikan di dalam kotak -> bar tangkap naik, tegangan senar turun.
// Ikan di luar kotak  -> bar tangkap turun, tegangan senar naik.
// Bar penuh = fase rhythm (RhythmFinish). Rhythm berhasil = ikan didapat, gagal = kembali ke fase ini.
// Bar kosong = ikan lepas. Tegangan penuh = senar putus.
// Semua posisi memakai angka 0 (bawah jalur) sampai 1 (atas jalur).
public class ReelMinigame : MonoBehaviour
{
    [Header("Bar Tangkap")]
    [Tooltip("Isi bar saat minigame dimulai (0 sampai 1)")]
    [SerializeField, Range(0f, 1f)] private float startBar = 0.3f;
    [Tooltip("Bar naik per detik saat ikan di dalam kotak, per tier ikan. Elemen 0 = tier 1")]
    [SerializeField] private float[] fillPerTier = { 0.35f, 0.3f, 0.25f, 0.2f };
    [Tooltip("Bar turun per detik saat ikan di luar kotak")]
    [SerializeField] private float drainPerSecond = 0.15f;
    [Tooltip("Jeda sebelum minigame berjalan (detik), supaya pemain siap")]
    [SerializeField] private float startDelay = 0.5f;

    [Header("Gerak Ikan")]
    [Tooltip("Kecepatan ikan (jalur per detik), per tier ikan. Makin besar ikan makin lincah")]
    [SerializeField] private float[] fishSpeedPerTier = { 0.25f, 0.35f, 0.45f, 0.55f };
    [Tooltip("Ikan ganti tujuan setiap sekian detik (acak di antara 2 angka ini)")]
    [SerializeField] private Vector2 fishRetargetTime = new Vector2(0.6f, 1.6f);

    [Header("Kotak Tangkap")]
    [Tooltip("Gaya naik saat Spasi ditahan (jalur per detik kuadrat)")]
    [SerializeField] private float liftForce = 3f;
    [Tooltip("Gaya turun saat Spasi dilepas")]
    [SerializeField] private float gravity = 2.5f;
    [Tooltip("Kotak memantul sedikit saat menyentuh dasar")]
    [SerializeField, Range(0f, 1f)] private float bounce = 0.3f;

    [Header("Kail (upgrade) = ukuran kotak")]
    [SerializeField, Range(1, 3)] private int kailLevel = 1;
    [Tooltip("Tinggi kotak tangkap per level Kail (bagian dari jalur). Elemen 0 = level 1")]
    [SerializeField] private float[] boxSizePerLevel = { 0.22f, 0.28f, 0.35f };

    [Header("Senar (upgrade) = tegangan")]
    [SerializeField, Range(1, 3)] private int senarLevel = 1;
    [Tooltip("Tegangan naik per detik saat ikan di luar kotak, per level Senar. Penuh (1) = putus")]
    [SerializeField] private float[] tensionPerLevel = { 0.255f, 0.187f, 0.1275f };
    [Tooltip("Tegangan turun per detik saat ikan di dalam kotak")]
    [SerializeField] private float tensionRelax = 0.2f;

    [Header("Fase Rhythm")]
    [Tooltip("Fase penentuan setelah bar penuh. Kosongkan untuk langsung dapat ikan saat bar penuh")]
    [SerializeField] private RhythmFinish rhythm;
    [Tooltip("Isi bar setelah gagal di fase rhythm (kembali ke fase ikuti ikan)")]
    [SerializeField, Range(0f, 1f)] private float rhythmFailBar = 0.6f;
    [Tooltip("Jeda antara bar penuh dan fase rhythm (detik). Saat ini UI menampilkan \"AMBIL!\"")]
    [SerializeField] private float rhythmIntroTime = 0.8f;

    // Dipanggil Tutorial pada tarikan pertama: ikan sangat cepat & senar dikunci aman agar lepas jadi Umpan Hidup.
    public bool TutorialForceEscape { get; set; }

    // Dibaca UI.
    public bool IsActive { get; private set; }
    public bool IsReady => IsActive && !InRhythm && delayTimer <= 0f;   // fase ikuti ikan sedang berjalan
    public bool InRhythm { get; private set; }
    public float Bar { get; private set; }          // bar tangkap 0..1
    public float Tension { get; private set; }      // tegangan senar 0..1
    public float FishPos { get; private set; }      // posisi ikan di jalur 0..1
    public float BoxPos { get; private set; }       // posisi bawah kotak 0..1
    public float BoxSize => boxSizePerLevel[Mathf.Clamp(kailLevel - 1, 0, boxSizePerLevel.Length - 1)];
    public bool FishInBox { get; private set; }
    public FishData CurrentFish { get; private set; }
    public float RhythmIntroTime => rhythmIntroTime;

    // Event hasil. BiteSystem mendengarkan ini.
    public event Action<FishData, float> OnCaught;       // ikan + berat
    public event Action<FishData, float> OnEscaped;
    public event Action<FishData> OnLineSnapped;
    // Dikirim saat ikan masuk (true) atau keluar (false) kotak. Untuk efek UI/SFX.
    public event Action<bool> OnFishInBoxChanged;
    // Dikirim saat bar penuh, sebelum fase rhythm dimulai. Untuk tulisan "AMBIL!" dan SFX.
    public event Action OnBarFull;

    private float weight;
    private float delayTimer;
    private float boxVelocity;
    private float fishTarget;
    private float retargetTimer;
    private float rhythmIntroTimer;   // hitung mundur jeda sebelum fase rhythm

    private void OnEnable()
    {
        if (rhythm == null) return;
        rhythm.OnSuccess += HandleRhythmSuccess;
        rhythm.OnFailed += HandleRhythmFailed;
    }

    private void OnDisable()
    {
        if (rhythm == null) return;
        rhythm.OnSuccess -= HandleRhythmSuccess;
        rhythm.OnFailed -= HandleRhythmFailed;
    }

    public void Begin(FishData fish, float fishWeight)
    {
        CurrentFish = fish;
        weight = fishWeight;
        Bar = startBar;
        Tension = 0f;
        FishPos = 0.5f;
        fishTarget = 0.5f;
        BoxPos = 0.5f - BoxSize / 2f;   // kotak mulai mengapit ikan
        boxVelocity = 0f;
        FishInBox = true;
        InRhythm = false;
        rhythmIntroTimer = 0f;
        delayTimer = startDelay;
        IsActive = true;
        Debug.Log($"Tarik! {fish.fishName} (tier {fish.tier}) menyambar");
    }

    private void Update()
    {
        if (!IsActive) return;

        // Jeda "AMBIL!": tunggu sebentar, baru fase rhythm dimulai.
        if (rhythmIntroTimer > 0f)
        {
            rhythmIntroTimer -= Time.deltaTime;
            if (rhythmIntroTimer <= 0f) rhythm.Begin(CurrentFish.tier, CurrentFish.zone);
            return;
        }

        if (InRhythm) return; // saat fase rhythm, input diurus RhythmFinish

        if (delayTimer > 0f)
        {
            delayTimer -= Time.deltaTime;
            return;
        }

        float dt = Time.deltaTime;
        MoveFish(dt);
        MoveBox(dt);

        // Ikan di dalam kotak?
        bool inBox = FishPos >= BoxPos && FishPos <= BoxPos + BoxSize;
        if (inBox != FishInBox)
        {
            FishInBox = inBox;
            OnFishInBoxChanged?.Invoke(inBox);
        }

        if (inBox)
        {
            float fillRate = TutorialForceEscape ? 0.04f : fillPerTier[TierIndex(fillPerTier.Length)];
            Bar += fillRate * dt;
            Tension = Mathf.Max(0f, Tension - tensionRelax * dt);
        }
        else
        {
            float drain = TutorialForceEscape ? 0.36f : drainPerSecond;
            Bar -= drain * dt;
            Tension += tensionPerLevel[Mathf.Clamp(senarLevel - 1, 0, tensionPerLevel.Length - 1)] * dt;
            // Saat tutorial Umpan Hidup: jangan sampai senar putus & mengurangi Set Pancing!
            if (TutorialForceEscape) Tension = Mathf.Min(Tension, 0.72f);
        }

        if (Tension >= 1f)
        {
            Finish();
            OnLineSnapped?.Invoke(CurrentFish);
        }
        else if (Bar >= 1f)
        {
            Bar = 1f;
            if (rhythm != null)
            {
                // Ikan sudah di permukaan: jeda "AMBIL!", lalu penentuan lewat fase rhythm.
                InRhythm = true;
                OnBarFull?.Invoke();
                if (rhythmIntroTime > 0f) rhythmIntroTimer = rhythmIntroTime;
                else rhythm.Begin(CurrentFish.tier, CurrentFish.zone);
                return;
            }
            Finish();
            OnCaught?.Invoke(CurrentFish, weight);
        }
        else if (Bar <= 0f)
        {
            Bar = 0f;
            Finish();
            OnEscaped?.Invoke(CurrentFish, weight);
        }
    }

    // Ikan berenang menuju titik tujuan acak, lalu ganti tujuan.
    private void MoveFish(float dt)
    {
        retargetTimer -= dt;
        if (retargetTimer <= 0f)
        {
            fishTarget = TutorialForceEscape
                ? (FishPos > 0.5f ? Random.Range(0.04f, 0.22f) : Random.Range(0.78f, 0.96f))
                : Random.Range(0.05f, 0.95f);
            retargetTimer = TutorialForceEscape
                ? Random.Range(0.22f, 0.42f)
                : Random.Range(fishRetargetTime.x, fishRetargetTime.y);
        }
        float speed = fishSpeedPerTier[TierIndex(fishSpeedPerTier.Length)] * (TutorialForceEscape ? 2.7f : 1f);
        FishPos = Mathf.MoveTowards(FishPos, fishTarget, speed * dt);
    }

    // Kotak naik saat Spasi ditahan, jatuh saat dilepas.
    private void MoveBox(float dt)
    {
        Keyboard kb = Keyboard.current;
        bool holding = kb != null && kb.spaceKey.isPressed;
        boxVelocity += (holding ? liftForce : -gravity) * dt;
        BoxPos += boxVelocity * dt;

        float top = 1f - BoxSize;
        if (BoxPos < 0f)
        {
            BoxPos = 0f;
            boxVelocity = -boxVelocity * bounce;
        }
        else if (BoxPos > top)
        {
            BoxPos = top;
            boxVelocity = 0f;
        }
    }

    private void Finish()
    {
        IsActive = false;
        InRhythm = false;
    }

    private void HandleRhythmSuccess()
    {
        Finish();
        OnCaught?.Invoke(CurrentFish, weight);
    }

    // Gagal rhythm: ikan melawan lagi, bar turun dan fase ikuti ikan dilanjutkan.
    private void HandleRhythmFailed()
    {
        InRhythm = false;
        Bar = rhythmFailBar;
        delayTimer = startDelay;
    }

    private int TierIndex(int length) => Mathf.Clamp(CurrentFish.tier - 1, 0, length - 1);

    // Dipanggil toko saat upgrade.
    public void SetKailLevel(int level) => kailLevel = Mathf.Clamp(level, 1, boxSizePerLevel.Length);
    public void SetSenarLevel(int level) => senarLevel = Mathf.Clamp(level, 1, tensionPerLevel.Length);
}
