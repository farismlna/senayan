using UnityEngine;

// Satu ikan (atau sampah) hasil tangkapan yang ada di box es.
public class CaughtFish
{
    public FishData Fish { get; }
    public float Weight { get; }   // kg

    // Posisi di grid box es: kotak kiri-atas ikan (x ke kanan, y ke bawah). Diatur oleh IceBox.
    public Vector2Int Cell { get; set; }
    // Diputar 90 derajat (lebar dan tinggi bertukar).
    public bool Rotated { get; set; }

    public CaughtFish(FishData fish, float weight)
    {
        Fish = fish;
        Weight = weight;
    }

    public int Price => Fish.GetPrice(Weight);
    public int Slots => Fish.BoxShape.x * Fish.BoxShape.y;
    public Vector2Int Size => GetSize(Rotated);

    // Ukuran ikan di grid kalau diputar / tidak.
    public Vector2Int GetSize(bool rotated)
    {
        Vector2Int shape = Fish.BoxShape;
        return rotated ? new Vector2Int(shape.y, shape.x) : shape;
    }
}
