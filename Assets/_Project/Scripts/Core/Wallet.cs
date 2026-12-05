using System;
using UnityEngine;

// Dompet pemain: menyimpan jumlah uang (Rupiah).
// Ada di Core karena dipakai banyak sistem (jual ikan, toko, setoran) dan tidak tahu apa-apa soal ikan.
public class Wallet : MonoBehaviour
{
    [Header("Uang Awal")]
    [Tooltip("Uang pemain saat game dimulai (Rupiah)")]
    [SerializeField] private int startMoney = 0;

    public int Money { get; private set; }

    // Dikirim setiap uang berubah, membawa jumlah uang yang baru.
    public event Action<int> OnMoneyChanged;

    private void Awake()
    {
        Money = startMoney;
    }

    public void Add(int amount)
    {
        if (amount <= 0) return;
        Money += amount;
        OnMoneyChanged?.Invoke(Money);
    }

    // Atur uang langsung (dipakai saat "Ulangi hari ini").
    public void SetMoney(int amount)
    {
        Money = Mathf.Max(0, amount);
        OnMoneyChanged?.Invoke(Money);
    }

    // Kurangi uang kalau cukup. Mengembalikan false kalau uangnya kurang.
    public bool TrySpend(int amount)
    {
        if (amount < 0 || amount > Money) return false;
        Money -= amount;
        OnMoneyChanged?.Invoke(Money);
        return true;
    }
}
