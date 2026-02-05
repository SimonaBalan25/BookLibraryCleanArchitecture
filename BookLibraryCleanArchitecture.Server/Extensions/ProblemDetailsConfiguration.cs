using BookLibraryCleanArchitecture.Shared.Errors.General;
using Hellang.Middleware.ProblemDetails;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System;
using System.Linq;

namespace BookLibraryCleanArchitecture.Server.Extensions
{
    public class ProblemDetailsConfiguration : IConfigureOptions<Hellang.Middleware.ProblemDetails.ProblemDetailsOptions>
    {
        private readonly ILogger<ProblemDetailsConfiguration> _logger;
        private readonly IHostEnvironment _currentEnv;

        public ProblemDetailsConfiguration(ILogger<ProblemDetailsConfiguration> logger, IHostEnvironment currentEnv)
        {
            _logger = logger;
            _currentEnv = currentEnv;
        }

        public void Configure(Hellang.Middleware.ProblemDetails.ProblemDetailsOptions options)
        {
            options.MapStatusCode = ctx => StatusCodeProblemDetails.Create(ctx.Response.StatusCode ==
                                                                           StatusCodes.Status405MethodNotAllowed
                                                                               ? StatusCodes.Status404NotFound
                                                                               : ctx.Response.StatusCode);

            options.IncludeExceptionDetails = (context, ex) =>
            {
                _logger.LogError(ex, $"An unhandled exception occurred: {ex.Message}");

                return _currentEnv.IsDevelopment();
            };

            options.Map<ValidationException>(GetValidationExceptionDetails);

            // Optional catch-all
            options.Map<Exception>(GetExceptionDetails);
        }

        private ProblemDetails GetValidationExceptionDetails(ValidationException ex)
        {
            if (ex.IsFieldLevel)
            {
                _logger.LogError($"More validation errors appeared: {string.Join("|", ex.Errors!
                        .SelectMany(kvp => kvp.Value.Select(msg => $"{msg}"))
                        .ToArray())}");

                return new ValidationProblemDetails(ex.Errors!)
                {
                    Title = "Validation Failed",
                    Status = ex.StatusCode != null ? ex.StatusCode : StatusCodes.Status400BadRequest,
                    Detail = ex.Message
                };
            }

            // General (non-property-based) validation error
            _logger.LogError($"An unhandled exception occurred: {ex.Message} \n" +
               $"Stack Trace: {ex.StackTrace}");
            return new ProblemDetails
            {
                Title = "Validation Error",
                Status = StatusCodes.Status400BadRequest,
                Detail = ex.Message,
                Extensions = { ["code"] = ex.Message }
            };
            
        }

        private ProblemDetails GetExceptionDetails(Exception exception)
        {
            _logger.LogError($"An unhandled exception occurred: {exception.Message} \n" +
                $"Stack Trace: {exception.StackTrace}");

            var details = new ProblemDetails
            {
                Title = "Internal Server Error",
                Status = StatusCodes.Status500InternalServerError,
                Type = "https://httpstatuses.com/500",
                Detail = exception.Message,
                Extensions =
                    {
                        ["code"] = "error.message.internalServerError"
                    }
            };

            return details;
        }
    }
}
