using DG.Tweening;
using UnityEngine;

// Juragan (pemilik warung dermaga) yang mengintip dari balik panel dermaga.
// Muncul naik saat tiba di dermaga, lalu berganti ke ekspresi Senang sebentar saat pemain menjual ikan atau membeli barang.
// Hanya MEMBACA/MENDENGAR LocationController, FishMarket, dan Shop. Tidak menjalankan logika game.
public class DealerUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private LocationController location;
    [SerializeField] private FishMarket market;
    [Tooltip("(Opsional) Supaya juragan juga senang saat pemain membeli upgrade atau barang")]
    [SerializeField] private Shop shop;

    [Header("Tampilan")]
    [Tooltip("CanvasGroup di objek ini. Tampil hanya saat di dermaga")]
    [SerializeField] private CanvasGroup group;
    [Tooltip("Objek yang bergerak naik-turun (anak objek ini, induk set ekspresi)")]
    [SerializeField] private RectTransform body;
    [Tooltip("Set lapisan ekspresi Default (Body, ArmReel, HandGrip, Timbangan)")]
    [SerializeField] private GameObject defaultSet;
    [Tooltip("Set lapisan ekspresi Senang")]
    [SerializeField] private GameObject happySet;

    [Header("Gerak")]
    [Tooltip("Lama ekspresi Senang (detik)")]
    [SerializeField] private float happyTime = 1.5f;
    [Tooltip("Jarak juragan naik dari balik panel saat muncul (px)")]
    [SerializeField] private float riseDistance = 160f;
    [Tooltip("Besar goyang napas (px, 0 = mati)")]
    [SerializeField] private float breathAmount = 4f;

    private bool shown;
    private float happyUntil;
    private Vector2 basePos;

    private void Awake()
    {
        basePos = body.anchoredPosition;
        SetVisible(false);
        SetHappy(false);
    }

    private void OnEnable()
    {
        market.OnSold += HandleSold;
        if (shop != null)
        {
            shop.OnUpgraded += HandleUpgraded;
            shop.OnItemBought += HandleItemBought;
        }
    }

    private void OnDisable()
    {
        market.OnSold -= HandleSold;
        if (shop != null)
        {
            shop.OnUpgraded -= HandleUpgraded;
            shop.OnItemBought -= HandleItemBought;
        }
    }

    private void Update()
    {
        bool atDock = location.IsAtDock;
        if (atDock != shown)
        {
            shown = atDock;
            SetVisible(atDock);
            if (atDock) Rise();
        }

        if (happySet.activeSelf && Time.time >= happyUntil) SetHappy(false);
    }

    // Naik dari balik panel, lalu bernapas pelan naik-turun.
    private void Rise()
    {
        body.DOKill();
        body.anchoredPosition = basePos - new Vector2(0f, riseDistance);
        body.DOAnchorPosY(basePos.y, 0.45f).SetEase(Ease.OutBack).SetLink(gameObject).OnComplete(() =>
        {
            // Loop tanpa akhir tidak boleh di dalam Sequence, jadi napas dimulai sebagai tween terpisah.
            if (breathAmount > 0f)
                body.DOAnchorPosY(basePos.y + breathAmount, 1.2f).SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
        });
    }

    private void HandleSold(int count, int total) => ShowHappy();
    private void HandleUpgraded(Shop.UpgradeType type, int level) => ShowHappy();
    private void HandleItemBought(Shop.ItemType item) => ShowHappy();

    private void ShowHappy()
    {
        happyUntil = Time.time + happyTime;
        SetHappy(true);
        // Membal kecil supaya pergantian ekspresi terasa.
        transform.DOKill(true);
        transform.DOPunchScale(Vector3.one * 0.06f, 0.3f, 6).SetLink(gameObject);
    }

    private void SetHappy(bool happy)
    {
        defaultSet.SetActive(!happy);
        happySet.SetActive(happy);
    }

    private void SetVisible(bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.interactable = false;
        group.blocksRaycasts = false; // juragan hanya hiasan, tidak menghalangi klik
    }
}
