[System.Serializable]
public class CandleData
{
    public float open;
    public float high;
    public float low;
    public float close;
    public float timestamp; // Или используйте System.DateTime

    public CandleData(float o, float h, float l, float c, float t)
    {
        open = o;
        high = h;
        low = l;
        close = c;
        timestamp = t;
    }

    public bool IsGreen() => close >= open;
}