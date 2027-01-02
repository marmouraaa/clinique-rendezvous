using System;

namespace Clinique.RendezVousService.Services;

public sealed class ServiceIndisponibleException : Exception
{
    public ServiceIndisponibleException(string message, Exception? inner = null)
        : base(message, inner)
    {
    }
}
