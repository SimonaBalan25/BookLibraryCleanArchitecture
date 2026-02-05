using Microsoft.AspNetCore.Http;

namespace BookLibraryCleanArchitecture.Shared.Errors.General
{
    public class BusinessException : Exception
    {
        public string? Code { get; }
        public int? StatusCode { get; set; }

        public BusinessException(string code, string message)
            : base(message)
        {
            Code = code;
        }

        public BusinessException(string code, string detail, int statusCode)
            : base(detail)
        {
            Code = code;
            StatusCode = statusCode;
        }
    }
}
