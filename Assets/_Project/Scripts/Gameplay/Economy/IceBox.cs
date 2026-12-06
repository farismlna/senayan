using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Box es berbentuk grid. Tiap ikan menempati kotak sesuai ukurannya (FishData.BoxShape) dan bisa diputar 90 derajat.
// Ikan baru otomatis ditaruh di tempat kosong pertama. Kalau tidak muat, ikan itu jadi "ikan baru" (Pending)
// dan box es terbuka: pemain menata ulang atau membuang ikan lain. Menutup box = ikan baru dilepas.
// Posisi ikan: Cell = kotak kiri-atas (x ke kanan, y ke bawah).
public class IceBox : MonoBehaviour
{
    [Header("Referensi")]
    [Tooltip("Sumber ikan yang didapat")]
    [SerializeField] private BiteSystem bite;
    [Tooltip("Untuk menahan lemparan saat box es dibuka")]
    [SerializeField] private CastController cast;
    [Tooltip("Box es boleh dibuka di laut (saat tidak memancing) atau di dermaga")]
    [SerializeField] private LocationController location;

    [Header("Ukuran Grid (upgrade)")]
    [SerializeField, Range(1, 3)] private int level = 1;
    [Tooltip("Lebar x tinggi grid per level box es. Elemen 0 = level 1")]
    [SerializeField] private Vector2Int[] gridPerLevel = { new Vector2Int(4, 3), new Vector2Int(5, 4), new Vector2Int(6, 4) };

    [Header("Tombol")]
    [Tooltip("Tombol buka/tutup box es. Esc juga menutup")]
    [SerializeField] private Key toggleKey = Key.I;

    private readonly List<CaughtFish> items = new List<CaughtFish>();

    public IReadOnlyList<CaughtFish> Items => items;
    // Ikan yang baru didapat tapi belum muat. Null kalau tidak ada.
    public CaughtFish Pending { get; private set; }
    public bool IsOpen { get; private set; }
    public Vector2Int GridSize => gridPerLevel[Mathf.Clamp(level - 1, 0, gridPerLevel.Length - 1)];
    public int Capacity => GridSize.x * GridSize.y;
    public bool CanOpen => !DayCycle.IsTimeUpGlobal && cast.State == CastController.CastState.Idle && (cast.CanCast || location.IsAtDock);

    public int UsedSlots
    {
        get
        {
            int used = 0;
            foreach (CaughtFish fish in items) used += fish.Slots;
            return used;
        }
    }

    // Total harga semua isi box es sekarang.
    public int TotalValue
    {
        get
        {
            int total = 0;
            foreach (CaughtFish fish in items) total += fish.Price;
            return total;
        }
    }

    // Dikirim setiap isi atau susunan box es berubah (UI mendengarkan ini).
    public event Action OnChanged;
    // Dikirim kalau ikan baru dilepas karena tidak muat.
    public event Action<CaughtFish> OnFishRejected;
    // Dikirim saat box es dibuka (true) atau ditutup (false).
    public event Action<bool> OnOpenChanged;

    private void OnEnable()
    {
        bite.OnFishCaught += HandleFishCaught;
    }

    private void OnDisable()
    {
        bite.OnFishCaught -= HandleFishCaught;
    }

    private void Update()
    {
        if (PauseMenu.IsPaused || Tutorial.IsFreezing) return; // saat pause / dialog tutorial, input diabaikan
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb[toggleKey].wasPressedThisFrame)
        {
            if (IsOpen) Close();
            else Open();
        }
        else if (IsOpen && kb.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    public void Open()
    {
        if (IsOpen || !CanOpen) return;
        SetOpen(true);
    }

    // Tutup box es. Ikan baru yang belum ditaruh ikut dilepas.
    public void Close()
    {
        if (!IsOpen) return;
        if (Pending != null) RejectPending();
        SetOpen(false);
    }

    private void SetOpen(bool open)
    {
        IsOpen = open;
        cast.BlockedByMenu = open;
        OnOpenChanged?.Invoke(open);
    }

    private void HandleFishCaught(FishData fish, float weight)
    {
        var caught = new CaughtFish(fish, weight);

        if (TryPlaceAnywhere(caught))
        {
            items.Add(caught);
            Debug.Log($"{fish.fishName} masuk box es ({UsedSlots}/{Capacity})");
            OnChanged?.Invoke();
            return;
        }

        // Tidak muat: box es dibuka, pemain yang memutuskan.
        if (Pending != null) RejectPending();
        Pending = caught;
        Debug.Log($"Box es penuh! {fish.fishName} belum muat. Tata ulang atau buang ikan lain.");
        OnChanged?.Invoke();
        if (!IsOpen) SetOpen(true);
    }

    private void RejectPending()
    {
        CaughtFish lost = Pending;
        Pending = null;
        Debug.Log($"{lost.Fish.fishName} dilepas karena tidak muat.");
        OnFishRejected?.Invoke(lost);
        OnChanged?.Invoke();
    }

    // Bisa ditaruh di sini? (masih di dalam grid dan tidak menimpa ikan lain)
    public bool CanPlace(CaughtFish fish, Vector2Int cell, bool rotated)
    {
        Vector2Int size = fish.GetSize(rotated);
        if (cell.x < 0 || cell.y < 0 || cell.x + size.x > GridSize.x || cell.y + size.y > GridSize.y) return false;

        foreach (CaughtFish other in items)
        {
            if (other == fish) continue;
            bool overlapX = cell.x < other.Cell.x + other.Size.x && other.Cell.x < cell.x + size.x;
            bool overlapY = cell.y < other.Cell.y + other.Size.y && other.Cell.y < cell.y + size.y;
            if (overlapX && overlapY) return false;
        }
        return true;
    }

    // Ikan di kotak ini (null kalau kosong). Dipakai UI untuk tahu ikan mana yang diklik.
    public CaughtFish GetFishAt(Vector2Int cell)
    {
        foreach (CaughtFish fish in items)
        {
            if (cell.x >= fish.Cell.x && cell.x < fish.Cell.x + fish.Size.x &&
                cell.y >= fish.Cell.y && cell.y < fish.Cell.y + fish.Size.y)
                return fish;
        }
        return null;
    }

    // Pindahkan ikan (dari grid atau ikan baru) ke posisi ini. false kalau tidak bisa.
    public bool TryMove(CaughtFish fish, Vector2Int cell, bool rotated)
    {
        if (!CanPlace(fish, cell, rotated)) return false;

        fish.Cell = cell;
        fish.Rotated = rotated;
        if (fish == Pending)
        {
            Pending = null;
            items.Add(fish);
        }
        OnChanged?.Invoke();
        return true;
    }

    // Buang ikan (dari grid atau ikan baru) ke laut.
    public void Discard(CaughtFish fish)
    {
        if (fish == Pending) Pending = null;
        else if (!items.Remove(fish)) return;

        Debug.Log($"{fish.Fish.fishName} dibuang.");
        OnChanged?.Invoke();
    }

    // Susun ulang otomatis: ikan terbesar dulu, masing-masing di tempat kosong pertama.
    // Ikan baru ikut dicoba. Kalau susunan baru gagal, susunan lama dipakai lagi.
    public void AutoArrange()
    {
        var withPending = new List<CaughtFish>(items);
        if (Pending != null) withPending.Add(Pending);

        if (Pack(withPending)) Pending = null;
        else Pack(new List<CaughtFish>(items));
        OnChanged?.Invoke();
    }

    private bool Pack(List<CaughtFish> fishes)
    {
        // Simpan susunan lama untuk jaga-jaga.
        var before = new List<CaughtFish>(items);
        var oldCells = new Dictionary<CaughtFish, Vector2Int>();
        var oldRotated = new Dictionary<CaughtFish, bool>();
        foreach (CaughtFish fish in fishes)
        {
            oldCells[fish] = fish.Cell;
            oldRotated[fish] = fish.Rotated;
        }

        fishes.Sort((a, b) => b.Slots.CompareTo(a.Slots));
        items.Clear();
        foreach (CaughtFish fish in fishes)
        {
            if (TryPlaceAnywhere(fish))
            {
                items.Add(fish);
                continue;
            }

            // Gagal: kembalikan susunan lama.
            foreach (CaughtFish f in fishes)
            {
                f.Cell = oldCells[f];
                f.Rotated = oldRotated[f];
            }
            items.Clear();
            items.AddRange(before);
            return false;
        }
        return true;
    }

    // Cari tempat kosong pertama (baris demi baris, coba tidak diputar lalu diputar).
    // Hanya mengatur Cell/Rotated, tidak memasukkan ke daftar isi.
    private bool TryPlaceAnywhere(CaughtFish fish)
    {
        for (int y = 0; y < GridSize.y; y++)
        {
            for (int x = 0; x < GridSize.x; x++)
            {
                var cell = new Vector2Int(x, y);
                if (CanPlace(fish, cell, false)) { fish.Cell = cell; fish.Rotated = false; return true; }
                if (CanPlace(fish, cell, true)) { fish.Cell = cell; fish.Rotated = true; return true; }
            }
        }
        return false;
    }

    // Ambil semua isi box es (dipakai saat menjual). Box es jadi kosong dan tertutup.
    public List<CaughtFish> TakeAll()
    {
        var all = new List<CaughtFish>(items);
        items.Clear();
        Pending = null;
        if (IsOpen) SetOpen(false);
        OnChanged?.Invoke();
        return all;
    }

    // Dipanggil toko saat upgrade box es. Grid hanya membesar, jadi susunan lama tetap sah.
    public void SetLevel(int newLevel)
    {
        level = Mathf.Clamp(newLevel, 1, gridPerLevel.Length);
        OnChanged?.Invoke();
    }
}
