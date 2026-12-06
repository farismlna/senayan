using UnityEngine;

// Menggambar senar lurus dari ujung joran ke pelampung dengan LineRenderer.
// Senar hanya terlihat saat pelampung terlihat.
[RequireComponent(typeof(LineRenderer))]
public class FishingLine : MonoBehaviour
{
    [Header("Referensi")]
    [Tooltip("Ujung joran (sama dengan Rod Tip di CastController)")]
    [SerializeField] private Transform rodTip;
    [SerializeField] private Bobber bobber;
    [Tooltip("Titik kait senar di pelampung, dihitung dari pivot pelampung (satuan lokal, ikut skala pelampung). " +
             "(0, 0.255) = cincin hitam kecil di atas bola Prop_Pelampung")]
    [SerializeField] private Vector2 bobberAttach = new Vector2(0f, 0.255f);

    private LineRenderer line;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
    }

    // LateUpdate: dijalankan setelah tween menggerakkan pelampung, jadi senar tidak telat satu frame.
    private void LateUpdate()
    {
        line.enabled = bobber.IsVisible;
        if (!line.enabled) return;

        line.SetPosition(0, rodTip.position);
        // TransformPoint: titik kait ikut posisi, skala (jauh/dekat), dan goyangan pelampung.
        line.SetPosition(1, bobber.transform.TransformPoint(bobberAttach));
    }
}
