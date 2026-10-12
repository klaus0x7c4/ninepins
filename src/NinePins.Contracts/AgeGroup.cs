using System.ComponentModel.DataAnnotations;

namespace NinePins.Contracts;

public class AgeGroup
{
    public Guid Id { get; set; }
    [Required]
    [MaxLength(80)]
    public required string Name { get; set; }
    [AllowedValues(BiologicalSex.Women, BiologicalSex.Men)]
    public required BiologicalSex Sex { get; set; }
    /// <remarks>
    /// zero means no restriction
    /// </remarks>
    public int MinimumAge { get; set; }
    /// <remarks>
    /// zero means no restriction
    /// </remarks>
    public int MaximumAge { get; set; }
}
