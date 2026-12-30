using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace Forkcast.Api.Tests.Errors;

public class RejectedRequestTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HttpClient CreateProductionClient() =>
        factory.CreateLoggedInClient(factory.WithWebHostBuilder(host => host.UseEnvironment("Production")));

    public static TheoryData<string, string, string, string, HttpStatusCode> RejectedRequests
    {
        get
        {
            var data = new TheoryData<string, string, string, string, HttpStatusCode>();
            (string Method, string Path)[] endpoints =
                [("PUT", "/api/settings"), ("POST", "/api/batch"), ("POST", "/api/quiz/next")];

            foreach (var (method, path) in endpoints)
            {
                data.Add(method, path, "not json secret-token", "application/json", HttpStatusCode.BadRequest);
                data.Add(method, path, "[1]", "application/json", HttpStatusCode.BadRequest);
                data.Add(method, path, "", "application/json", HttpStatusCode.BadRequest);
                data.Add(method, path, "null", "application/json", HttpStatusCode.BadRequest);
                data.Add(method, path, "{}", "text/plain", HttpStatusCode.UnsupportedMediaType);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(RejectedRequests))]
    public async Task SendAsync_BodyRejectedInProduction_ReturnsProblemWithDetail(
        string method, string path, string body, string contentType, HttpStatusCode expectedStatus)
    {
        // Arrange
        using var client = CreateProductionClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = new StringContent(body, Encoding.UTF8, contentType),
        };

        // Act
        var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("The request was not valid.", problem!.Detail);
        Assert.DoesNotContain("secret-token", await response.Content.ReadAsStringAsync());
    }
}
