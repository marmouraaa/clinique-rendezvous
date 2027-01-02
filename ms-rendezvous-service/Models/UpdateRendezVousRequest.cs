using System.ComponentModel.DataAnnotations;

namespace Clinique.RendezVousService.Models;

public sealed class UpdateRendezVousRequest
{
    [Required]
    [Range(1, long.MaxValue)]
    public long? CreneauId { get; set; }
}
