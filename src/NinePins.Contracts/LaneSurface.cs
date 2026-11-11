namespace NinePins.Contracts;

/// <summary>
/// surface of the lanes of a venue (*Lauffläche*); "other" was removed, it means the same as not
/// specified (null); the value 4 is not reused
/// </summary>
public enum LaneSurface
{
    Asphalt = 1,
    Plastic = 2,
    Segment = 3,
}
