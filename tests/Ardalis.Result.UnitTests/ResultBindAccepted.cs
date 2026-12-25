using System;
using System.Threading.Tasks;
using Xunit;

namespace Ardalis.Result.UnitTests;

public class ResultBindAccepted
{
    private static Result<int> Generic() => Result<int>.Accepted(42);
    private static Result Void() => Result.AcceptedWithMetadata(correlationId: "abc-123");

    [Fact]
    public void GenericToGeneric() =>
        AssertBound(Generic().Bind(v => Result<string>.Success(v.ToString())));

    [Fact]
    public void VoidToGeneric() =>
        AssertBound(Void().Bind(r => Result<string>.Success(r.CorrelationId)), "abc-123");

    [Fact]
    public void GenericToVoid() =>
        AssertBound(Generic().Bind(v => Result.SuccessWithMessage(v.ToString())));

    [Fact]
    public async Task GenericTaskToGenericTask() =>
        AssertBound(await Task.FromResult(Generic())
            .BindAsync(v => Task.FromResult(Result<string>.Success(v.ToString()))));

    [Fact]
    public async Task GenericTaskToVoidTask() =>
        AssertBound(await Task.FromResult(Generic())
            .BindAsync(v => Task.FromResult(Result.SuccessWithMessage(v.ToString()))));

    [Fact]
    public async Task GenericToVoidTask() =>
        AssertBound(await Generic()
            .BindAsync(v => Task.FromResult(Result.SuccessWithMessage(v.ToString()))));

    [Fact]
    public async Task GenericToVoidTaskWithDestinationTypeParameter() =>
        AssertBound(await Generic()
            .BindAsync<int, string>((Func<int, Task<Result>>)(v => Task.FromResult(Result.SuccessWithMessage(v.ToString())))));

    [Fact]
    public async Task GenericToGenericTask() =>
        AssertBound(await Generic()
            .BindAsync(v => Task.FromResult(Result<string>.Success(v.ToString()))));

    [Fact]
    public async Task VoidToVoidTask() =>
        AssertBound(await Void()
            .BindAsync(r => Task.FromResult(Result.SuccessWithMessage(r.CorrelationId))), "abc-123");

    [Fact]
    public async Task VoidTaskToVoidTask() =>
        AssertBound(await Task.FromResult(Void())
            .BindAsync(r => Task.FromResult(Result.SuccessWithMessage(r.CorrelationId))), "abc-123");

    [Fact]
    public async Task VoidTaskToGenericTask() =>
        AssertBound(await Task.FromResult(Void())
            .BindAsync(r => Task.FromResult(Result<string>.Success(r.CorrelationId))), "abc-123");

    [Fact]
    public async Task GenericTaskToGeneric() =>
        AssertBound(await Task.FromResult(Generic())
            .BindAsync(v => Result<string>.Success(v.ToString())));

    [Fact]
    public async Task GenericTaskToVoid() =>
        AssertBound(await Task.FromResult(Generic())
            .BindAsync(v => Result.SuccessWithMessage(v.ToString())));

    private static void AssertBound(Result<string> actual, string expected = "42")
    {
        Assert.Equal(ResultStatus.Ok, actual.Status);
        Assert.Equal(expected, actual.Value);
    }

    private static void AssertBound(Result actual, string expected = "42")
    {
        Assert.Equal(ResultStatus.Ok, actual.Status);
        Assert.Equal(expected, actual.SuccessMessage);
    }
}
