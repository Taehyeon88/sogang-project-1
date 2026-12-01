public readonly struct PlaceCheckResult
{
    public PlaceCheckType Type { get; }
    public PlacedItem Overlapped { get; }

    public PlaceCheckResult(PlaceCheckType type, PlacedItem overlapped = null)
    {
        Type = type;
        Overlapped = overlapped;
    }
}
