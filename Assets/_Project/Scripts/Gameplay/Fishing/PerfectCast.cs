using System;
using UnityEngine;

// "Lempar Pas": di dalam air ada satu titik ramai (kedalaman tertentu, dalam jangkauan Joran).
// Kalau pelampung dilempar tepat di sekitar titik itu, ikan datang lebih cepat dan pasti menyambar.
// Titik ramai pindah setiap kali dapat tangkapan dan saat pindah zona, jadi pemain harus membidik lagi.
// Hanya MENDENGAR CastController/BiteSystem/LocationController, lalu memberi tahu BiteSystem.
public class PerfectCast : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private CastController cast;
    [SerializeField] private BiteSystem bite;
    [Tooltip("(Opsional) Supaya titik ramai pindah saat pindah zona")]
    [SerializeField] private LocationController location;

    [Header("Pengaturan")]
    [Tooltip("Lebar titik ramai, dalam kedalaman 0-1 (0.06 = sekitar 1,5 m dari 25 m) ke atas dan ke bawah")]
    [SerializeField, Range(0.01f, 0.2f)] private float tolerance = 0.06f;
    [Tooltip("Titik ramai tidak muncul lebih dangkal dari ini (0-1)")]
    [SerializeField, Range(0f, 0.5f)] private float minSpot = 0.1f;

    // Kedalaman titik ramai (0-1). Dibaca panel kedalaman untuk menampilkan penandanya.
    public float SweetSpot01 { get; private set; }
    public float Tolerance01 => tolerance;
    // Lemparan terakhir pas atau tidak.
    public bool LastCastPerfect { get; private set; }

    // Dikirim saat lemparan pas. Isi: kedalaman dalam meter (untuk teks "PAS! 18 m").
    public event Action<float> OnPerfect;

    private void OnEnable()
    {
        cast.OnCast += HandleCast;
        bite.OnFishCaught += HandleCaught;
        if (location != null) location.OnZoneChanged += HandleZoneChanged;
    }

    private void OnDisable()
    {
        cast.OnCast -= HandleCast;
        bite.OnFishCaught -= HandleCaught;
        if (location != null) location.OnZoneChanged -= HandleZoneChanged;
    }

    private void Start()
    {
        Reroll();
    }

    private void Update()
    {
        // Jaga-jaga: titik ramai harus selalu dalam jangkauan Joran sekarang.
        if (SweetSpot01 > cast.MaxDepth) Reroll();
    }

    private void HandleCast()
    {
        // OnCast dikirim saat Spasi dilepas; kedalaman lemparan sudah diketahui.
        LastCastPerfect = Mathf.Abs(cast.CurrentDepth - SweetSpot01) <= tolerance;
        bite.SetFastBite(LastCastPerfect);
        if (!LastCastPerfect) return;

        Debug.Log($"Lempar pas! {cast.CurrentDepth * cast.SeaDepthMeters:0} m");
        OnPerfect?.Invoke(cast.CurrentDepth * cast.SeaDepthMeters);
    }

    private void HandleCaught(FishData fish, float weight) => Reroll();
    private void HandleZoneChanged(FishData.Zone zone) => Reroll();

    // Pilih titik ramai baru secara acak di dalam jangkauan Joran.
    private void Reroll()
    {
        float max = Mathf.Max(minSpot, cast.MaxDepth - tolerance);
        SweetSpot01 = UnityEngine.Random.Range(minSpot, max);
    }
}
