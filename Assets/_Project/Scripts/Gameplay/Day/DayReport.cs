using System.Collections.Generic;
using UnityEngine;

// Catatan satu hari untuk nota akhir hari: ikan yang terjual, total uang, jumlah ikan didapat dan lepas.
// Hanya MENDENGAR DayCycle, FishMarket, dan BiteSystem. Direset tiap pagi.
public class DayReport : MonoBehaviour
{
    // Satu baris nota: satu jenis ikan, berapa ekor, dan total harganya.
    public struct Line
    {
        public FishData fish;
        public int count;
        public int total;
    }

    [Header("Sumber Data")]
    [SerializeField] private DayCycle dayCycle;
    [SerializeField] private FishMarket market;
    [SerializeField] private BiteSystem bite;

    private readonly List<CaughtFish> sold = new List<CaughtFish>();

    public IReadOnlyList<CaughtFish> Sold => sold;
    public int TotalEarned { get; private set; }
    public int FishCaught { get; private set; }  // ikan (bukan sampah) yang didapat hari ini
    public int FishLost { get; private set; }    // ikan lepas + senar putus hari ini

    private void OnEnable()
    {
        dayCycle.OnDayStarted += HandleDayStarted;
        market.OnSoldItems += HandleSold;
        bite.OnFishCaught += HandleCaught;
        bite.OnFishEscaped += HandleEscaped;
        bite.OnLineSnapped += HandleSnapped;
    }

    private void OnDisable()
    {
        dayCycle.OnDayStarted -= HandleDayStarted;
        market.OnSoldItems -= HandleSold;
        bite.OnFishCaught -= HandleCaught;
        bite.OnFishEscaped -= HandleEscaped;
        bite.OnLineSnapped -= HandleSnapped;
    }

    private void HandleDayStarted(int day)
    {
        sold.Clear();
        TotalEarned = 0;
        FishCaught = 0;
        FishLost = 0;
    }

    private void HandleSold(IReadOnlyList<CaughtFish> fish)
    {
        foreach (CaughtFish f in fish)
        {
            sold.Add(f);
            TotalEarned += f.Price;
        }
    }

    private void HandleCaught(FishData fish, float weight)
    {
        if (!fish.isJunk) FishCaught++;
    }

    private void HandleEscaped(FishData fish) => FishLost++;
    private void HandleSnapped() => FishLost++;

    // Ikan terjual dikelompokkan per jenis, urut dari total harga terbesar.
    public List<Line> GetLines()
    {
        var lines = new List<Line>();
        foreach (CaughtFish f in sold)
        {
            int i = lines.FindIndex(l => l.fish == f.Fish);
            if (i < 0)
            {
                lines.Add(new Line { fish = f.Fish, count = 1, total = f.Price });
            }
            else
            {
                Line l = lines[i];
                l.count++;
                l.total += f.Price;
                lines[i] = l;
            }
        }
        lines.Sort((a, b) => b.total.CompareTo(a.total));
        return lines;
    }
}
