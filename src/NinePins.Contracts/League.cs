using System.ComponentModel.DataAnnotations;

namespace NinePins.Contracts;

public class League
{
    public Guid Id { get; set; }
    [Required]
    [MaxLength(80)]
    public required string Name { get; set; }
    [Required]
    public required Season Season { get; set; }
    public TeamType TeamType { get; set; }
    [Required]
    public required AgeGroup AgeGroup { get; set; }

    public List<Match> Matches { get; protected set; } = new List<Match>();
}
