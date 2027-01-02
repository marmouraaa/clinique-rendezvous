using System.ComponentModel.DataAnnotations;

namespace Clinique.RendezVousService.Models;

public sealed class CreateRendezVousRequest
{
    [Required]
    [Range(1, long.MaxValue)]
    public long? PatientId { get; set; }

    [Required]
    [Range(1, long.MaxValue)]
    public long? MedecinId { get; set; }

    [Required]
    [Range(1, long.MaxValue)]
    public long? CreneauId { get; set; }
}
