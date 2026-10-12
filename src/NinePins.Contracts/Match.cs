using System.ComponentModel.DataAnnotations;

namespace NinePins.Contracts;

public class Match
{
    public Guid Id { get; set; }
    /// <summary>natural key for a match within a season</summary>
    [Required]
    public required string Identifier { get; set; }
    [Required]
    public required Team HostTeam { get; set; }
    [Required]
    public required Team GuestTeam { get; set; }
    public DateTimeOffset Scheduled { get; set; }
    public DateTimeOffset Started { get; set; }
    public DateTimeOffset? Ended { get; set; }

    public League? League { get; set; }

    public required string State { get; set; }
    public required string Location { get; set; }
    public required string Facility { get; set; }

}
