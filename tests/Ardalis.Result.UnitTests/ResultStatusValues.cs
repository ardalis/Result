using Xunit;

namespace Ardalis.Result.UnitTests;

public class ResultStatusValues
{
    // Consumers persist and serialize the numeric values, so new members must be appended.
    [Theory]
    [InlineData(ResultStatus.Ok, 0)]
    [InlineData(ResultStatus.Created, 1)]
    [InlineData(ResultStatus.Error, 2)]
    [InlineData(ResultStatus.Forbidden, 3)]
    [InlineData(ResultStatus.Unauthorized, 4)]
    [InlineData(ResultStatus.Invalid, 5)]
    [InlineData(ResultStatus.NotFound, 6)]
    [InlineData(ResultStatus.NoContent, 7)]
    [InlineData(ResultStatus.Conflict, 8)]
    [InlineData(ResultStatus.CriticalError, 9)]
    [InlineData(ResultStatus.Unavailable, 10)]
    [InlineData(ResultStatus.Accepted, 11)]
    public void NumericValuesAreStable(ResultStatus status, int expected)
    {
        Assert.Equal(expected, (int)status);
    }
}
