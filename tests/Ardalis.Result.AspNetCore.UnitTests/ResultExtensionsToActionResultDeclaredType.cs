using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text.Json.Serialization;
using Xunit;

namespace Ardalis.Result.AspNetCore.UnitTests;

public class ResultExtensionsToActionResultDeclaredType
{
    private const string DOG_JSON = """{"$type":"dog","breed":"Husky","name":"Rex"}""";

    public static TheoryData<Result<Animal>> SuccessResults => new()
    {
        Result<Animal>.Success(new Dog()),
        Result<Animal>.Created(new Dog()),
        Result<Animal>.Created(new Dog(), "/animals/1")
    };

    [Theory]
    [MemberData(nameof(SuccessResults))]
    public async Task ToActionResult_WritesTypeDiscriminator(Result<Animal> result)
    {
        var controller = CreateController();

        var body = await ExecuteAsync(controller, result.ToActionResult(controller).Result!);

        Assert.Equal(DOG_JSON, body);
    }

    [Theory]
    [MemberData(nameof(SuccessResults))]
    public async Task TranslateResultToActionResult_WritesTypeDiscriminator(Result<Animal> result)
    {
        var controller = CreateController();
        var context = new ActionExecutedContext(controller.ControllerContext, [], controller)
        {
            Result = new ObjectResult(result)
        };

        new TranslateResultToActionResultAttribute().OnActionExecuted(context);
        var body = await ExecuteAsync(controller, context.Result);

        Assert.Equal(DOG_JSON, body);
    }

    [Fact]
    public async Task NonPolymorphicBaseType_WritesDerivedProperties()
    {
        var controller = CreateController();

        var actionResult = Result<Shape>.Success(new Circle()).ToActionResult(controller);

        Assert.Equal("""{"radius":2,"name":"circle"}""", await ExecuteAsync(controller, actionResult.Result!));
    }

    [Theory]
    [MemberData(nameof(SuccessResults))]
    public void ConfiguredResponseObject_DoesNotSetDeclaredType(Result<Animal> result)
    {
        var controller = CreateController();
        controller.ControllerContext.ActionDescriptor.Properties[ResultConvention.RESULT_STATUS_MAP_PROP] = new ResultStatusMap()
            .For(result.Status, HttpStatusCode.OK, opts => opts.With((ctrl, res) => new Circle()));

        var objectResult = Assert.IsAssignableFrom<ObjectResult>(result.ToActionResult(controller).Result);

        Assert.IsType<Circle>(objectResult.Value);
        Assert.Null(objectResult.DeclaredType);
    }

    private static TestController CreateController()
    {
        var services = new ServiceCollection().AddLogging();
        services.AddControllers();

        var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        httpContext.Request.Scheme = "https";
        httpContext.Request.Host = new HostString("localhost");
        httpContext.Response.Body = new MemoryStream();

        return new TestController
        {
            ControllerContext = new(new ActionContext(httpContext, new RouteData(), new ControllerActionDescriptor()))
        };
    }

    private static async Task<string> ExecuteAsync(ControllerBase controller, IActionResult actionResult)
    {
        await actionResult.ExecuteResultAsync(controller.ControllerContext);

        controller.Response.Body.Position = 0;
        return await new StreamReader(controller.Response.Body).ReadToEndAsync();
    }

    [JsonDerivedType(typeof(Dog), "dog")]
    public class Animal { public string Name { get; set; } = "Rex"; }

    public class Dog : Animal { public string Breed { get; set; } = "Husky"; }

    public class Shape { public string Name { get; set; } = "circle"; }

    public class Circle : Shape { public int Radius { get; set; } = 2; }

    public class TestController : ControllerBase { }
}
