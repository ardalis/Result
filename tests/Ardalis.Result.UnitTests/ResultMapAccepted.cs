using System.Threading.Tasks;
using Xunit;

namespace Ardalis.Result.UnitTests;

public class ResultMapAccepted
{
    private static Result<int> Generic() => Result<int>.Accepted(42, "queued", "abc-123", "/status/42");
    private static Result Void() => Result.AcceptedWithMetadata("queued", "abc-123", "/status/42");

    [Fact]
    public void MapsGenericResult() => AssertMapped(Generic().Map(v => v.ToString()));

    [Fact]
    public void MapsVoidResult() => AssertMapped(Void().Map(() => "42"));

    [Fact]
    public async Task MapsGenericResultAsync() =>
        AssertMapped(await Generic().MapAsync(v => Task.FromResult(v.ToString())));

    [Fact]
    public async Task MapsGenericResultTaskWithAsyncFunction() =>
        AssertMapped(await Task.FromResult(Generic()).MapAsync(v => Task.FromResult(v.ToString())));

    [Fact]
    public async Task MapsGenericResultTaskWithSyncFunction() =>
        AssertMapped(await Task.FromResult(Generic()).MapAsync(v => v.ToString()));

    [Fact]
    public async Task MapsVoidResultAsync() =>
        AssertMapped(await Void().MapAsync(() => Task.FromResult("42")));

    [Fact]
    public async Task MapsVoidResultTaskWithAsyncFunction() =>
        AssertMapped(await Task.FromResult(Void()).MapAsync(() => Task.FromResult("42")));

    [Fact]
    public async Task MapsVoidResultTaskWithSyncFunction() =>
        AssertMapped(await Task.FromResult(Void()).MapAsync(() => "42"));

    [Fact]
    public void MapsGenericResultToVoidResult()
    {
        Result actual = Generic().Map();

        AssertMetadata(actual);
    }

    private static void AssertMapped(Result<string> actual)
    {
        Assert.Equal("42", actual.Value);
        AssertMetadata(actual);
    }

    private static void AssertMetadata<T>(Result<T> actual)
    {
        Assert.Equal(ResultStatus.Accepted, actual.Status);
        Assert.Equal("queued", actual.SuccessMessage);
        Assert.Equal("abc-123", actual.CorrelationId);
        Assert.Equal("/status/42", actual.Location);
    }
}
