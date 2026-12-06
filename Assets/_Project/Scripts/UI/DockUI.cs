using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Panel dermaga (jual ikan, kembali melaut) dan layar "sedang berlayar".
// Hanya MEMBACA LocationController/FishMarket/IceBox dan memanggil aksinya lewat tombol.
public class DockUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private LocationController location;
    [SerializeField] private FishMarket market;
    [SerializeField] private IceBox iceBox;

    [Header("Panel Dermaga")]
    [Tooltip("CanvasGroup panel dermaga, tampil hanya saat di dermaga")]
    [SerializeField] private CanvasGroup dockGroup;
    [SerializeField] private Button sellButton;
    [SerializeField] private Button sailButton;
    [Tooltip("Info isi box es: jumlah tangkapan dan perkiraan harga")]
    [SerializeField] private Text infoText;

    [Header("Layar Berlayar (Mini-Cutscene)")]
    [Tooltip("CanvasGroup layar berlayar")]
    [SerializeField] private CanvasGroup travelGroup;
    [Tooltip("Isi bar perjalanan (Pivot X harus 0)")]
    [SerializeField] private RectTransform travelFill;
    [Tooltip("(Opsional) Judul arah perjalanan, misal 'BERLAYAR KE DERMAGA...'")]
    [SerializeField] private Text travelTitleText;
    [Tooltip("(Opsional) Induk perahu + nelayan yang melaju & terombang-ambing ombak")]
    [SerializeField] private RectTransform travelBoat;
    [Tooltip("(Opsional) Awan parallax 1 & 2")]
    [SerializeField] private RectTransform travelCloud1;
    [SerializeField] private RectTransform travelCloud2;
    [Tooltip("(Opsional) Lapisan ombak bergerak")]
    [SerializeField] private RectTransform travelWaveFront;

    private Text sailLabel;
    private string defaultSailText = "MELAUT";
    private float boatBaseY;
    private float boatBaseScaleX = 1f;

    private void Awake()
    {
        if (sailButton != null)
        {
            sailLabel = sailButton.GetComponentInChildren<Text>(true);
            if (sailLabel != null && !string.IsNullOrWhiteSpace(sailLabel.text))
                defaultSailText = sailLabel.text;
        }
        if (travelBoat != null)
        {
            boatBaseY = travelBoat.anchoredPosition.y;
            boatBaseScaleX = Mathf.Abs(travelBoat.localScale.x);
            if (boatBaseScaleX < 0.01f) boatBaseScaleX = 1f;
        }
    }

    private void OnEnable()
    {
        sellButton.onClick.AddListener(market.SellAll);
        sailButton.onClick.AddListener(location.GoToSea);
        market.OnSold += HandleSold;
    }

    private void OnDisable()
    {
        sellButton.onClick.RemoveListener(market.SellAll);
        sailButton.onClick.RemoveListener(location.GoToSea);
        market.OnSold -= HandleSold;
    }

    private void Update()
    {
        bool atDock = location.IsAtDock;
        SetVisible(dockGroup, atDock);
        if (atDock)
        {
            sellButton.interactable = market.CanSell;
            infoText.text = $"{iceBox.Items.Count} tangkapan\n{MoneyFormat.ToRupiah(iceBox.TotalValue)}";
            if (sailButton != null) sailButton.interactable = location.CanGoToSea;
            if (sailLabel != null)
                sailLabel.text = location.BlockedByMagrib ? "SUDAH MAU MAGRIB" : defaultSailText;
        }

        bool traveling = location.Current == LocationController.Place.Traveling;
        SetVisible(travelGroup, traveling);
        if (traveling)
        {
            float p = location.TravelProgress01;
            travelFill.localScale = new Vector3(p, 1f, 1f);
            UpdateTravelCutscene(p);
        }
    }

    private void UpdateTravelCutscene(float progress01)
    {
        bool toDock = location.TravelDestination == LocationController.Place.Dock;

        if (travelTitleText != null)
        {
            string zoneName = location.CurrentZone == FishData.Zone.Laut ? "ZONA LAUT" : "ZONA PANTAI";
            travelTitleText.text = toDock
                ? "BERLAYAR PULANG KE DERMAGA..."
                : $"BERLAYAR MENUJU {zoneName}...";
        }

        float dir = toDock ? -1f : 1f;
        if (travelBoat != null)
        {
            float x = Mathf.Lerp(-540f * dir, 540f * dir, progress01);
            float bob = Mathf.Sin(Time.time * 4.4f) * 14f;
            float tilt = Mathf.Sin(Time.time * 3.1f) * 4.5f;
            travelBoat.anchoredPosition = new Vector2(x, boatBaseY + bob);
            travelBoat.localRotation = Quaternion.Euler(0f, 0f, tilt);
            Vector3 s = travelBoat.localScale;
            travelBoat.localScale = new Vector3(boatBaseScaleX * dir, s.y, s.z);
        }

        if (travelCloud1 != null)
            travelCloud1.anchoredPosition = new Vector2(Mathf.Lerp(320f * dir, -320f * dir, progress01), travelCloud1.anchoredPosition.y);
        if (travelCloud2 != null)
            travelCloud2.anchoredPosition = new Vector2(Mathf.Lerp(-160f * dir, -640f * dir, progress01), travelCloud2.anchoredPosition.y);
        if (travelWaveFront != null)
            travelWaveFront.anchoredPosition = new Vector2(Mathf.Sin(Time.time * 2.4f) * 48f * -dir, travelWaveFront.anchoredPosition.y);
    }

    private void HandleSold(int count, int total)
    {
        infoText.transform.DOKill(true);
        infoText.transform.DOPunchScale(Vector3.one * 0.25f, 0.3f, 6).SetLink(infoText.gameObject);
    }

    // Tampil/sembunyi panel tanpa mematikan GameObject (supaya Update tetap jalan).
    private static void SetVisible(CanvasGroup group, bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }
}
