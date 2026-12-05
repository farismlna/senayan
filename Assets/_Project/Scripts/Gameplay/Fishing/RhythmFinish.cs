using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Fase terakhir menarik ikan ("ultimatum"): setelah bar tarik penuh, not meluncur ke lingkaran target.
// Tekan Spasi saat not masuk lingkaran. Jumlah not = baseNotes + tier ikan. Boleh meleset sebanyak maxMisses.
// Dimulai dan didengarkan oleh ReelMinigame.
public class RhythmFinish : MonoBehaviour
{
    public enum NoteState { Pending, Hit, Missed }

    // Satu not: kapan harus ditekan dan hasilnya.
    public class Note
    {
        public float time;          // detik sejak fase dimulai, saat not tepat di lingkaran
        public NoteState state;
    }

    [Header("Jumlah Not")]
    [Tooltip("Jumlah not = angka ini + tier ikan (tier 1 = 4 not, tier 4 = 7 not)")]
    [SerializeField] private int baseNotes = 3;
    [Tooltip("Boleh meleset berapa not. Lebih dari ini = gagal")]
    [SerializeField] private int maxMisses = 1;

    [Header("Waktu")]
    [Tooltip("Lama not meluncur dari ujung jalur sampai lingkaran (detik)")]
    [SerializeField] private float travelTime = 1f;
    [Tooltip("Jarak antar not (detik), per tier ikan. Elemen 0 = tier 1. Makin besar ikan makin rapat")]
    [SerializeField] private float[] intervalPerTier = { 0.75f, 0.65f, 0.55f, 0.5f };
    [Tooltip("Toleransi tekan (detik) sebelum/sesudah not tepat di lingkaran")]
    [SerializeField] private float hitWindow = 0.15f;
    [Tooltip("Input diabaikan selama ini di awal fase, supaya tombol terakhir fase bar tidak ikut terhitung")]
    [SerializeField] private float inputDelay = 0.3f;

    public bool IsActive { get; private set; }
    public float Clock { get; private set; }          // detik sejak fase dimulai
    public float TravelTime => travelTime;
    public Note[] Notes { get; private set; } = new Note[0];
    public int Misses { get; private set; }
    public int MaxMisses => maxMisses;

    public event Action OnStarted;
    public event Action<bool> OnNoteResult;   // true = kena, false = meleset
    public event Action OnSuccess;
    public event Action OnFailed;

    public void Begin(int tier)
    {
        int count = baseNotes + tier;
        float interval = intervalPerTier[Mathf.Clamp(tier - 1, 0, intervalPerTier.Length - 1)];

        Notes = new Note[count];
        for (int i = 0; i < count; i++)
            Notes[i] = new Note { time = travelTime + i * interval, state = NoteState.Pending };

        Clock = 0f;
        Misses = 0;
        IsActive = true;
        Debug.Log($"Fase rhythm! {count} not, boleh meleset {maxMisses}");
        OnStarted?.Invoke();
    }

    private void Update()
    {
        if (!IsActive) return;
        if (PauseMenu.IsPaused) return; // saat pause, input diabaikan
        Clock += Time.deltaTime;

        // Not yang sudah lewat lingkaran tanpa ditekan = meleset.
        foreach (Note note in Notes)
        {
            if (note.state == NoteState.Pending && Clock > note.time + hitWindow)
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
            if (nearest != null) Resolve(nearest, Mathf.Abs(nearest.time - Clock) <= hitWindow);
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
