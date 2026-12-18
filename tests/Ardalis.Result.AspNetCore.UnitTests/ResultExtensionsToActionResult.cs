using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using System.Net;
using Xunit;

namespace Ardalis.Result.AspNetCore.UnitTests;

public class ResultExtensionsToActionResult
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public void Ok_UsesActionDescriptorProperties(bool controllerDescriptor, bool configuredMap, bool callOnResult)
    {
        var controller = new TestController
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        controller.Request.Method = "POST";
        ActionContext actionContext = controller.ControllerContext;
        actionContext.ActionDescriptor = controllerDescriptor ? new ControllerActionDescriptor() : new ActionDescriptor();
        if (configuredMap)
        {
            actionContext.ActionDescriptor.Properties[ResultConvention.RESULT_STATUS_MAP_PROP] = new ResultStatusMap()
                .AddDefaultMap()
                .For(ResultStatus.Ok, HttpStatusCode.OK, opts => opts
                    .For("POST", HttpStatusCode.Accepted)
                    .With((ctrl, result) => new Envelope(result.GetValue())));
        }

        var result = Result<string>.Success("hello");
        var actionResult = callOnResult ? result.ToActionResult(controller) : controller.ToActionResult(result);

        var objectResult = Assert.IsType<ObjectResult>(actionResult.Result);
        Assert.Equal(configuredMap ? 202 : 200, objectResult.StatusCode);
        Assert.Equal("hello", configuredMap ? Assert.IsType<Envelope>(objectResult.Value).Data : objectResult.Value);

        var nonGenericResult = Result.Success();
        var nonGenericActionResult = callOnResult
            ? nonGenericResult.ToActionResult(controller)
            : controller.ToActionResult(nonGenericResult);

        if (configuredMap)
        {
            var nonGenericObjectResult = Assert.IsType<ObjectResult>(nonGenericActionResult);
            Assert.Equal(202, nonGenericObjectResult.StatusCode);
            Assert.Null(Assert.IsType<Envelope>(nonGenericObjectResult.Value).Data);
        }
        else
        {
            Assert.Equal(200, Assert.IsType<StatusCodeResult>(nonGenericActionResult).StatusCode);
        }
    }

    [Fact]
    public void Ok_UsesConfiguredResponseObject()
    {
        var controller = CreateController(new ResultStatusMap()
            .AddDefaultMap()
            .For(ResultStatus.Ok, HttpStatusCode.OK, opts => opts
                .With((ctrl, result) => new Envelope(result.GetValue()))));

        var actionResult = controller.ToActionResult(Result<string>.Success("hello"));

        var objectResult = Assert.IsAssignableFrom<ObjectResult>(actionResult.Result);
        Assert.Equal(200, objectResult.StatusCode);
        var envelope = Assert.IsType<Envelope>(objectResult.Value);
        Assert.Equal("hello", envelope.Data);
    }

    [Fact]
    public void Ok_ForNonGenericResult_UsesConfiguredResponseObject()
    {
        var controller = CreateController(new ResultStatusMap()
            .AddDefaultMap()
            .For(ResultStatus.Ok, HttpStatusCode.OK, opts => opts
                .With((ctrl, result) => new Envelope("custom"))));

        var actionResult = controller.ToActionResult(Result.Success());

        var objectResult = Assert.IsAssignableFrom<ObjectResult>(actionResult);
        Assert.Equal(200, objectResult.StatusCode);
        var envelope = Assert.IsType<Envelope>(objectResult.Value);
        Assert.Equal("custom", envelope.Data);
    }

    [Fact]
    public void Ok_WithoutConfiguredResponseObject_ReturnsValue()
    {
        var controller = CreateController(new ResultStatusMap().AddDefaultMap());

        var actionResult = controller.ToActionResult(Result<string>.Success("hello"));

        var objectResult = Assert.IsAssignableFrom<ObjectResult>(actionResult.Result);
        Assert.Equal(200, objectResult.StatusCode);
        Assert.Equal("hello", objectResult.Value);
    }

    [Fact]
    public void Created_UsesConfiguredResponseObject()
    {
        var controller = CreateController(new ResultStatusMap()
            .AddDefaultMap()
            .For(ResultStatus.Created, HttpStatusCode.Created, opts => opts
                .With((ctrl, result) => new Envelope(result.GetValue()))));

        var actionResult = controller.ToActionResult(Result<string>.Created("hello", "/items/1"));

        var createdResult = Assert.IsType<CreatedResult>(actionResult.Result);
        Assert.EndsWith("/items/1", createdResult.Location);
        var envelope = Assert.IsType<Envelope>(createdResult.Value);
        Assert.Equal("hello", envelope.Data);
    }

    [Fact]
    public void Created_WithoutConfiguredResponseObject_ReturnsValue()
    {
        var controller = CreateController(new ResultStatusMap().AddDefaultMap());

        var actionResult = controller.ToActionResult(Result<string>.Created("hello", "/items/1"));

        var createdResult = Assert.IsType<CreatedResult>(actionResult.Result);
        Assert.EndsWith("/items/1", createdResult.Location);
        Assert.Equal("hello", createdResult.Value);
    }

    private static TestController CreateController(ResultStatusMap map)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "https";
        httpContext.Request.Host = new HostString("localhost");

        var controller = new TestController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext,
                ActionDescriptor = new ControllerActionDescriptor()
            }
        };
        controller.ControllerContext.ActionDescriptor.Properties[ResultConvention.RESULT_STATUS_MAP_PROP] = map;

        return controller;
    }

    public class Envelope
    {
        public Envelope(object data) => Data = data;

        public object Data { get; }
    }

    public class TestController : ControllerBase
    {
    }
}
