using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Tas umpan: jumlah tiap umpan dan umpan yang sedang dipilih.
// Umpan habis satu tiap kali lempar. Tanpa umpan = gratis, tapi bisa dapat sampah.
// Pilih umpan dengan tombol 1/2/3 atau klik tombol di HUD (hanya saat kail tidak di air).
public class BaitBag : MonoBehaviour
{
    public enum BaitType { None, Merah, Kuning }

    [Header("Referensi")]
    [SerializeField] private CastController cast;

    [Header("Stok Awal")]
    [SerializeField] private int startMerah = 3;
    [SerializeField] private int startKuning = 0;

    [Header("Tier Ikan yang Ditarik Umpan")]
    [Tooltip("Umpan merah: menarik semua tier (1-4) di kedalaman pilihan & 100% anti-sampah")]
    [SerializeField] private Vector2Int merahTiers = new Vector2Int(1, 4);
    [Tooltip("(Tidak dipakai lagi — slot kuning sekarang menjadi indikator buff Umpan Hidup)")]
    [SerializeField] private Vector2Int kuningTiers = new Vector2Int(2, 4);

    public BaitType Selected { get; private set; } = BaitType.None;
    public bool CanChange => cast.State == CastController.CastState.Idle;

    // Dikirim setiap jumlah atau pilihan umpan berubah.
    public event Action OnChanged;

    private readonly int[] counts = new int[3]; // index = (int)BaitType, None tidak dipakai

    private void Awake()
    {
        counts[(int)BaitType.Merah] = startMerah;
        counts[(int)BaitType.Kuning] = startKuning;
    }

    private void Update()
    {
        // Pengaman ekstra: kapan pun stok umpan terpilih habis (<= 0), langsung otomatis kembali ke Tanpa Umpan!
        if (Selected != BaitType.None && Count(Selected) <= 0)
        {
            Selected = BaitType.None;
            OnChanged?.Invoke();
        }

        if (PauseMenu.IsPaused) return; // saat pause, input diabaikan
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb.digit1Key.wasPressedThisFrame) Select(BaitType.None);
        if (kb.digit2Key.wasPressedThisFrame) Select(BaitType.Merah);
    }

    public int Count(BaitType type) => type == BaitType.None ? 0 : counts[(int)type];

    public void Select(BaitType type)
    {
        if (!CanChange) return;
        // Umpan Kuning dihilangkan (diganti indikator stack buff Umpan Hidup) — hanya Tanpa & Merah!
        if (type == BaitType.Kuning) return;
        if (type != BaitType.None && Count(type) <= 0) return; // stok habis
        Selected = type;
        OnChanged?.Invoke();
    }

    public void Add(BaitType type, int amount)
    {
        if (type == BaitType.None) return;
        counts[(int)type] += amount;
        OnChanged?.Invoke();
    }

    // Dipanggil BiteSystem saat pelampung jatuh: pakai satu umpan yang dipilih.
    // Mengembalikan umpan yang terpakai. Kalau stoknya jadi habis, pilihan kembali ke "tanpa umpan".
    public BaitType UseSelected()
    {
        BaitType used = Selected;
        if (used == BaitType.None) return used;
        if (counts[(int)used] <= 0)
        {
            Selected = BaitType.None;
            OnChanged?.Invoke();
            return BaitType.None;
        }

        counts[(int)used] = Mathf.Max(0, counts[(int)used] - 1);
        if (counts[(int)used] <= 0) Selected = BaitType.None;
        OnChanged?.Invoke();
        return used;
    }

    // Apakah ikan tier ini tertarik pada umpan tersebut?
    public bool Attracts(BaitType type, int tier)
    {
        switch (type)
        {
            case BaitType.Merah: return tier >= merahTiers.x && tier <= merahTiers.y;
            case BaitType.Kuning: return tier >= kuningTiers.x && tier <= kuningTiers.y;
            default: return true; // tanpa umpan: semua tier
        }
    }

    // Untuk "Ulangi hari ini".
    public int[] GetCounts() => (int[])counts.Clone();

    public void SetCounts(int[] saved)
    {
        Array.Copy(saved, counts, counts.Length);
        if (Selected != BaitType.None && Count(Selected) <= 0) Selected = BaitType.None;
        OnChanged?.Invoke();
    }
}
