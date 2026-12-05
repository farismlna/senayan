using System;
using UnityEngine;

// Toko upgrade di dermaga: Joran, Kail, Senar, Box es. Tiap alat mulai level 1, maksimal level 3.
// Toko menyimpan level sekarang lalu memberi tahu sistem yang memakainya.
public class Shop : MonoBehaviour
{
    public enum UpgradeType { Joran, Kail, Senar, BoxEs }

    // Satu baris upgrade, diisi di Inspector.
    [Serializable]
    public class Upgrade
    {
        public UpgradeType type;
        [Tooltip("Harga naik ke level 2, lalu ke level 3, dst. Jumlah harga = level maksimal - 1")]
        public int[] prices = { 20000, 60000 };
        [HideInInspector] public int level = 1;

        public int MaxLevel => prices.Length + 1;
        public bool IsMax => level >= MaxLevel;
        public int NextPrice => IsMax ? 0 : prices[level - 1];
    }

    [Header("Referensi")]
    [SerializeField] private Wallet wallet;
    [SerializeField] private LocationController location;
    [SerializeField] private CastController cast;
    [SerializeField] private ReelMinigame minigame;
    [SerializeField] private IceBox iceBox;

    [Header("Daftar Upgrade (harga sementara)")]
    [SerializeField] private Upgrade[] upgrades =
    {
        new Upgrade { type = UpgradeType.Joran, prices = new[] { 25000, 80000 } },
        new Upgrade { type = UpgradeType.Kail,  prices = new[] { 20000, 60000 } },
        new Upgrade { type = UpgradeType.Senar, prices = new[] { 15000, 45000 } },
        new Upgrade { type = UpgradeType.BoxEs, prices = new[] { 20000, 60000 } },
    };

    // Barang habis pakai (bukan upgrade).
    public enum ItemType { UmpanMerah, UmpanKuning, SetPancing, ZonaLaut }

    [Header("Barang Habis Pakai")]
    [SerializeField] private BaitBag baitBag;
    [SerializeField] private TackleStock tackle;
    [Tooltip("Harga satu umpan merah")]
    [SerializeField] private int merahPrice = 2000;
    [Tooltip("Harga satu umpan kuning")]
    [SerializeField] private int kuningPrice = 6000;
    [Tooltip("Harga satu set pancing (tidak bisa melebihi stok maksimal)")]
    [SerializeField] private int tacklePrice = 5000;
    [Tooltip("Harga membuka Zona Laut (sekali beli, permanen). Hanya dipakai kalau 'Laut Dari Joran' dimatikan")]
    [SerializeField] private int lautPrice = 50000;

    [Header("Zona Laut")]
    [Tooltip("Centang: Zona Laut terbuka otomatis saat Joran mencapai level di bawah (baris Zona Laut di toko disembunyikan). Matikan: dibeli di toko seperti dulu")]
    [SerializeField] private bool lautFromJoran = true;
    [Tooltip("Level Joran yang membuka Zona Laut")]
    [SerializeField, Range(1, 3)] private int lautJoranLevel = 2;

    public bool LautFromJoran => lautFromJoran;
    public int LautJoranLevel => lautJoranLevel;

    // Dikirim setelah berhasil membeli: jenis alat dan level barunya.
    public event Action<UpgradeType, int> OnUpgraded;
    // Dikirim setelah berhasil membeli barang habis pakai.
    public event Action<ItemType> OnItemBought;

    private void Start()
    {
        // Samakan semua sistem dengan level awal toko (level 1).
        foreach (Upgrade up in upgrades) Apply(up);
    }

    public Upgrade Get(UpgradeType type)
    {
        foreach (Upgrade up in upgrades)
            if (up.type == type) return up;
        Debug.LogError($"Upgrade {type} belum ada di daftar Shop");
        return null;
    }

    // Boleh beli kalau di dermaga, belum level maksimal, dan uangnya cukup.
    public bool CanBuy(UpgradeType type)
    {
        Upgrade up = Get(type);
        return location.IsAtDock && !up.IsMax && wallet.Money >= up.NextPrice;
    }

    public void Buy(UpgradeType type)
    {
        if (!CanBuy(type)) return;

        Upgrade up = Get(type);
        wallet.TrySpend(up.NextPrice);
        up.level++;
        Apply(up);
        Debug.Log($"Upgrade {type} ke level {up.level}. Sisa uang {MoneyFormat.ToRupiah(wallet.Money)}");
        OnUpgraded?.Invoke(type, up.level);
    }

    public int GetItemPrice(ItemType item)
    {
        switch (item)
        {
            case ItemType.UmpanMerah: return merahPrice;
            case ItemType.UmpanKuning: return kuningPrice;
            case ItemType.SetPancing: return tacklePrice;
            default: return lautPrice;
        }
    }

    // Barang sekali beli yang sudah dibeli (Zona Laut).
    public bool IsSoldOut(ItemType item) => item == ItemType.ZonaLaut && location.LautUnlocked;

    // Jumlah yang sudah dimiliki pemain (untuk ditampilkan di toko).
    public int GetItemOwned(ItemType item)
    {
        switch (item)
        {
            case ItemType.UmpanMerah: return baitBag.Count(BaitBag.BaitType.Merah);
            case ItemType.UmpanKuning: return baitBag.Count(BaitBag.BaitType.Kuning);
            case ItemType.SetPancing: return tackle.Count;
            default: return location.LautUnlocked ? 1 : 0;
        }
    }

    public bool CanBuyItem(ItemType item)
    {
        if (!location.IsAtDock || wallet.Money < GetItemPrice(item)) return false;
        if (item == ItemType.SetPancing && tackle.IsFull) return false;
        if (IsSoldOut(item)) return false;
        if (item == ItemType.ZonaLaut && lautFromJoran) return false; // dibuka lewat Joran, tidak dijual
        return true;
    }

    public void BuyItem(ItemType item)
    {
        if (!CanBuyItem(item)) return;

        wallet.TrySpend(GetItemPrice(item));
        switch (item)
        {
            case ItemType.UmpanMerah: baitBag.Add(BaitBag.BaitType.Merah, 1); break;
            case ItemType.UmpanKuning: baitBag.Add(BaitBag.BaitType.Kuning, 1); break;
            case ItemType.SetPancing: tackle.AddOne(); break;
            case ItemType.ZonaLaut: location.UnlockLaut(); break;
        }
        Debug.Log($"Beli {item}. Sisa uang {MoneyFormat.ToRupiah(wallet.Money)}");
        OnItemBought?.Invoke(item);
    }

    // Atur level langsung tanpa bayar (dipakai saat "Ulangi hari ini").
    public void SetLevel(UpgradeType type, int level)
    {
        Upgrade up = Get(type);
        up.level = Mathf.Clamp(level, 1, up.MaxLevel);
        Apply(up);
    }

    // Kirim level ke sistem yang memakai alat tersebut.
    private void Apply(Upgrade up)
    {
        switch (up.type)
        {
            case UpgradeType.Joran:
                cast.SetJoranLevel(up.level);
                // Joran cukup panjang: Zona Laut ikut terbuka.
                if (lautFromJoran && up.level >= lautJoranLevel && !location.LautUnlocked) location.UnlockLaut();
                break;
            case UpgradeType.Kail:  minigame.SetKailLevel(up.level); break;
            case UpgradeType.Senar: minigame.SetSenarLevel(up.level); break;
            case UpgradeType.BoxEs: iceBox.SetLevel(up.level); break;
        }
    }
}
