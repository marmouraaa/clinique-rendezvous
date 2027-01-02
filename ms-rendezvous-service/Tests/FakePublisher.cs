using System.Collections.Generic;
using Clinique.RendezVousService.Models;
using Clinique.RendezVousService.Services;

namespace Clinique.RendezVousService.Tests;

public sealed class FakePublisher : IRendezVousEventPublisher
{
    public List<(string Topic, string RendezVousId)> Events { get; } = new List<(string, string)>();

    public void Publish(string topic, RendezVous rendezVous)
    {
        Events.Add((topic, rendezVous.Id));
    }
}
