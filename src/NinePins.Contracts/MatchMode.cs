using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NinePins.Contracts;

public class MatchMode
{
    public required string Name { get; set; }
    public string? Description { get; set; }
    public required RoundMode RoundMode { get; set; }
    public byte NumberOfTeams { get; set; }
    public byte NumberOfPlayesPerTeam { get; set; }
    public ICollection<MatchModeLane> Lanes { get; protected set; } = new List<MatchModeLane>();
}

public class MatchModeLane
{
    public byte Number { get; set; }
    public IReadOnlyList<MatchModeRound> Rounds { get; protected set; } = new List<MatchModeRound>();
}

public class MatchModeRound
{
    public byte Number { get; set; }
    public bool WithWarmUpTime { get; set; }
    public required MatchModePlayer Player { get; set; }
}

public class MatchModeTeam
{
    public byte Number { get; set; }
    public IReadOnlyList<MatchModePlayer> Lanes { get; protected set; } = new List<MatchModePlayer>();
}

public class MatchModePlayer
{
    public MatchModePlayer(byte number, MatchModeTeam team)
    {
        Number = number;
        Team = team;
    }

    public byte Number { get; private set; }
    public MatchModeTeam Team { get; private set; }
}
