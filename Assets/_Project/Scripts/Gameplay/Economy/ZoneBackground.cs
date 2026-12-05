using UnityEngine;

// Mengganti background sesuai zona: nyalakan objek zona yang aktif, matikan yang lain.
// Artist cukup menaruh sprite background ke dalam objek Env_Pantai / Env_Laut.
public class ZoneBackground : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private LocationController location;

    [Header("Objek Background per Zona")]
    [SerializeField] private GameObject pantaiRoot;
    [SerializeField] private GameObject lautRoot;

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
    }
}
