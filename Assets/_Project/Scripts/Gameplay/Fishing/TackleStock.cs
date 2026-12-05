using System;
using UnityEngine;

// Stok "Set pancing" (senar + kail jadi satu). Berkurang satu setiap senar putus.
// Kalau habis, hari langsung berakhir. Di awal hari stok diisi penuh lagi oleh DayCycle.
public class TackleStock : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private BiteSystem bite;

    [Header("Stok")]
    [Tooltip("Jumlah set pancing tiap awal hari (juga batas maksimal)")]
    [SerializeField] private int maxStock = 3;

    public int Count { get; private set; }
    public int Max => maxStock;
    public bool IsFull => Count >= maxStock;

    public event Action OnChanged;
    // Dikirim saat set pancing terakhir hilang.
    public event Action OnEmpty;

    private void Awake()
    {
        Count = maxStock;
    }

    private void OnEnable()
    {
        bite.OnLineSnapped += HandleLineSnapped;
    }

    private void OnDisable()
    {
        bite.OnLineSnapped -= HandleLineSnapped;
    }

    private void HandleLineSnapped()
    {
        Count = Mathf.Max(0, Count - 1);
        Debug.Log($"Set pancing tersisa {Count}/{maxStock}");
        OnChanged?.Invoke();
        if (Count == 0) OnEmpty?.Invoke();
    }

    // Isi penuh (awal hari).
    public void Refill()
    {
        Count = maxStock;
        OnChanged?.Invoke();
    }

    // Tambah satu (beli di toko). Tidak bisa lebih dari maksimal.
    public void AddOne()
    {
        if (IsFull) return;
        Count++;
        OnChanged?.Invoke();
    }
}
