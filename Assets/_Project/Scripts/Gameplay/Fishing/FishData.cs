using UnityEngine;

// Data satu jenis ikan (atau sampah). Dibuat lewat menu:
// klik kanan di Project > Create > Senayan > Fish Data.
// Semua angka di sini masih sementara dan boleh diubah tim di Inspector.
[CreateAssetMenu(fileName = "Fish_New", menuName = "Senayan/Fish Data")]
public class FishData : ScriptableObject
{
    public enum Zone { Pantai, Laut }

    [Header("Identitas")]
    [Tooltip("Nama yang tampil di game")]
    public string fishName;
    [Tooltip("Gambar ikan (boleh kosong selama prototipe)")]
    public Sprite sprite;
    [Tooltip("Centang kalau ini sampah, bukan ikan")]
    public bool isJunk;

    [Header("Tempat Muncul")]
    public Zone zone;
    [Tooltip("1 = ikan kecil, 4 = ikan paling besar di zonanya")]
    [Range(1, 4)] public int tier = 1;
    [Tooltip("Kedalaman minimal (0 = permukaan, 1 = paling dalam)")]
    [Range(0f, 1f)] public float minDepth;
    [Tooltip("Kedalaman maksimal")]
    [Range(0f, 1f)] public float maxDepth = 1f;

    [Header("Berat dan Harga")]
    [Tooltip("Berat paling ringan (kg)")]
    public float minWeight = 0.5f;
    [Tooltip("Berat paling berat (kg)")]
    public float maxWeight = 2f;
    [Tooltip("Harga dasar (Rupiah). Ikan: harga jual x0,5 sampai x2 tergantung berat. Sampah: harga tetap.")]
    public int basePrice = 4000;

    // Berapa slot box es yang dipakai. Sementara: sampah 1, ikan = tier-nya (tier 4 = 4 slot).
    public int BoxSlots => isJunk ? 1 : tier;

    // Apakah ikan ini bisa menyambar di kedalaman tersebut?
    public bool CanBiteAt(float depth)
    {
        return depth >= minDepth && depth <= maxDepth;
    }

    public float RandomWeight()
    {
        return Random.Range(minWeight, maxWeight);
    }

    // Ikan paling ringan = x0,5 harga dasar, paling berat = x2. Sampah selalu harga dasar.
    public int GetPrice(float weight)
    {
        if (isJunk) return basePrice;
        float t = Mathf.InverseLerp(minWeight, maxWeight, weight);
        return Mathf.RoundToInt(basePrice * Mathf.Lerp(0.5f, 2f, t));
    }
}
