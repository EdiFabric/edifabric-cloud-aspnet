using EdiFabric.Api.DotNet;
using Microsoft.AspNetCore.Mvc;

namespace EdiFabric.Api.ASPNET.DotNet
{
    /// <summary>Errors as EdiNation answers them: {"Code": 400, "Details": ["..."]}.</summary>
    static class ErrorHandler
    {
        public static ObjectResult ToResponse(string message, int statusCode = 400)
        {
            return new ObjectResult(new ErrorDetails { Code = statusCode, Details = new List<string> { message } })
            {
                StatusCode = statusCode,
            };
        }

        public static ObjectResult ToResponse(Exception ex)
        {
            // Kestrel's own answer, for example 413 when the body is too large.
            var statusCode = ex is BadHttpRequestException badRequest ? badRequest.StatusCode : EdiServices.StatusCodeFor(ex);
            return ToResponse(ex.Message, statusCode);
        }
    }

    public class ErrorDetails
    {
        public int Code { get; set; }
        public List<string> Details { get; set; } = new();
    }
}
