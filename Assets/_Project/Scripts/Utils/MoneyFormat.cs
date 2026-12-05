using System.Globalization;

// Helper format uang: 45000 -> "Rp45.000".
// Tidak memakai budaya "id-ID" karena belum tentu tersedia di build WebGL.
public static class MoneyFormat
{
    public static string ToRupiah(int amount)
    {
        string digits = amount.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.');
        return "Rp" + digits;
    }
}
