using System;
using UnityEngine;

// Utang ke Juragan: sisa utang, cicilan minimum tiap magrib, dan bunga per malam.
public class Debt : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private Wallet wallet;

    [Header("Utang (angka sementara)")]
    [Tooltip("Utang awal (Rupiah)")]
    [SerializeField] private int totalDebt = 300000;
    [Tooltip("Setoran minimum tiap magrib. Elemen 0 = hari 1 (0 = bebas strategi). Hari terakhir (tidak ada di daftar) = harus lunas")]
    [SerializeField] private int[] minimumPerDay = { 0, 0 };
    [Tooltip("Bunga per malam dari sisa utang. 0 = tanpa bunga agar pemain bebas menghitung strategi")]
    [SerializeField, Range(0f, 1f)] private float interestRate = 0f;

    public int Remaining { get; private set; }
    public bool IsPaidOff => Remaining <= 0;
    public float InterestRate => interestRate;

    // Dikirim setiap sisa utang berubah.
    public event Action<int> OnChanged;

    private void Awake()
    {
        Remaining = totalDebt;
    }

    // Setoran minimum di magrib hari tersebut (tidak pernah lebih dari sisa utang).
    public int GetMinimum(int day)
    {
        if (day > minimumPerDay.Length) return Remaining; // hari terakhir: wajib lunas
        return Mathf.Min(minimumPerDay[day - 1], Remaining);
    }

    // Bayar utang dari dompet. Mengembalikan false kalau uangnya kurang.
    public bool Pay(int amount)
    {
        amount = Mathf.Min(amount, Remaining);
        if (amount <= 0 || !wallet.TrySpend(amount)) return false;

        Remaining -= amount;
        OnChanged?.Invoke(Remaining);
        return true;
    }

    // Tambahkan bunga ke sisa utang. Mengembalikan besar bunganya.
    public int ApplyInterest()
    {
        int interest = Mathf.RoundToInt(Remaining * interestRate);
        Remaining += interest;
        OnChanged?.Invoke(Remaining);
        return interest;
    }

    // Mulai utang baru untuk satu level (dipanggil DayCycle).
    public void SetLevel(int total, int[] minimums)
    {
        totalDebt = total;
        if (minimums != null) minimumPerDay = minimums;
        SetRemaining(total);
    }

    // Atur sisa utang langsung (dipakai saat "Ulangi hari ini").
    public void SetRemaining(int amount)
    {
        Remaining = Mathf.Max(0, amount);
        OnChanged?.Invoke(Remaining);
    }
}
