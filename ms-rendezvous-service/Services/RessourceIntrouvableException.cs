using System;

namespace Clinique.RendezVousService.Services;

public sealed class RessourceIntrouvableException : Exception
{
    public RessourceIntrouvableException(string message)
        : base(message)
    {
    }
}
