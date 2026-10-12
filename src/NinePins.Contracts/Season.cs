using System.ComponentModel.DataAnnotations;

namespace NinePins.Contracts;

public class Season
{
    public Guid Id { get; set; }
    [Required]
    [MaxLength(80)]
    public required string Name { get; set; }

    public DateTimeOffset StartDate { get; set; }
    public DateTimeOffset EndDate { get; set; }

    public List<League> Leagues { get; protected set; } = [];
}
