using Xunit;
using static Ardalis.Result.Result;

namespace Ardalis.Result.Shouldly.UnitTests.SuccessFullResults;

public class AcceptedResult
{
    [Fact]
    public void Accepted_ShouldBeSuccess()
    {
        Accepted().ShouldBeSuccess();
    }

    [Fact]
    public void AcceptedWithMetadata_ShouldBeSuccessWithMessage()
    {
        AcceptedWithMetadata("SUCCESS_MESSAGE", "CORRELATION_ID", "LOCATION").ShouldBeSuccessWithMessage("SUCCESS_MESSAGE");
    }
}
