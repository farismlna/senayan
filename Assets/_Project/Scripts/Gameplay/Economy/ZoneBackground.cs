using UnityEngine;

// Mengganti background sesuai zona: nyalakan objek zona yang aktif, matikan yang lain.
// Artist cukup menaruh sprite background ke dalam objek Env_Pantai / Env_Laut.
// Opsional: objek yang posisinya beda per zona (nelayan, titik air) dipindah ke titik penanda zona itu.
public class ZoneBackground : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private LocationController location;

    [Header("Objek Background per Zona")]
    [SerializeField] private GameObject pantaiRoot;
    [SerializeField] private GameObject lautRoot;

    [Header("Posisi per Zona (opsional)")]
    [Tooltip("Objek yang dipindah saat ganti zona, misal Fisherman, NearWaterPoint, FarWaterPoint")]
    [SerializeField] private Transform[] movers;
    [Tooltip("Titik penanda di zona Pantai. Urutan sama dengan Movers")]
    [SerializeField] private Transform[] pantaiSpots;
    [Tooltip("Titik penanda di zona Laut. Urutan sama dengan Movers")]
    [SerializeField] private Transform[] lautSpots;

    private void OnEnable()
    {
        location.OnZoneChanged += HandleZoneChanged;
    }

    private void OnDisable()
    {
        location.OnZoneChanged -= HandleZoneChanged;
    }

    private void HandleZoneChanged(FishData.Zone zone)
    {
        pantaiRoot.SetActive(zone == FishData.Zone.Pantai);
        lautRoot.SetActive(zone == FishData.Zone.Laut);

        // Pindahkan nelayan dan titik air ke penanda zona baru.
        Transform[] spots = zone == FishData.Zone.Laut ? lautSpots : pantaiSpots;
        if (movers == null || spots == null) return;
        for (int i = 0; i < movers.Length && i < spots.Length; i++)
            if (movers[i] != null && spots[i] != null) movers[i].position = spots[i].position;
    }
}
