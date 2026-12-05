using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

// Minigame tarik ikan: muncul satu tombol (R, W, T, D, Spasi), pemain harus menekannya sebelum waktunya habis.
// Benar -> bar naik. Salah tombol -> bar turun + senar tegang. Terlambat -> bar turun.
// Bar penuh = masuk fase rhythm (RhythmFinish). Rhythm berhasil = ikan didapat, gagal = kembali ke fase bar.
// Bar kosong = ikan lepas. Senar terlalu tegang = senar putus.
public class ReelMinigame : MonoBehaviour
{
    [Header("Tombol yang bisa muncul")]
    [SerializeField] private Key[] keys = { Key.R, Key.W, Key.T, Key.D, Key.Space };

    [Header("Bar")]
    [Tooltip("Isi bar saat minigame dimulai (0 sampai 1)")]
    [SerializeField, Range(0f, 1f)] private float startBar = 0.35f;
    [Tooltip("Bar turun sebanyak ini kalau salah tombol")]
    [SerializeField] private float wrongPenalty = 0.15f;
    [Tooltip("Bar turun sebanyak ini kalau terlambat")]
    [SerializeField] private float latePenalty = 0.1f;
    [Tooltip("Bar naik per tombol benar, per tier ikan. Elemen 0 = tier 1. Makin besar ikan makin kecil")]
    [SerializeField] private float[] gainPerTier = { 0.25f, 0.2f, 0.15f, 0.12f };
    [Tooltip("Waktu menekan satu tombol (detik), per tier ikan. Makin besar ikan makin singkat")]
    [SerializeField] private float[] keyTimePerTier = { 1.3f, 1.1f, 0.9f, 0.75f };
    [Tooltip("Jeda sebelum tombol pertama muncul (detik), supaya Spasi untuk mengait tidak ikut terhitung")]
    [SerializeField] private float startDelay = 0.5f;

    [Header("Kail (upgrade)")]
    [SerializeField, Range(1, 3)] private int kailLevel = 1;
    [Tooltip("Pengali kenaikan bar per level Kail. Elemen 0 = level 1")]
    [SerializeField] private float[] kailGainMultiplier = { 1f, 1.25f, 1.5f };

    [Header("Senar (upgrade)")]
    [SerializeField, Range(1, 3)] private int senarLevel = 1;
    [Tooltip("Berapa kali salah tombol sampai senar putus, per level Senar")]
    [SerializeField] private int[] maxWrongPerLevel = { 3, 4, 5 };

    [Header("Fase Rhythm")]
    [Tooltip("Fase penentuan setelah bar penuh. Kosongkan untuk langsung dapat ikan saat bar penuh")]
    [SerializeField] private RhythmFinish rhythm;
    [Tooltip("Isi bar setelah gagal di fase rhythm (kembali ke fase bar)")]
    [SerializeField, Range(0f, 1f)] private float rhythmFailBar = 0.6f;

    // Dibaca UI.
    public bool IsActive { get; private set; }
    public bool IsReady => IsActive && !InRhythm && delayTimer <= 0f;   // tombol sudah boleh ditekan
    public bool InRhythm { get; private set; }             // sedang di fase rhythm
    public float Bar { get; private set; }                 // 0 sampai 1
    public Key CurrentKey { get; private set; }
    public float KeyTimeLeft01 { get; private set; }       // sisa waktu tombol, 1 = penuh
    public int WrongCount { get; private set; }
    public int MaxWrong => maxWrongPerLevel[Mathf.Clamp(senarLevel - 1, 0, maxWrongPerLevel.Length - 1)];
    public FishData CurrentFish { get; private set; }

    // Event hasil. BiteSystem mendengarkan ini.
    public event Action<bool> OnKeyResult;               // true = benar, false = salah/terlambat
    public event Action<FishData, float> OnCaught;       // ikan + berat
    public event Action<FishData, float> OnEscaped;
    public event Action<FishData> OnLineSnapped;

    private float weight;
    private float keyTimer;
    private float delayTimer;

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
        WrongCount = 0;
        InRhythm = false;
        delayTimer = startDelay;
        IsActive = true;
        NextKey();
        Debug.Log($"Tarik! {fish.fishName} (tier {fish.tier}) menyambar");
    }

    private void Update()
    {
        if (!IsActive || InRhythm) return; // saat fase rhythm, input diurus RhythmFinish

        if (delayTimer > 0f)
        {
            delayTimer -= Time.deltaTime;
            return;
        }

        // Hitung mundur waktu tombol sekarang.
        keyTimer -= Time.deltaTime;
        KeyTimeLeft01 = Mathf.Clamp01(keyTimer / KeyTime());
        if (keyTimer <= 0f)
        {
            OnKeyResult?.Invoke(false);
            ChangeBar(-latePenalty);
            if (IsActive) NextKey();
            return;
        }

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        // Cek tombol mana (dari daftar) yang ditekan frame ini.
        foreach (Key key in keys)
        {
            if (!kb[key].wasPressedThisFrame) continue;

            if (key == CurrentKey)
            {
                OnKeyResult?.Invoke(true);
                ChangeBar(Gain());
            }
            else
            {
                OnKeyResult?.Invoke(false);
                WrongCount++;
                if (WrongCount >= MaxWrong)
                {
                    Finish();
                    OnLineSnapped?.Invoke(CurrentFish);
                    return;
                }
                ChangeBar(-wrongPenalty);
            }

            if (IsActive) NextKey();
            return; // satu tombol per frame saja
        }
    }

    private void ChangeBar(float amount)
    {
        Bar = Mathf.Clamp01(Bar + amount);
        if (Bar >= 1f)
        {
            if (rhythm != null)
            {
                // Ikan sudah di permukaan: penentuan lewat fase rhythm.
                InRhythm = true;
                rhythm.Begin(CurrentFish.tier);
                return;
            }
            Finish();
            OnCaught?.Invoke(CurrentFish, weight);
        }
        else if (Bar <= 0f)
        {
            Finish();
            OnEscaped?.Invoke(CurrentFish, weight);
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

    // Gagal rhythm: ikan melawan lagi, bar turun dan fase tombol dilanjutkan.
    private void HandleRhythmFailed()
    {
        InRhythm = false;
        Bar = rhythmFailBar;
        delayTimer = startDelay;
        OnKeyResult?.Invoke(false); // UI: panel bergetar
        NextKey();
    }

    // Pilih tombol acak yang berbeda dari tombol sebelumnya.
    private void NextKey()
    {
        Key next = keys[Random.Range(0, keys.Length)];
        if (next == CurrentKey) next = keys[(Array.IndexOf(keys, next) + 1) % keys.Length];
        CurrentKey = next;
        keyTimer = KeyTime();
        KeyTimeLeft01 = 1f;
    }

    private int TierIndex(float[] perTier) => Mathf.Clamp(CurrentFish.tier - 1, 0, perTier.Length - 1);
    private float KeyTime() => keyTimePerTier[TierIndex(keyTimePerTier)];
    private float Gain() =>
        gainPerTier[TierIndex(gainPerTier)] * kailGainMultiplier[Mathf.Clamp(kailLevel - 1, 0, kailGainMultiplier.Length - 1)];

    // Dipanggil toko saat upgrade.
    public void SetKailLevel(int level) => kailLevel = Mathf.Clamp(level, 1, kailGainMultiplier.Length);
    public void SetSenarLevel(int level) => senarLevel = Mathf.Clamp(level, 1, maxWrongPerLevel.Length);
}
