#if NET7_0_OR_GREATER
using System.Collections.Generic;

namespace Ardalis.Result
{
    /// <summary>
    /// Exposes the non-success factory methods of a result type as static abstract members,
    /// so generic code that only knows the result type (for example a MediatR pipeline behavior
    /// whose TResponse is a Result or a Result&lt;T&gt;) can create a failed result of that exact type.
    /// </summary>
    /// <typeparam name="TSelf">The result type being created, e.g. <see cref="Result"/> or <see cref="Result{T}"/>.</typeparam>
    /// <example>
    /// <code>
    /// public class ValidationBehavior&lt;TRequest, TResponse&gt; : IPipelineBehavior&lt;TRequest, TResponse&gt;
    ///     where TRequest : IRequest&lt;TResponse&gt;
    ///     where TResponse : IResultFactory&lt;TResponse&gt;
    /// {
    ///     // ...
    ///     if (errors.Any()) return TResponse.Invalid(errors);
    ///     return await next();
    /// }
    /// </code>
    /// </example>
    public interface IResultFactory<TSelf> where TSelf : IResultFactory<TSelf>
    {
        /// <summary>Creates a result with status <see cref="ResultStatus.Error"/>.</summary>
        static abstract TSelf Error(ErrorList error = null);

        /// <summary>Creates a result with status <see cref="ResultStatus.Error"/> and a single error message.</summary>
        static abstract TSelf Error(string errorMessage);

        /// <summary>Creates a result with status <see cref="ResultStatus.Invalid"/>.</summary>
        static abstract TSelf Invalid(ValidationError validationError);

        /// <summary>Creates a result with status <see cref="ResultStatus.Invalid"/>.</summary>
        static abstract TSelf Invalid(params ValidationError[] validationErrors);

        /// <summary>Creates a result with status <see cref="ResultStatus.Invalid"/>.</summary>
        static abstract TSelf Invalid(IEnumerable<ValidationError> validationErrors);

        /// <summary>Creates a result with status <see cref="ResultStatus.NotFound"/>.</summary>
        static abstract TSelf NotFound(params string[] errorMessages);

        /// <summary>Creates a result with status <see cref="ResultStatus.Forbidden"/>.</summary>
        static abstract TSelf Forbidden(params string[] errorMessages);

        /// <summary>Creates a result with status <see cref="ResultStatus.Unauthorized"/>.</summary>
        static abstract TSelf Unauthorized(params string[] errorMessages);

        /// <summary>Creates a result with status <see cref="ResultStatus.Conflict"/>.</summary>
        static abstract TSelf Conflict(params string[] errorMessages);

        /// <summary>Creates a result with status <see cref="ResultStatus.CriticalError"/>.</summary>
        static abstract TSelf CriticalError(params string[] errorMessages);

        /// <summary>Creates a result with status <see cref="ResultStatus.Unavailable"/>.</summary>
        static abstract TSelf Unavailable(params string[] errorMessages);

        /// <summary>Creates a result with status <see cref="ResultStatus.NoContent"/>.</summary>
        static abstract TSelf NoContent();
    }
}
#endif
