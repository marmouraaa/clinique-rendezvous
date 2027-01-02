using System;

namespace Clinique.RendezVousService.Services;

public sealed class ConflitException : Exception
{
    public ConflitException(string message)
        : base(message)
    {
    }
}
