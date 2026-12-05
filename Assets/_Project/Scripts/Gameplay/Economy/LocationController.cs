using System;
using System.Collections;
using UnityEngine;

// Mengatur posisi pemain: di laut (memancing), sedang berlayar, atau di dermaga (jual dan toko).
// Berlayar butuh waktu, dan selama tidak di laut pemain tidak bisa melempar.
public class LocationController : MonoBehaviour
{
    public enum Place { Sea, Traveling, Dock }

    [Header("Referensi")]
    [SerializeField] private CastController cast;

    [Header("Perjalanan")]
    [Tooltip("Lama perjalanan laut <-> dermaga (detik)")]
    [SerializeField] private float travelTime = 8f;

    public Place Current { get; private set; } = Place.Sea;
    public bool IsAtDock => Current == Place.Dock;
    public float TravelProgress01 { get; private set; }   // 0 sampai 1 selama berlayar

    // Boleh ke dermaga hanya saat di laut dan kail tidak sedang di air.
    public bool CanGoToDock => Current == Place.Sea && cast.State == CastController.CastState.Idle;

    public event Action<Place> OnPlaceChanged;

    public void GoToDock()
    {
        if (!CanGoToDock) return;
        StartCoroutine(Travel(Place.Dock));
    }

    public void GoToSea()
    {
        if (Current != Place.Dock) return;
        StartCoroutine(Travel(Place.Sea));
    }

    // Pindah langsung tanpa berlayar (dipakai saat magrib dan awal hari).
    public void SetPlaceInstant(Place place)
    {
        StopAllCoroutines();
        cast.CanCast = place == Place.Sea;
        SetPlace(place);
    }

    private IEnumerator Travel(Place destination)
    {
        SetPlace(Place.Traveling);
        cast.CanCast = false;

        float timer = 0f;
        while (timer < travelTime)
        {
            timer += Time.deltaTime;
            TravelProgress01 = Mathf.Clamp01(timer / travelTime);
            yield return null;
        }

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
