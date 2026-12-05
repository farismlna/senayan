using System;
using System.Collections.Generic;
using UnityEngine;

// Pasar ikan di dermaga: menjual seluruh isi box es dan menambah uang ke Wallet.
public class FishMarket : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private IceBox iceBox;
    [SerializeField] private Wallet wallet;
    [SerializeField] private LocationController location;

    // Boleh menjual hanya di dermaga dan kalau box es tidak kosong.
    public bool CanSell => location.IsAtDock && iceBox.Items.Count > 0;

    // Dikirim setelah menjual: jumlah ikan dan total uang yang didapat.
    public event Action<int, int> OnSold;
    // Dikirim setelah menjual: daftar ikan yang terjual (untuk nota akhir hari).
    public event Action<IReadOnlyList<CaughtFish>> OnSoldItems;

    public void SellAll()
    {
        if (!CanSell) return;

        List<CaughtFish> sold = iceBox.TakeAll();
        int total = 0;
        foreach (CaughtFish fish in sold) total += fish.Price;

        wallet.Add(total);
        Debug.Log($"Terjual {sold.Count} tangkapan: {MoneyFormat.ToRupiah(total)}. Uang sekarang {MoneyFormat.ToRupiah(wallet.Money)}");
        OnSoldItems?.Invoke(sold);
        OnSold?.Invoke(sold.Count, total);
    }
}
