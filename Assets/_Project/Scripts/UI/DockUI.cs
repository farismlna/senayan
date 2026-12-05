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

    [Header("Layar Berlayar")]
    [Tooltip("CanvasGroup layar gelap saat berlayar")]
    [SerializeField] private CanvasGroup travelGroup;
    [Tooltip("Isi bar perjalanan (Pivot X harus 0)")]
    [SerializeField] private RectTransform travelFill;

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
        }

        bool traveling = location.Current == LocationController.Place.Traveling;
        SetVisible(travelGroup, traveling);
        if (traveling) travelFill.localScale = new Vector3(location.TravelProgress01, 1f, 1f);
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
