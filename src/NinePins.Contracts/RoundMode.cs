namespace NinePins.Contracts;

public class RoundMode
{
    public RoundMode(string name)
    {
        Name = name;
    }

    public string Name { get; set; }
    public string? Description { get; set; }
    public TimeSpan Duration { get; set; }
    public IList<RoundPart> Parts { get; protected set; } = new List<RoundPart>();

    public RoundPart AddPart(byte numberOfThrows = 15, bool? areClearers = null)
    {
        if(!areClearers.HasValue)
        {
            areClearers = !(Parts.Count == 0 || Parts.Last().AreClearers);
        }
        var part = new RoundPart
        {
            NumberOfThrows = numberOfThrows,
            AreClearers = areClearers.Value,
        };
        Parts.Add(part);
        return part;
    }
}

public class RoundPart
{
    public byte NumberOfThrows { get; set; }
    public bool AreClearers { get; set; }
}
