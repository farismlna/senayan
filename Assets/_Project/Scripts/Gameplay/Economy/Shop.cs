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

    // Dikirim setelah berhasil membeli: jenis alat dan level barunya.
    public event Action<UpgradeType, int> OnUpgraded;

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
            case UpgradeType.Joran: cast.SetJoranLevel(up.level); break;
            case UpgradeType.Kail:  minigame.SetKailLevel(up.level); break;
            case UpgradeType.Senar: minigame.SetSenarLevel(up.level); break;
            case UpgradeType.BoxEs: iceBox.SetLevel(up.level); break;
        }
    }
}
