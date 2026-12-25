using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Ardalis.Result.AspNetCore.UnitTests;

public class ResultConventionAccepted : BaseResultConventionTest
{
    [Fact]
    public void DefaultMapContainsAcceptedButDoesNotListItOnEveryEndpoint()
    {
        var map = new ResultStatusMap().AddDefaultMap();
        var actionModel = new ActionModelBuilder()
            .AddActionFilter(new TranslateResultToActionResultAttribute())
            .GetActionModel(nameof(TestController.ResultString));

        new ResultConvention(map).Apply(actionModel);

        Assert.True(map.ContainsKey(ResultStatus.Accepted));
        Assert.DoesNotContain(actionModel.Filters, f => f is ProducesResponseTypeAttribute { StatusCode: 202 });
    }
}
