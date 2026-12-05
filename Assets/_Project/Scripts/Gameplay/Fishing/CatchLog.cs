using System;
using System.Collections.Generic;
using UnityEngine;

// Mencatat jenis ikan yang sudah pernah didapat selama satu permainan (direset saat scene dimuat ulang).
// Dipakai untuk label "Baru!" saat pertama kali mendapat suatu jenis ikan. Sampah tidak dihitung.
public class CatchLog : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private BiteSystem bite;

    private readonly HashSet<FishData> discovered = new HashSet<FishData>();

    public int DiscoveredCount => discovered.Count;
    public bool HasCaught(FishData fish) => discovered.Contains(fish);

    // Dikirim tiap ikan didapat. isNew = true kalau jenis ini baru pertama kali didapat.
    public event Action<FishData, float, bool> OnFishLogged;

    private void OnEnable()
    {
        bite.OnFishCaught += HandleCaught;
    }

    private void OnDisable()
    {
        bite.OnFishCaught -= HandleCaught;
    }

    private void HandleCaught(FishData fish, float weight)
    {
        bool isNew = !fish.isJunk && discovered.Add(fish);
        OnFishLogged?.Invoke(fish, weight, isNew);
    }
}
