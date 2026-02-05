using CSharpFunctionalExtensions;
using FluentValidation;
using FluentValidation.Results;

namespace BookLibraryCleanArchitecture.Application.Extensions
{
    public static class ValidationExtensions
    {
        /// <summary>
        /// Validates using provided fluent validator, parses and returns a ValidationError object if validation fails
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="instance"></param>
        /// <param name="validator"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public static async Task<Result<bool, Shared.Errors.General.ValidationException>> ValidateAsync<T>(this T instance, AbstractValidator<T> validator, CancellationToken cancellationToken = default)
        {
            ValidationResult validationResult = await validator.ValidateAsync(instance, cancellationToken);
            if (!validationResult.IsValid)
            {
                
                var validationErrors = validationResult.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).ToArray()
                    );
                return new Shared.Errors.General.ValidationException(validationErrors);   
            }
            return true;
        }
    }
}
