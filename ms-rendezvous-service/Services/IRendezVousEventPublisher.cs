using Clinique.RendezVousService.Models;

namespace Clinique.RendezVousService.Services;

public interface IRendezVousEventPublisher
{
    void Publish(string topic, RendezVous rendezVous);
}
