using System;
using System.Threading.Tasks;
using EphemeralMongo;
using Xunit;

namespace Clinique.RendezVousService.Tests;

public sealed class MongoFixture : IAsyncLifetime
{
    private IMongoRunner? _runner;

    public Uri Server { get; private set; } = null;

    public async Task InitializeAsync()
    {
        _runner = await MongoRunner.RunAsync();
        Server = new Uri(_runner.ConnectionString);
    }

    public Task DisposeAsync()
    {
        _runner?.Dispose();
        return Task.CompletedTask;
    }
}
