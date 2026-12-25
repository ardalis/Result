using Xunit;

namespace Ardalis.Result.UnitTests;

public class PagedResultAccepted
{
    [Fact]
    public void ReturnsPagedResultWithValueAndMetadata()
    {
        PagedResult<int> result = PagedResult<int>.Accepted(42, "queued", "abc-123", "/status/42");

        Assert.Equal(ResultStatus.Accepted, result.Status);
        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Equal("queued", result.SuccessMessage);
        Assert.Equal("abc-123", result.CorrelationId);
        Assert.Equal("/status/42", result.Location);
        Assert.Null(result.PagedInfo);
    }
}
