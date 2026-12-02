namespace Forkcast.Infrastructure.Search.Tests.Web;

internal sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    public Uri? RequestedUrl { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        RequestedUrl = request.RequestUri;
        var response = respond(request);
        response.RequestMessage ??= request;
        return Task.FromResult(response);
    }
}
