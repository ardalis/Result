using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Ardalis.Result.AspNetCore.UnitTests;

public class ResultExtensionsToActionResultAccepted
{
    [Fact]
    public async Task ReturnsValueWithStatus202()
    {
        var controller = CreateController();

        await Execute(controller, controller.ToActionResult(Result<string>.Accepted("operation-42")).Result);

        Assert.Equal(202, controller.Response.StatusCode);
        Assert.Equal("operation-42", ReadBody(controller));
        Assert.False(controller.Response.Headers.ContainsKey("Location"));
    }

    [Fact]
    public async Task ReturnsEmptyBodyForVoidResult()
    {
        var controller = CreateController();

        await Execute(controller, controller.ToActionResult(Result.Accepted()));

        Assert.Equal(202, controller.Response.StatusCode);
        Assert.Equal(0, controller.Response.Body.Length);
        Assert.False(controller.Response.Headers.ContainsKey("Location"));
    }

    [Theory]
    [InlineData("status/42", "https://localhost:5001/status/42")]
    [InlineData("/status/42", "https://localhost:5001/status/42")]
    [InlineData("/status?id=42", "https://localhost:5001/status?id=42")]
    [InlineData("https://jobs.example.com/status/42", "https://jobs.example.com/status/42")]
    public async Task SetsLocationHeader(string location, string expected)
    {
        var controller = CreateController();

        await Execute(controller, controller.ToActionResult(Result<int>.Accepted(42, location: location)).Result);

        Assert.Equal(202, controller.Response.StatusCode);
        Assert.Equal(expected, controller.Response.Headers["Location"].ToString());
    }

    [Fact]
    public void UsesConfiguredStatusCodeAndResponseObject()
    {
        var controller = CreateController(new ResultStatusMap()
            .AddDefaultMap()
            .For(ResultStatus.Accepted, HttpStatusCode.OK, opts => opts
                .With((ctrl, result) => $"custom {result.GetValue()}")));

        var actionResult = controller.ToActionResult(Result<int>.Accepted(42, location: "/status/42"));

        var acceptedResult = Assert.IsType<AcceptedResult>(actionResult.Result);
        Assert.Equal(200, acceptedResult.StatusCode);
        Assert.Equal("custom 42", acceptedResult.Value);
        Assert.Equal("https://localhost:5001/status/42", acceptedResult.Location);
    }

    private static Task Execute(ControllerBase controller, ActionResult actionResult)
        => actionResult.ExecuteResultAsync(controller.ControllerContext);

    // MVC writes string values as text/plain.
    private static string ReadBody(ControllerBase controller)
    {
        controller.Response.Body.Position = 0;
        return new StreamReader(controller.Response.Body).ReadToEnd();
    }

    private static TestController CreateController(ResultStatusMap map = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddControllers();

        var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        httpContext.Request.Scheme = "https";
        httpContext.Request.Host = new HostString("localhost", 5001);
        httpContext.Response.Body = new MemoryStream();

        var controller = new TestController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext,
                RouteData = new Microsoft.AspNetCore.Routing.RouteData(),
                ActionDescriptor = new ControllerActionDescriptor()
            }
        };
        if (map != null)
            controller.ControllerContext.ActionDescriptor.Properties[ResultConvention.RESULT_STATUS_MAP_PROP] = map;

        return controller;
    }

    public class TestController : ControllerBase
    {
    }
}
