using EdiFabric.Native.X12;
using Microsoft.AspNetCore.Mvc;

namespace EdiFabric.Api.ASPNET
{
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
            return ToResponse(ex.Message, StatusCodeFor(ex));
        }

        private static int StatusCodeFor(Exception ex)
        {
            if (ex is InvalidDataException)
                return 400;

            // Kestrel's own answer, for example 413 when the body is larger than [RequestSizeLimit].
            if (ex is BadHttpRequestException badRequest)
                return badRequest.StatusCode;

            if (ex is EdiFabricException ediEx)
                return StatusCodeFor(ediEx.Code);

            return 500;
        }

        /// <summary>
        /// The HTTP status for an ediFabric Native error code, as ediFabric Cloud answers:
        /// 400 for the request, 401 for the serial, 403 for the plan, 429 for the rate, 503 when the license server can't be reached.
        /// </summary>
        private static int StatusCodeFor(int code) => code switch
        {
            (int)EdiFabricErrorCode.IncorrectInput or
            (int)EdiFabricErrorCode.MapNotSet or
            (int)EdiFabricErrorCode.IncorrectMode or
            (int)EdiFabricErrorCode.ConfigDeserialization or
            (int)EdiFabricErrorCode.SplitSegmentIdMissing => 400,
            (int)EdiFabricErrorCode.IncorrectToken or
            (int)EdiFabricErrorCode.IncorrectSerial or
            (int)EdiFabricErrorCode.TokenExpired or
            (int)EdiFabricErrorCode.TokenMissing or
            (int)EdiFabricErrorCode.IncorrectLicense => 401,
            (int)EdiFabricErrorCode.AppVersionExceeded or
            (int)EdiFabricErrorCode.MaxLicensesExceeded or
            (int)EdiFabricErrorCode.LicenseQuotaExceeded => 403,
            (int)EdiFabricErrorCode.RateExceeded => 429,
            // 640: the license server can't be reached and there is no valid cached token.
            (int)EdiFabricErrorCode.NoConnection or 640 => 503,
            _ => 500,
        };
    }
}
