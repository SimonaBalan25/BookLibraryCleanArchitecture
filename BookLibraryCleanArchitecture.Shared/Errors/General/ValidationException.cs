using Microsoft.AspNetCore.Http;

namespace BookLibraryCleanArchitecture.Shared.Errors.General
{
    public class ValidationException : Exception
    {
        public IDictionary<string, string[]>? Errors { get; }
        public string? Code { get; }

        public int? StatusCode { get; set; }

        public bool IsFieldLevel => Errors is not null && Code is null;
        public bool IsGeneral => Code is not null;

        public ValidationException(IDictionary<string, string[]> errors)
            : base("One or more validation failures occurred.")
        {
            Errors = errors;
        }

        public ValidationException(string code, string message)
            : base(message)
        {
            Code = code;
        }

        public ValidationException(string code, string detail, int statusCode)
            : base(detail)
        {
            Code = code;
            StatusCode = statusCode;
        }
    }
}
