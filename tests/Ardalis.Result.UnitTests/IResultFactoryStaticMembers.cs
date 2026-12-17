#if NET7_0_OR_GREATER
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Ardalis.Result.UnitTests;

public class IResultFactoryStaticMembers
{
    // Mirrors a MediatR/Immediate.Handlers pipeline behavior: generic code that only knows TResponse.
    private static Task<TResponse> ValidateThenContinue<TResponse>(
        IEnumerable<ValidationError> validationErrors,
        System.Func<Task<TResponse>> next)
        where TResponse : IResultFactory<TResponse>
    {
        var errors = new List<ValidationError>(validationErrors);
        if (errors.Count > 0)
        {
            return Task.FromResult(TResponse.Invalid(errors));
        }
        return next();
    }

    private static TResponse CreateNotFound<TResponse>(params string[] errors)
        where TResponse : IResultFactory<TResponse>
        => TResponse.NotFound(errors);

    private static readonly ValidationError SampleError = new("Name", "Name is required");

    [Fact]
    public async Task CreatesInvalidResultOfTForGenericResponse()
    {
        Result<string> result = await ValidateThenContinue(
            [SampleError],
            () => Task.FromResult(Result<string>.Success("ok")));

        result.Should().BeOfType<Result<string>>();
        result.Status.Should().Be(ResultStatus.Invalid);
        result.ValidationErrors.Should().ContainSingle().Which.Should().Be(SampleError);
    }

    [Fact]
    public async Task CreatesInvalidVoidResultForVoidResponse()
    {
        Result result = await ValidateThenContinue(
            [SampleError],
            () => Task.FromResult(Result.Success()));

        result.Should().BeOfType<Result>();
        result.Status.Should().Be(ResultStatus.Invalid);
        result.ValidationErrors.Should().ContainSingle().Which.Should().Be(SampleError);
    }

    [Fact]
    public async Task CallsNextWhenThereAreNoValidationErrors()
    {
        var result = await ValidateThenContinue(
            [],
            () => Task.FromResult(Result<int>.Success(42)));

        result.Status.Should().Be(ResultStatus.Ok);
        result.Value.Should().Be(42);
    }

    [Fact]
    public void CreatesNotFoundForResultOfT()
    {
        var result = CreateNotFound<Result<int>>("missing");

        result.Status.Should().Be(ResultStatus.NotFound);
        result.Errors.Should().Equal("missing");
    }

    [Fact]
    public void CreatesNotFoundForVoidResult()
    {
        var result = CreateNotFound<Result>("missing");

        result.Should().BeOfType<Result>();
        result.Status.Should().Be(ResultStatus.NotFound);
        result.Errors.Should().Equal("missing");
    }

    [Theory]
    [InlineData(ResultStatus.Error)]
    [InlineData(ResultStatus.Forbidden)]
    [InlineData(ResultStatus.Unauthorized)]
    [InlineData(ResultStatus.Conflict)]
    [InlineData(ResultStatus.CriticalError)]
    [InlineData(ResultStatus.Unavailable)]
    [InlineData(ResultStatus.NoContent)]
    public void CreatesEachStatusForResultOfTAndVoidResult(ResultStatus status)
    {
        Create<Result<string>>(status).Status.Should().Be(status);

        var voidResult = Create<Result>(status);
        voidResult.Should().BeOfType<Result>();
        voidResult.Status.Should().Be(status);
    }

    [Theory]
    [InlineData(ResultStatus.Error)]
    [InlineData(ResultStatus.Forbidden)]
    [InlineData(ResultStatus.Unauthorized)]
    [InlineData(ResultStatus.Conflict)]
    [InlineData(ResultStatus.CriticalError)]
    [InlineData(ResultStatus.Unavailable)]
    [InlineData(ResultStatus.NoContent)]
    public void CreatesEachStatusForPagedResultWithNullPagedInfo(ResultStatus status)
    {
        var result = Create<PagedResult<List<string>>>(status);

        result.Should().BeOfType<PagedResult<List<string>>>();
        result.Status.Should().Be(status);
        result.PagedInfo.Should().BeNull();
        result.Value.Should().BeNull();
    }

    [Fact]
    public async Task CreatesInvalidPagedResultForPagedResponse()
    {
        PagedResult<List<string>> result = await ValidateThenContinue(
            [SampleError],
            () => Task.FromResult(new PagedResult<List<string>>(new PagedInfo(1, 10, 1, 1), ["a"])));

        result.Should().BeOfType<PagedResult<List<string>>>();
        result.Status.Should().Be(ResultStatus.Invalid);
        result.ValidationErrors.Should().ContainSingle().Which.Should().Be(SampleError);
        result.PagedInfo.Should().BeNull();
    }

    [Fact]
    public void CreatesNotFoundForPagedResult()
    {
        var result = CreateNotFound<PagedResult<int>>("missing");

        result.Status.Should().Be(ResultStatus.NotFound);
        result.Errors.Should().Equal("missing");
        result.PagedInfo.Should().BeNull();
    }

    [Fact]
    public void CreatesErrorWithErrorListForPagedResult()
    {
        var result = CreateError<PagedResult<string>>(new ErrorList(["boom"], "abc-123"));

        result.Status.Should().Be(ResultStatus.Error);
        result.Errors.Should().Equal("boom");
        result.CorrelationId.Should().Be("abc-123");
        result.PagedInfo.Should().BeNull();
    }

    [Fact]
    public void CreatesErrorWithErrorListAndCorrelationId()
    {
        var result = CreateError<Result<string>>(new ErrorList(["boom"], "abc-123"));

        result.Status.Should().Be(ResultStatus.Error);
        result.Errors.Should().Equal("boom");
        result.CorrelationId.Should().Be("abc-123");
    }

    private static TResponse CreateError<TResponse>(ErrorList errors)
        where TResponse : IResultFactory<TResponse>
        => TResponse.Error(errors);

    private static TResponse Create<TResponse>(ResultStatus status)
        where TResponse : IResultFactory<TResponse>
        => status switch
        {
            ResultStatus.Error => TResponse.Error("error"),
            ResultStatus.Forbidden => TResponse.Forbidden("forbidden"),
            ResultStatus.Unauthorized => TResponse.Unauthorized("unauthorized"),
            ResultStatus.Conflict => TResponse.Conflict("conflict"),
            ResultStatus.CriticalError => TResponse.CriticalError("critical"),
            ResultStatus.Unavailable => TResponse.Unavailable("unavailable"),
            ResultStatus.NoContent => TResponse.NoContent(),
            _ => throw new System.ArgumentOutOfRangeException(nameof(status)),
        };
}
#endif
