using System;
using System.Collections.Generic;
using UnityEngine;

// Box es: menyimpan hasil tangkapan sampai dijual di dermaga.
// Kapasitas dihitung dalam slot (ikan besar makan banyak slot). Versi grid menyusul (diusahakan).
public class IceBox : MonoBehaviour
{
    [Header("Referensi")]
    [Tooltip("Sumber ikan yang didapat")]
    [SerializeField] private BiteSystem bite;

    [Header("Kapasitas (upgrade)")]
    [SerializeField, Range(1, 3)] private int level = 1;
    [Tooltip("Jumlah slot per level box es. Elemen 0 = level 1")]
    [SerializeField] private int[] capacityPerLevel = { 10, 15, 20 };

    private readonly List<CaughtFish> items = new List<CaughtFish>();

    public IReadOnlyList<CaughtFish> Items => items;
    public int UsedSlots { get; private set; }
    public int Capacity => capacityPerLevel[Mathf.Clamp(level - 1, 0, capacityPerLevel.Length - 1)];

    // Total harga semua isi box es sekarang.
    public int TotalValue
    {
        get
        {
            int total = 0;
            foreach (CaughtFish fish in items) total += fish.Price;
            return total;
        }
    }

    // Dikirim setiap isi box es berubah (UI mendengarkan ini).
    public event Action OnChanged;
    // Dikirim kalau ikan tidak muat karena box es penuh.
    public event Action<CaughtFish> OnFishRejected;

    private void OnEnable()
    {
        bite.OnFishCaught += HandleFishCaught;
    }

    private void OnDisable()
    {
        bite.OnFishCaught -= HandleFishCaught;
    }

    private void HandleFishCaught(FishData fish, float weight)
    {
        var caught = new CaughtFish(fish, weight);

        if (UsedSlots + caught.Slots > Capacity)
        {
            Debug.Log($"Box es penuh! {fish.fishName} ({caught.Slots} slot) tidak muat dan dilepas.");
            OnFishRejected?.Invoke(caught);
            return;
        }

        items.Add(caught);
        UsedSlots += caught.Slots;
        Debug.Log($"{fish.fishName} masuk box es ({UsedSlots}/{Capacity} slot)");
        OnChanged?.Invoke();
    }

    // Ambil semua isi box es (dipakai saat menjual). Box es jadi kosong.
    public List<CaughtFish> TakeAll()
    {
        var all = new List<CaughtFish>(items);
        items.Clear();
        UsedSlots = 0;
        OnChanged?.Invoke();
        return all;
    }

    // Dipanggil toko saat upgrade box es.
    public void SetLevel(int newLevel)
    {
        level = Mathf.Clamp(newLevel, 1, capacityPerLevel.Length);
        OnChanged?.Invoke();
    }
}
