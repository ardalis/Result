using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Ardalis.Result.AspNetCore.UnitTests;

public class ResultExtensionsToMinimalApiResultAccepted
{
    [Fact]
    public async Task ReturnsValueAndLocationWithStatus202()
    {
        var response = await Execute(Result<int>.Accepted(42, location: "/status/42").ToMinimalApiResult());

        Assert.Equal(202, response.StatusCode);
        Assert.Equal("/status/42", response.Headers["Location"].ToString());
        Assert.Equal("42", ReadBody(response));
    }

    [Fact]
    public async Task OmitsLocationHeaderWhenNotSet()
    {
        var response = await Execute(Result<int>.Accepted(42).ToMinimalApiResult());

        Assert.Equal(202, response.StatusCode);
        Assert.False(response.Headers.ContainsKey("Location"));
        Assert.Equal("42", ReadBody(response));
    }

    [Fact]
    public async Task ReturnsEmptyBodyForVoidResult()
    {
        var response = await Execute(Result.AcceptedWithMetadata(location: "/status/42").ToMinimalApiResult());

        Assert.Equal(202, response.StatusCode);
        Assert.Equal("/status/42", response.Headers["Location"].ToString());
        Assert.Equal(string.Empty, ReadBody(response));
    }

    private static async Task<HttpResponse> Execute(Microsoft.AspNetCore.Http.IResult result)
    {
        var httpContext = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider()
        };
        httpContext.Response.Body = new MemoryStream();

        await result.ExecuteAsync(httpContext);

        return httpContext.Response;
    }

    private static string ReadBody(HttpResponse response)
    {
        response.Body.Position = 0;
        return new StreamReader(response.Body).ReadToEnd();
    }
}
