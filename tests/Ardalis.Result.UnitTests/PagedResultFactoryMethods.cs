using FluentAssertions;
using Xunit;

namespace Ardalis.Result.UnitTests;

// Runs on every target framework (including net48), independent of IResultFactory<TSelf>.
public class PagedResultFactoryMethods
{
    [Fact]
    public void NotFoundReturnsPagedResultWithNullPagedInfo()
    {
        PagedResult<string> result = PagedResult<string>.NotFound("missing");

        result.Status.Should().Be(ResultStatus.NotFound);
        result.Errors.Should().Equal("missing");
        result.PagedInfo.Should().BeNull();
    }

    [Fact]
    public void ParameterlessNotFoundReturnsPagedResultWithNoErrors()
    {
        PagedResult<string> result = PagedResult<string>.NotFound();

        result.Status.Should().Be(ResultStatus.NotFound);
        result.Errors.Should().BeEmpty();
        result.PagedInfo.Should().BeNull();
    }

    [Fact]
    public void InvalidReturnsPagedResultWithValidationErrors()
    {
        var error = new ValidationError("PageSize", "Page size must be at most 100");

        PagedResult<string> result = PagedResult<string>.Invalid(error);

        result.Status.Should().Be(ResultStatus.Invalid);
        result.ValidationErrors.Should().ContainSingle().Which.Should().Be(error);
        result.PagedInfo.Should().BeNull();
    }

    [Fact]
    public void ErrorReturnsPagedResultWithCorrelationId()
    {
        PagedResult<string> result = PagedResult<string>.Error(new ErrorList(["boom"], "abc-123"));

        result.Status.Should().Be(ResultStatus.Error);
        result.Errors.Should().Equal("boom");
        result.CorrelationId.Should().Be("abc-123");
        result.PagedInfo.Should().BeNull();
    }
}
