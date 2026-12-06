using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Fase terakhir menarik ikan ("ultimatum"): setelah bar tarik penuh, not meluncur ke lingkaran target.
// Tekan Spasi saat not masuk lingkaran. Jumlah not = baseNotes + tier ikan. Boleh meleset sebanyak maxMisses.
// Dimulai dan didengarkan oleh ReelMinigame.
public class RhythmFinish : MonoBehaviour
{
    public enum NoteState { Pending, Hit, Missed }

    // Satu not: kapan harus ditekan, apakah termasuk pola rapat (burst/spam), dan hasilnya.
    public class Note
    {
        public float time;          // detik sejak fase dimulai, saat not tepat di lingkaran
        public bool isBurst;        // true = bagian dari ketukan cepat (2x, 3x, atau full spam Zona Laut)
        public NoteState state;
    }

    [Header("Jumlah Not (Zona Pantai)")]
    [Tooltip("Jumlah not Pantai = angka ini + tier ikan (tier 1 = 4 not, tier 4 = 7 not)")]
    [SerializeField] private int baseNotes = 3;
    [Tooltip("Boleh meleset berapa not. Lebih dari ini = gagal")]
    [SerializeField] private int maxMisses = 1;

    [Header("Waktu (Zona Pantai)")]
    [Tooltip("Lama not meluncur dari ujung jalur sampai lingkaran (detik)")]
    [SerializeField] private float travelTime = 1f;
    [Tooltip("Jarak antar not Pantai (detik), per tier ikan. Elemen 0 = tier 1. Makin besar ikan makin rapat")]
    [SerializeField] private float[] intervalPerTier = { 0.75f, 0.65f, 0.55f, 0.5f };
    [Tooltip("Toleransi tekan Pantai (detik) sebelum/sesudah not tepat di lingkaran")]
    [SerializeField] private float hitWindow = 0.15f;
    [Tooltip("Input diabaikan selama ini di awal fase, supaya tombol terakhir fase bar tidak ikut terhitung")]
    [SerializeField] private float inputDelay = 0.3f;

    [Header("Kesulitan Khusus Zona Laut")]
    [Tooltip("Lama not meluncur di Zona Laut (lebih cepat dari Pantai)")]
    [SerializeField] private float lautTravelTime = 0.82f;
    [Tooltip("Toleransi tekan di Zona Laut (lebih ketat dari Pantai)")]
    [SerializeField] private float lautHitWindow = 0.125f;

    public bool IsActive { get; private set; }
    public float Clock { get; private set; }          // detik sejak fase dimulai
    public float TravelTime => activeTravelTime;
    public Note[] Notes { get; private set; } = new Note[0];
    public int Misses { get; private set; }
    public int MaxMisses => maxMisses;

    private float activeTravelTime = 1f;
    private float activeHitWindow = 0.15f;

    public event Action OnStarted;
    public event Action<bool> OnNoteResult;   // true = kena, false = meleset
    public event Action OnSuccess;
    public event Action OnFailed;

    public void Begin(int tier, FishData.Zone zone = FishData.Zone.Pantai)
    {
        if (zone == FishData.Zone.Laut)
        {
            activeTravelTime = lautTravelTime;
            activeHitWindow = lautHitWindow;
            Notes = BuildLautPattern(tier);
        }
        else
        {
            // Zona Pantai tetap konsisten & ramah seperti semula.
            activeTravelTime = travelTime;
            activeHitWindow = hitWindow;
            int count = baseNotes + tier;
            float interval = intervalPerTier[Mathf.Clamp(tier - 1, 0, intervalPerTier.Length - 1)];
            Notes = new Note[count];
            for (int i = 0; i < count; i++)
                Notes[i] = new Note { time = activeTravelTime + i * interval, isBurst = false, state = NoteState.Pending };
        }

        Clock = 0f;
        Misses = 0;
        IsActive = true;
        Debug.Log($"Fase rhythm ({zone} T{tier})! {Notes.Length} not, boleh meleset {maxMisses}");
        OnStarted?.Invoke();
    }

    // Pola ritme Zona Laut berubah-ubah tiap tarikan: kombinasi 2x berturut, 3x berturut, hingga full spam rush!
    private Note[] BuildLautPattern(int tier)
    {
        float[] gaps;
        switch (Mathf.Clamp(tier, 1, 4))
        {
            case 1: // Tongkol (6 not): double-tap & triple burst ringan
                gaps = UnityEngine.Random.Range(0, 2) == 0
                    ? new[] { 0.25f, 0.64f, 0.25f, 0.64f, 0.25f }          // 2x — 2x — 2x
                    : new[] { 0.58f, 0.24f, 0.24f, 0.62f, 0.25f };         // 1 — 3x — 2x
                break;

            case 2: // Cakalang (7 not): campuran 2x, 3x, dan mini-spam 5x
                int p2 = UnityEngine.Random.Range(0, 3);
                gaps = p2 == 0
                    ? new[] { 0.23f, 0.60f, 0.22f, 0.22f, 0.62f, 0.23f }   // 2x — 3x — 2x
                    : p2 == 1
                        ? new[] { 0.22f, 0.22f, 0.56f, 0.54f, 0.22f, 0.22f } // 3x — 1 — 3x
                        : new[] { 0.22f, 0.22f, 0.22f, 0.22f, 0.64f, 0.23f }; // 5x spam — 2x
                break;

            case 3: // Tenggiri (8-9 not): triple-double combo atau 6x spam rush
                int p3 = UnityEngine.Random.Range(0, 3);
                gaps = p3 == 0
                    ? new[] { 0.21f, 0.21f, 0.56f, 0.22f, 0.56f, 0.21f, 0.21f }             // 3x — 2x — 3x
                    : p3 == 1
                        ? new[] { 0.20f, 0.20f, 0.20f, 0.20f, 0.20f, 0.60f, 0.21f }         // 6x full spam — 2x
                        : new[] { 0.22f, 0.54f, 0.20f, 0.20f, 0.20f, 0.58f, 0.20f, 0.20f }; // 2x — 4x spam — 3x
                break;

            default: // Tuna Sirip Kuning (10 not): full spam 7x, triple beruntun, & syncopated rush!
                int p4 = UnityEngine.Random.Range(0, 3);
                gaps = p4 == 0
                    ? new[] { 0.19f, 0.19f, 0.19f, 0.19f, 0.19f, 0.19f, 0.58f, 0.20f, 0.20f } // 7x full spam — 3x finisher
                    : p4 == 1
                        ? new[] { 0.20f, 0.20f, 0.50f, 0.20f, 0.20f, 0.52f, 0.19f, 0.19f, 0.19f } // 3x — 3x — 4x spam
                        : new[] { 0.21f, 0.50f, 0.19f, 0.19f, 0.19f, 0.19f, 0.54f, 0.19f, 0.19f }; // 2x — 5x spam — 3x
                break;
        }

        int count = gaps.Length + 1;
        Note[] result = new Note[count];
        float t = activeTravelTime;
        for (int i = 0; i < count; i++)
        {
            bool tightPrev = i > 0 && gaps[i - 1] <= 0.27f;
            bool tightNext = i < gaps.Length && gaps[i] <= 0.27f;
            result[i] = new Note { time = t, isBurst = tightPrev || tightNext, state = NoteState.Pending };
            if (i < gaps.Length) t += gaps[i];
        }
        return result;
    }

    private void Update()
    {
        if (!IsActive) return;
        if (PauseMenu.IsPaused) return; // saat pause, input diabaikan
        Clock += Time.deltaTime;

        // Not yang sudah lewat lingkaran tanpa ditekan = meleset.
        foreach (Note note in Notes)
        {
            if (note.state == NoteState.Pending && Clock > note.time + activeHitWindow)
            {
                Resolve(note, false);
                if (!IsActive) return;
            }
        }

        Keyboard kb = Keyboard.current;
        if (Clock >= inputDelay && kb != null && kb.spaceKey.wasPressedThisFrame)
        {
            // Not terdekat yang belum ditekan. Kena kalau dalam toleransi, selain itu meleset
            // (supaya menekan Spasi terus-terusan tidak menguntungkan).
            Note nearest = NextPending();
            if (nearest != null) Resolve(nearest, Mathf.Abs(nearest.time - Clock) <= activeHitWindow);
            if (!IsActive) return;
        }

        if (NextPending() == null)
        {
            IsActive = false;
            Debug.Log("Rhythm berhasil!");
            OnSuccess?.Invoke();
        }
    }

    private void Resolve(Note note, bool hit)
    {
        note.state = hit ? NoteState.Hit : NoteState.Missed;
        OnNoteResult?.Invoke(hit);
        if (hit) return;

        Misses++;
        if (Misses > maxMisses)
        {
            IsActive = false;
            Debug.Log("Rhythm gagal, ikan melawan lagi!");
            OnFailed?.Invoke();
        }
    }

    private Note NextPending()
    {
        foreach (Note note in Notes)
            if (note.state == NoteState.Pending) return note;
        return null;
    }
}
