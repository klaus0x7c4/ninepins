namespace NinePins.Contracts;

public class Team
{
    public Team(string name, TeamType type)
    {
        Name = name;
        Type = type;
    }

    public string Name { get; set; }
    public TeamType Type { get; protected set; }
    public ICollection<Player> Players { get; protected set; } = new List<Player>();
}
