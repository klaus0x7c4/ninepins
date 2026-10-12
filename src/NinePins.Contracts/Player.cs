using System.ComponentModel.DataAnnotations;

namespace NinePins.Contracts;

public class Player
{
    public Guid Id { get; set; }
    [Required]
    [MaxLength(80)]
    public required string FirstName { get; set; }
    [Required]
    [MaxLength(80)]
    public required string LastName { get; set; }
    [Required]
    public DateOnly Birthday { get; set; }
    [Required]
    [MaxLength(20)]
    public required string PassportId { get; set; }
}