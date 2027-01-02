using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Clinique.RendezVousService.Tests;

public sealed class StubHandler(Func<CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    public Func<CancellationToken, Task<HttpResponseMessage>> Respond { get; set; } = respond;

    public int Calls { get; private set; }

    public List<string> Writes { get; } = new List<string>();

    public bool FailWrites { get; set; }

    public string? FailWritesOn { get; set; }

    public static Task<HttpResponseMessage> Json(string json)
    {
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
    }

    public static Task<HttpResponseMessage> Status(HttpStatusCode status)
    {
        return Task.FromResult(new HttpResponseMessage(status));
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Calls++;
        if (request.Method == HttpMethod.Put)
        {
            Writes.Add(request.RequestUri.AbsolutePath + " " + request.Content.ReadAsStringAsync(cancellationToken).Result);
            if (FailWrites || (FailWritesOn != null && request.RequestUri.AbsolutePath.Contains(FailWritesOn)))
            {
                return Status(HttpStatusCode.InternalServerError);
            }
        }
        return Respond(cancellationToken);
    }
}
