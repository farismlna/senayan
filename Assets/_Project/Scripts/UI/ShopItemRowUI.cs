using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Satu baris barang habis pakai di toko (umpan merah, set pancing) + kotak informasi kecil saat di-hover.
// Mirip ShopRowUI, tapi menampilkan jumlah yang dimiliki, bukan level.
public class ShopItemRowUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Sumber Data")]
    [SerializeField] private Shop shop;
    [SerializeField] private Shop.ItemType item;

    [Header("Tampilan")]
    [Tooltip("Jumlah yang dimiliki, misalnya \"x3\"")]
    [SerializeField] private Text ownedText;
    [SerializeField] private Button buyButton;
    [Tooltip("Teks di dalam tombol beli (harga)")]
    [SerializeField] private Text priceText;
    [Tooltip("Teks tombol kalau barang sekali beli sudah dibeli (placeholder, boleh diganti tim)")]
    [SerializeField] private string soldOutLabel = "TERBUKA";

    private void Awake()
    {
        Image bg = GetComponent<Image>();
        if (bg != null) bg.raycastTarget = true;
    }

    private void OnEnable()
    {
        buyButton.onClick.AddListener(HandleClick);
        shop.OnItemBought += HandleBought;
    }

    private void OnDisable()
    {
        buyButton.onClick.RemoveListener(HandleClick);
        shop.OnItemBought -= HandleBought;
        ShopTooltipUI.Hide(this);
    }

    private void Start()
    {
        // Zona Laut dibuka lewat upgrade Joran & Umpan Kuning diganti indikator buff Umpan Hidup: sembunyikan keduanya di toko!
        if (item == Shop.ItemType.ZonaLaut && shop.LautFromJoran) gameObject.SetActive(false);
        if (item == Shop.ItemType.UmpanKuning) gameObject.SetActive(false);
    }

    private void Update()
    {
        bool soldOut = shop.IsSoldOut(item);
        // Barang sekali beli (Zona Laut) tidak perlu menampilkan jumlah.
        ownedText.text = item == Shop.ItemType.ZonaLaut ? "" : $"x{shop.GetItemOwned(item)}";
        priceText.text = soldOut ? soldOutLabel : MoneyFormat.ToRupiah(shop.GetItemPrice(item));
        buyButton.interactable = shop.CanBuyItem(item);
    }

    private void HandleClick()
    {
        shop.BuyItem(item);
    }

    private void HandleBought(Shop.ItemType bought)
    {
        if (bought != item) return;
        transform.DOKill(true);
        transform.DOPunchScale(Vector3.one * 0.1f, 0.3f, 6).SetLink(gameObject);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Font sampleFont = ownedText != null ? ownedText.font : (priceText != null ? priceText.font : null);
        ShopTooltipUI.Show(this, transform, sampleFont, GetTitle(), GetDescription());
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ShopTooltipUI.Hide(this);
    }

    private string GetTitle() => item switch
    {
        Shop.ItemType.UmpanMerah => "UMPAN MERAH",
        Shop.ItemType.SetPancing => "SET PANCING",
        _                        => item.ToString()
    };

    private string GetDescription() => item switch
    {
        Shop.ItemType.UmpanMerah => "Pasang pakai tombol 2 saat melaut. Dijamin 100% anti-sampah (tidak akan dapat sampah)!",
        Shop.ItemType.SetPancing => "Menambah +1 stok Set Pancing (maks 3/3) jika senar putus. Jika 0/3, hari langsung berakhir!",
        _                        => ""
    };
}
