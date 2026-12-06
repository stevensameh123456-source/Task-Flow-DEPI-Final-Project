using FluentValidation;
using TaskFlow.Services.Common.Exceptions;

namespace TaskFlow.Services.Common.Validation;

public static class ValidatorExtensions
{
    /// <summary>Runs the validator. When the request is not valid, throws a ValidationFailedException that carries every message.</summary>
    public static async Task EnsureValidAsync<T>(this IValidator<T> validator, T request)
    {
        var result = await validator.ValidateAsync(request);
        if (!result.IsValid)
            throw new ValidationFailedException(result.Errors.Select(e => e.ErrorMessage).Distinct().ToList());
    }
}
