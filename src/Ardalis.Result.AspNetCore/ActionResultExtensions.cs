using System;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace Ardalis.Result.AspNetCore
{
    /// <summary>
    /// Extensions to support converting Result to an ActionResult
    /// </summary>
    public static partial class ResultExtensions
    {
        /// <summary>
        /// Convert a <see cref="Result{T}"/> to a <see cref="ActionResult"/>
        /// </summary>
        /// <typeparam name="T">The value being returned</typeparam>
        /// <param name="controller">The controller this is called from</param>
        /// <param name="result">The Result to convert to an ActionResult</param>
        /// <returns></returns>
        public static ActionResult<T> ToActionResult<T>(this Result<T> result, ControllerBase controller)
            => controller.ToActionResult((IResult)result);

        /// <summary>
        /// Convert a <see cref="Result"/> to a <see cref="ActionResult"/>
        /// </summary>
        /// <param name="controller">The controller this is called from</param>
        /// <param name="result">The Result to convert to an ActionResult</param>
        /// <returns></returns>
        public static ActionResult ToActionResult(this Result result, ControllerBase controller)
            => controller.ToActionResult((IResult)result);

        /// <summary>
        /// Convert a <see cref="Result{T}"/> to a <see cref="ActionResult"/>
        /// </summary>
        /// <typeparam name="T">The value being returned</typeparam>
        /// <param name="controller">The controller this is called from</param>
        /// <param name="result">The Result to convert to an ActionResult</param>
        /// <returns></returns>
        public static ActionResult<T> ToActionResult<T>(this ControllerBase controller, Result<T> result)
            => controller.ToActionResult((IResult)result);

        /// <summary>
        /// Convert a <see cref="Result"/> to a <see cref="ActionResult"/>
        /// </summary>
        /// <param name="controller">The controller this is called from</param>
        /// <param name="result">The Result to convert to an ActionResult</param>
        /// <returns></returns>
        public static ActionResult ToActionResult(this ControllerBase controller, Result result)
            => controller.ToActionResult((IResult)result);

        internal static ActionResult ToActionResult(this ControllerBase controller, IResult result)
        {
            var actionProps = ((ActionContext)controller.ControllerContext).ActionDescriptor.Properties;

            var resultStatusMap = actionProps.ContainsKey(ResultConvention.RESULT_STATUS_MAP_PROP)
                ? (actionProps[ResultConvention.RESULT_STATUS_MAP_PROP] as ResultStatusMap)
                : new ResultStatusMap().AddDefaultMap();

            var resultStatusOptions = resultStatusMap[result.Status];
            var statusCode = (int)resultStatusOptions.GetStatusCode(controller.HttpContext.Request.Method);

            switch (result.Status)
            {
                case ResultStatus.Ok:
                    if (resultStatusOptions.GetResponseObject != null)
                        return controller.StatusCode(statusCode, resultStatusOptions.GetResponseObject(controller, result));

                    return typeof(Result).IsInstanceOfType(result)
                        ? (ActionResult)controller.StatusCode(statusCode)
                        : controller.StatusCode(statusCode, result.GetValue());
                case ResultStatus.Created:
                    var createdValue = resultStatusOptions.GetResponseObject != null
                        ? resultStatusOptions.GetResponseObject(controller, result)
                        : result.GetValue();

                    if(string.IsNullOrEmpty(result.Location))
                        return controller.Created((string?)null, createdValue);
                    
                    var httpRequest = controller.HttpContext.Request;
                    var locationUri = new UriBuilder(httpRequest.Scheme, 
                        httpRequest.Host.Host, 
                        httpRequest.Host.Port ?? -1,
                        result.Location).Uri.AbsoluteUri;

                    return controller.Created(locationUri, createdValue);
                default:
                    if (resultStatusOptions.ResponseType == null)
                        return controller.StatusCode(statusCode);

                    var responseObject = resultStatusOptions.GetResponseObject(controller, result);

                    if (responseObject is ProblemDetails problemDetails)
                    {
                        // Populate ProblemDetails.Status to match the resolved HTTP status code (RFC 7807 section 3.1),
                        // honoring any custom status-code mapping. Only set when unset to respect explicit values.
                        if (problemDetails.Status is null)
                            problemDetails.Status = statusCode;

                        // Invoke the optional global customization hook (if configured), as the Minimal API
                        // ToMinimalApiResult path already does, so consumers can localize/customize the
                        // ProblemDetails Title/Detail on the MVC path too. See ResultProblemDetailsOptions.
                        // Null by default, leaving the library's formatting unchanged.
                        ResultProblemDetailsOptions.Customize?.Invoke(new ResultProblemDetailsContext
                        {
                            ResultStatus = result.Status,
                            StatusCode = statusCode,
                            Result = result,
                            ProblemDetails = problemDetails
                        });
                    }

                    return controller.StatusCode(statusCode, responseObject);
            }
        }
    }
}
