using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Satu baris di toko (misalnya "Joran  Lv 1/3  [Rp25.000]").
// Pasang satu komponen ini di tiap baris, lalu pilih jenis upgrade-nya di Inspector.
public class ShopRowUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private Shop shop;
    [SerializeField] private Shop.UpgradeType type;

    [Header("Tampilan")]
    [SerializeField] private Text levelText;
    [SerializeField] private Button buyButton;
    [Tooltip("Teks di dalam tombol beli (harga)")]
    [SerializeField] private Text priceText;
    [Tooltip("Teks tombol kalau sudah level maksimal (placeholder, boleh diganti tim)")]
    [SerializeField] private string maxLabel = "MAKS";

    private void OnEnable()
    {
        buyButton.onClick.AddListener(HandleClick);
        shop.OnUpgraded += HandleUpgraded;
    }

    private void OnDisable()
    {
        buyButton.onClick.RemoveListener(HandleClick);
        shop.OnUpgraded -= HandleUpgraded;
    }

    private void Update()
    {
        Shop.Upgrade up = shop.Get(type);
        levelText.text = $"Lv {up.level}/{up.MaxLevel}";
        priceText.text = up.IsMax ? maxLabel : MoneyFormat.ToRupiah(up.NextPrice);
        buyButton.interactable = shop.CanBuy(type);
    }

    private void HandleClick()
    {
        shop.Buy(type);
    }

    private void HandleUpgraded(Shop.UpgradeType upgraded, int level)
    {
        if (upgraded != type) return;
        transform.DOKill(true);
        transform.DOPunchScale(Vector3.one * 0.1f, 0.3f, 6).SetLink(gameObject);
    }
}
