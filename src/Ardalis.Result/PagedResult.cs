using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Ardalis.Result
{
    /// <summary>
    /// A <see cref="Result{T}"/> that also carries paging information.
    /// The non-success and Accepted factory methods re-declare those on <see cref="Result{T}"/> so they return a
    /// <see cref="PagedResult{T}"/>; those results have a null <see cref="PagedInfo"/>.
    /// </summary>
    public class PagedResult<T>(PagedInfo pagedInfo, T value) : Result<T>(value)
#if NET7_0_OR_GREATER
        , IResultFactory<PagedResult<T>>
#endif
    {
        [JsonInclude]
        public PagedInfo PagedInfo { get; init; } = pagedInfo;

        private static PagedResult<T> Failure(ResultStatus status, IEnumerable<string> errors = null)
            => new(null, default) { Status = status, Errors = errors ?? [] };

        /// <summary>
        /// The request was accepted for processing, but the processing has not been completed.
        /// </summary>
        /// <param name="value">Sets the Value property, such as an identifier the caller can use to track the operation.</param>
        /// <param name="successMessage">Sets the SuccessMessage property</param>
        /// <param name="correlationId">Sets the CorrelationId property</param>
        /// <param name="location">The URL where the status of the operation can be checked.</param>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> Accepted(T value, string successMessage = null, string correlationId = null, string location = null)
            => new(null, value)
            {
                Status = ResultStatus.Accepted,
                SuccessMessage = successMessage ?? string.Empty,
                CorrelationId = correlationId ?? string.Empty,
                Location = location ?? string.Empty
            };

        /// <summary>
        /// Represents an error that occurred during the execution of the service.
        /// </summary>
        /// <param name="error">An optional instance of ErrorList with list of string error messages and CorrelationId.</param>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> Error(ErrorList error = null) => new(null, default)
        {
            Status = ResultStatus.Error,
            CorrelationId = error?.CorrelationId ?? string.Empty,
            Errors = error?.ErrorMessages ?? []
        };

        /// <summary>
        /// Represents an error that occurred during the execution of the service, with a single error message.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> Error(string errorMessage) => Failure(ResultStatus.Error, [errorMessage]);

        /// <summary>
        /// Represents a validation error that prevents the underlying service from completing.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> Invalid(ValidationError validationError)
            => new(null, default) { Status = ResultStatus.Invalid, ValidationErrors = [validationError] };

        /// <summary>
        /// Represents validation errors that prevent the underlying service from completing.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> Invalid(params ValidationError[] validationErrors)
            => new(null, default) { Status = ResultStatus.Invalid, ValidationErrors = new List<ValidationError>(validationErrors) };

        /// <summary>
        /// Represents validation errors that prevent the underlying service from completing.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> Invalid(IEnumerable<ValidationError> validationErrors)
            => new(null, default) { Status = ResultStatus.Invalid, ValidationErrors = validationErrors };

        /// <summary>
        /// Represents the situation where a service was unable to find a requested resource.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> NotFound() => Failure(ResultStatus.NotFound);

        /// <summary>
        /// Represents the situation where a service was unable to find a requested resource.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> NotFound(params string[] errorMessages) => Failure(ResultStatus.NotFound, errorMessages);

        /// <summary>
        /// The user does not have permission to perform some action.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> Forbidden() => Failure(ResultStatus.Forbidden);

        /// <summary>
        /// The user does not have permission to perform some action.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> Forbidden(params string[] errorMessages) => Failure(ResultStatus.Forbidden, errorMessages);

        /// <summary>
        /// The user has not authenticated, or authentication failed.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> Unauthorized() => Failure(ResultStatus.Unauthorized);

        /// <summary>
        /// The user has not authenticated, or authentication failed.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> Unauthorized(params string[] errorMessages) => Failure(ResultStatus.Unauthorized, errorMessages);

        /// <summary>
        /// The request conflicts with the current state of a resource.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> Conflict() => Failure(ResultStatus.Conflict);

        /// <summary>
        /// The request conflicts with the current state of a resource.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> Conflict(params string[] errorMessages) => Failure(ResultStatus.Conflict, errorMessages);

        /// <summary>
        /// A critical error occurred; everything the user provided was valid, but the service could not complete.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> CriticalError(params string[] errorMessages) => Failure(ResultStatus.CriticalError, errorMessages);

        /// <summary>
        /// The service is unavailable; errors may be transient, so the caller may wish to retry.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> Unavailable(params string[] errorMessages) => Failure(ResultStatus.Unavailable, errorMessages);

        /// <summary>
        /// The request succeeded, but there is no content to return.
        /// </summary>
        /// <returns>A PagedResult<typeparamref name="T"/> with a null PagedInfo</returns>
        public new static PagedResult<T> NoContent() => Failure(ResultStatus.NoContent);
    }
}
