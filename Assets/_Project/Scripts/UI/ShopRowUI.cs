using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Satu baris di toko (misalnya "Joran  Lv 1/3  [Rp25.000]") + kotak informasi kecil saat di-hover.
// Pasang satu komponen ini di tiap baris, lalu pilih jenis upgrade-nya di Inspector.
public class ShopRowUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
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

    private void Awake()
    {
        // Pastikan baris bisa menangkap hover mouse untuk menampilkan kotak info kecil
        Image bg = GetComponent<Image>();
        if (bg != null) bg.raycastTarget = true;
    }

    private void OnEnable()
    {
        buyButton.onClick.AddListener(HandleClick);
        shop.OnUpgraded += HandleUpgraded;
    }

    private void OnDisable()
    {
        buyButton.onClick.RemoveListener(HandleClick);
        shop.OnUpgraded -= HandleUpgraded;
        hovering = false;
        ShopTooltipUI.Hide(this);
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

    private bool hovering;

    private void HandleUpgraded(Shop.UpgradeType upgraded, int level)
    {
        if (upgraded != type) return;
        transform.DOKill(true);
        transform.DOPunchScale(Vector3.one * 0.1f, 0.3f, 6).SetLink(gameObject);
        if (hovering) ShowTooltip();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovering = true;
        ShowTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovering = false;
        ShopTooltipUI.Hide(this);
    }

    private void ShowTooltip()
    {
        Shop.Upgrade up = shop != null ? shop.Get(type) : null;
        int lv = up != null ? up.level : 1;
        string lvStr = up != null ? (up.IsMax ? $" (Lv {lv} · MAKS)" : $" (Lv {lv} -> {lv + 1})") : "";
        Font sampleFont = levelText != null ? levelText.font : (priceText != null ? priceText.font : null);
        ShopTooltipUI.Show(this, transform, sampleFont, GetTitle() + lvStr, GetEffectDescription(lv));
    }

    private string GetTitle() => type switch
    {
        Shop.UpgradeType.Joran => "JORAN",
        Shop.UpgradeType.Kail  => "KAIL",
        Shop.UpgradeType.Senar => "SENAR",
        Shop.UpgradeType.BoxEs => "BOX ES",
        _                      => type.ToString()
    };

    // Menampilkan efek upgrade & perbandingan angka level sekarang -> level berikutnya!
    private string GetEffectDescription(int lv) => type switch
    {
        Shop.UpgradeType.Joran => lv switch
        {
            1 => "Menambah jarak & kedalaman lempar:\n10m -> 20m (jangkau ikan Tier 3!)",
            2 => "Menambah jarak & kedalaman lempar:\n20m -> 25m (jangkau ikan terdalam Tier 4!)",
            _ => "Kedalaman maksimal 25m tercapai.\nSemua ikan terdalam (Tier 4) bisa dijangkau!"
        },
        Shop.UpgradeType.Kail => lv switch
        {
            1 => "Memperbesar kotak tangkap tarik ikan:\n22% -> 28% (+27% lebih mudah ikuti ikan)",
            2 => "Memperbesar kotak tangkap tarik ikan:\n28% -> 35% (kotak maksimal untuk ikan besar!)",
            _ => "Ukuran kotak tangkap maksimal (35%).\nIkan besar jauh lebih mudah dikendalikan!"
        },
        Shop.UpgradeType.Senar => lv switch
        {
            1 => "Memperlambat tegangan agar tidak mudah putus:\n~3,9 dtk -> ~5,3 dtk (+27% lebih kuat)",
            2 => "Memperlambat tegangan agar tidak mudah putus:\n~5,3 dtk -> ~7,8 dtk (2x lebih kuat dari awal!)",
            _ => "Kekuatan senar maksimal (~7,8 dtk).\nSangat tahan menghadapi perlawanan ikan besar!"
        },
        Shop.UpgradeType.BoxEs => lv switch
        {
            1 => "Memperluas kapasitas grid Box Es:\n4x3 (12 slot) -> 5x4 (20 slot)",
            2 => "Memperluas kapasitas grid Box Es:\n5x4 (20 slot) -> 6x4 (24 slot maksimal!)",
            _ => "Kapasitas Box Es maksimal 6x4 (24 slot).\nMuat jauh lebih banyak ikan besar!"
        },
        _ => ""
    };
}
