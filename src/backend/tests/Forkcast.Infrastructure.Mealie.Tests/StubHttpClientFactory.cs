namespace Forkcast.Infrastructure.Mealie.Tests;

internal sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
{
    public List<string> Names { get; } = [];

    public List<HttpClient> Clients { get; } = [];

    public HttpClient CreateClient(string name)
    {
        Names.Add(name);
        var client = new HttpClient(handler, disposeHandler: false);
        Clients.Add(client);
        return client;
    }
}
