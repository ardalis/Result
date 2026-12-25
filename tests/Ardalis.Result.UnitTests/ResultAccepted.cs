using System.Text.Json;
using Xunit;

namespace Ardalis.Result.UnitTests;

public class ResultAccepted
{
    [Fact]
    public void GenericFactorySetsValueAndLeavesMetadataEmpty()
    {
        var result = Result<int>.Accepted(42);

        Assert.Equal(ResultStatus.Accepted, result.Status);
        Assert.True(result.IsSuccess);
        Assert.True(result.IsAccepted());
        Assert.Equal(42, result.Value);
        Assert.Equal(string.Empty, result.SuccessMessage);
        Assert.Equal(string.Empty, result.CorrelationId);
        Assert.Equal(string.Empty, result.Location);
    }

    [Fact]
    public void GenericFactorySetsMetadata()
    {
        AssertMetadata(Result<int>.Accepted(42, "queued", "abc-123", "/status/42"));
    }

    [Fact]
    public void VoidFactoryWithValueSetsMetadata()
    {
        Result<int> result = Result.Accepted(42, "queued", "abc-123", "/status/42");

        AssertMetadata(result);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void VoidFactoryTreatsSingleStringAsValue()
    {
        Result<string> result = Result.Accepted("operation-42");

        Assert.Equal("operation-42", result.Value);
        Assert.Equal(string.Empty, result.SuccessMessage);
    }

    [Fact]
    public void VoidFactoryWithoutValue()
    {
        Result result = Result.Accepted();

        Assert.Equal(ResultStatus.Accepted, result.Status);
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value);
    }

    [Fact]
    public void VoidFactoryWithMetadata()
    {
        Result result = Result.AcceptedWithMetadata("queued", "abc-123", "/status/42");

        AssertMetadata(result);
    }

    [Fact]
    public void ConvertingVoidResultToGenericKeepsMetadata()
    {
        Result<int> result = Result.AcceptedWithMetadata("queued", "abc-123", "/status/42");

        AssertMetadata(result);
    }

    [Fact]
    public void ToPagedResultKeepsMetadata()
    {
        var result = Result<int>.Accepted(42, "queued", "abc-123", "/status/42")
            .ToPagedResult(new PagedInfo(1, 10, 1, 1));

        AssertMetadata(result);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void SurvivesJsonRoundTrip()
    {
        var json = JsonSerializer.Serialize(Result<int>.Accepted(42, "queued", "abc-123", "/status/42"));

        var result = JsonSerializer.Deserialize<Result<int>>(json);

        AssertMetadata(result);
        Assert.Equal(42, result.Value);
    }

    private static void AssertMetadata<T>(Result<T> result)
    {
        Assert.Equal(ResultStatus.Accepted, result.Status);
        Assert.True(result.IsSuccess);
        Assert.Equal("queued", result.SuccessMessage);
        Assert.Equal("abc-123", result.CorrelationId);
        Assert.Equal("/status/42", result.Location);
    }
}
