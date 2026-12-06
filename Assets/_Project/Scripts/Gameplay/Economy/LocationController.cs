using System;
using System.Collections;
using UnityEngine;

// Mengatur posisi pemain: di laut (memancing), sedang berlayar, atau di dermaga (jual dan toko).
// Laut punya 2 zona: Pantai dan Laut. Zona Laut terkunci sampai dibuka di toko.
// Berlayar butuh waktu, dan selama tidak di laut pemain tidak bisa melempar.
public class LocationController : MonoBehaviour
{
    public enum Place { Sea, Traveling, Dock }

    [Header("Referensi")]
    [SerializeField] private CastController cast;
    [Tooltip("Diberi tahu zona sekarang, supaya ikan yang muncul sesuai zona")]
    [SerializeField] private BiteSystem bite;
    [Tooltip("Untuk mencegah transisi dermaga/laut saat sudah mau magrib")]
    [SerializeField] private DayCycle dayCycle;

    [Header("Perjalanan")]
    [Tooltip("Lama perjalanan laut <-> dermaga (detik)")]
    [SerializeField] private float travelTime = 8f;
    [Tooltip("Lama perjalanan pindah zona Pantai <-> Laut (detik)")]
    [SerializeField] private float zoneTravelTime = 5f;

    [Header("Zona")]
    [SerializeField] private FishData.Zone startZone = FishData.Zone.Pantai;

    public Place Current { get; private set; } = Place.Sea;
    public Place TravelDestination { get; private set; } = Place.Sea;
    public bool IsAtDock => Current == Place.Dock;
    public float TravelProgress01 { get; private set; }   // 0 sampai 1 selama berlayar
    public FishData.Zone CurrentZone { get; private set; }
    public bool LautUnlocked { get; private set; }

    // Cegah transisi tempat saat sudah memasuki peringatan magrib atau sisa waktu tidak cukup untuk berlayar!
    public bool BlockedByMagrib => dayCycle != null
        && (dayCycle.Current != DayCycle.Phase.Playing
            || dayCycle.ClockHour >= dayCycle.WarningHour
            || dayCycle.TimeLeft <= travelTime + 10f);

    // Boleh ke dermaga hanya saat di laut, kail tidak sedang di air, dan belum mau magrib.
    public bool CanGoToDock => Current == Place.Sea && cast.State == CastController.CastState.Idle && !BlockedByMagrib;
    // Boleh melaut dari dermaga hanya saat di dermaga dan belum mau magrib.
    public bool CanGoToSea => Current == Place.Dock && !BlockedByMagrib;
    // Dinyalakan DayCycle kalau memakai sistem level: zona ditentukan level, tidak bisa pindah sendiri.
    public bool ZoneLocked { get; set; }
    // Pindah zona: syaratnya sama dengan ke dermaga, dan Zona Laut harus sudah dibuka.
    public bool CanSwitchZone => !ZoneLocked && CanGoToDock && (CurrentZone == FishData.Zone.Laut || LautUnlocked);

    public event Action<Place> OnPlaceChanged;
    public event Action<FishData.Zone> OnZoneChanged;

    private void Awake()
    {
        if (dayCycle == null) dayCycle = FindFirstObjectByType<DayCycle>();
    }

    private void Start()
    {
        SetZone(startZone);
    }

    public void GoToDock()
    {
        if (!CanGoToDock) return;
        StartCoroutine(Travel(Place.Dock, travelTime, CurrentZone));
    }

    // Dari dermaga kembali ke zona terakhir.
    public void GoToSea()
    {
        if (!CanGoToSea) return;
        StartCoroutine(Travel(Place.Sea, travelTime, CurrentZone));
    }

    public void SwitchZone()
    {
        if (!CanSwitchZone) return;
        FishData.Zone other = CurrentZone == FishData.Zone.Pantai ? FishData.Zone.Laut : FishData.Zone.Pantai;
        StartCoroutine(Travel(Place.Sea, zoneTravelTime, other));
    }

    // Dipanggil toko saat Zona Laut dibeli.
    public void UnlockLaut()
    {
        LautUnlocked = true;
        Debug.Log("Zona Laut terbuka!");
    }

    // Untuk "Ulangi hari ini".
    public void SetLautUnlocked(bool unlocked) => LautUnlocked = unlocked;

    // Pindah langsung tanpa berlayar (dipakai saat magrib dan awal hari).
    public void SetPlaceInstant(Place place)
    {
        StopAllCoroutines();
        cast.CanCast = place == Place.Sea;
        SetPlace(place);
    }

    // Ganti zona langsung (awal game dan "Ulangi hari ini").
    public void SetZone(FishData.Zone zone)
    {
        CurrentZone = zone;
        bite.SetZone(zone);
        Debug.Log($"Zona: {zone}");
        OnZoneChanged?.Invoke(zone);
    }

    private IEnumerator Travel(Place destination, float duration, FishData.Zone zone)
    {
        TravelDestination = destination;
        SetPlace(Place.Traveling);
        cast.CanCast = false;

        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.deltaTime;
            TravelProgress01 = Mathf.Clamp01(timer / duration);
            yield return null;
        }

        if (zone != CurrentZone) SetZone(zone);
        cast.CanCast = destination == Place.Sea;
        SetPlace(destination);
    }

    private void SetPlace(Place place)
    {
        Current = place;
        TravelProgress01 = 0f;
        Debug.Log($"Lokasi: {place}");
        OnPlaceChanged?.Invoke(place);
    }
}
