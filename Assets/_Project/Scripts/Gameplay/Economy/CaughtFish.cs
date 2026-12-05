// Satu ikan (atau sampah) hasil tangkapan yang ada di box es.
public class CaughtFish
{
    public FishData Fish { get; }
    public float Weight { get; }   // kg

    public CaughtFish(FishData fish, float weight)
    {
        Fish = fish;
        Weight = weight;
    }

    public int Price => Fish.GetPrice(Weight);
    public int Slots => Fish.BoxSlots;
}
