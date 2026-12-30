#if NET6_0_OR_GREATER

using System;

using Ardalis.Result.AspNetCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Xunit;

namespace Ardalis.Result.AspNetCore.UnitTests;

// Shares the non-parallel collection with MinimalApiResultProblemDetailsCustomizationTests:
// ResultProblemDetailsOptions.Customize is a process-wide static, so these tests must not run
// in parallel with any other test that installs or observes the hook.
[Collection(nameof(MinimalApiResultProblemDetailsCustomizationTests))]
public class ActionResultProblemDetailsCustomizationTests : IDisposable
{
    // Customize is global static; reset after every test so cases stay isolated.
    public void Dispose() => ResultProblemDetailsOptions.Customize = null;

    [Fact]
    public void WithoutCustomization_DefaultTitleAndDetailAreUnchanged()
    {
        ResultProblemDetailsOptions.Customize = null;

        var problemDetails = ExtractProblemDetails(Result<int>.Error("boom"));

        Assert.Equal("Something went wrong.", problemDetails.Title);
        Assert.StartsWith("Next error(s) occurred:", problemDetails.Detail);
        Assert.Equal(422, problemDetails.Status);
    }

    [Fact]
    public void Customize_CanRewriteTitleAndDetail()
    {
        ResultProblemDetailsOptions.Customize = context =>
        {
            context.ProblemDetails.Title = "Custom title";
            context.ProblemDetails.Detail = string.Join("; ", context.Result.Errors);
        };

        var problemDetails = ExtractProblemDetails(Result<int>.Error("boom"));

        Assert.Equal("Custom title", problemDetails.Title);
        Assert.Equal("boom", problemDetails.Detail);
    }

    [Fact]
    public void Customize_ReceivesResultStatusAndStatusCode()
    {
        ResultProblemDetailsContext captured = null;
        ResultProblemDetailsOptions.Customize = context => captured = context;

        ExtractProblemDetails(Result<int>.NotFound("missing"));

        Assert.NotNull(captured);
        Assert.Equal(ResultStatus.NotFound, captured.ResultStatus);
        Assert.Equal(404, captured.StatusCode);
        Assert.Equal("Resource not found.", captured.ProblemDetails.Title);
    }

    [Fact]
    public void Customize_AppliesToValidationProblemDetails()
    {
        ResultProblemDetailsOptions.Customize = context =>
            context.ProblemDetails.Title = "Custom validation title";

        var problemDetails = ExtractProblemDetails(
            Result<int>.Invalid(new ValidationError("Name", "Name is required.")));

        var validationProblemDetails = Assert.IsType<ValidationProblemDetails>(problemDetails);
        Assert.Equal("Custom validation title", validationProblemDetails.Title);
        Assert.Equal(400, validationProblemDetails.Status);
    }

    private static ProblemDetails ExtractProblemDetails(Result<int> result)
    {
        var controller = new TestController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext(),
                ActionDescriptor = new ControllerActionDescriptor()
            }
        };

        var actionResult = controller.ToActionResult(result);

        var objectResult = Assert.IsType<ObjectResult>(actionResult.Result);
        return Assert.IsAssignableFrom<ProblemDetails>(objectResult.Value);
    }

    private class TestController : ControllerBase;
}
#endif
