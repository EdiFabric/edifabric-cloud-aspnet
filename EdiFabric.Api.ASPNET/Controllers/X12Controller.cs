using System.Text;
using EdiFabric.Api.ASPNET.Models;
using EdiFabric.Native.X12;
using Microsoft.AspNetCore.Mvc;

namespace EdiFabric.Api.ASPNET.Controllers
{
    [Route("x12")]
    [ApiController]
    public class X12Controller : ControllerBase
    {
        private readonly ILogger _logger;
        private readonly string _apiKey;
        // The request limits of ediFabric Cloud v3: 5 MB of X12 for parse, 50 MB of JSON for build.
        private const int ParseRequestLimit = 5 * 1024 * 1024;
        private const int BuildRequestLimit = 50 * 1024 * 1024;
        private const string OffsetHeader = "X-EdiFabric-Offset";
        private readonly string _noData = "No data in request body.";

        public X12Controller(ILogger<X12Controller> logger, IConfiguration configuration)
        {
            _logger = logger;
            _apiKey = configuration["ApiKey"] ?? string.Empty;
            if (string.IsNullOrEmpty(_apiKey))
                throw new Exception("No ApiKey configuration in appsettings.json.");
        }

        [Route("read")]
        [HttpPost]
        [Consumes("application/octet-stream", "text/plain")]
        public async Task<IActionResult> Read([FromQuery] ReadParameters readParameters)
        {
            if (Request.ContentLength == 0 || Request.Body == null)
            {
                _logger.LogError(_noData);
                return ErrorHandler.ToResponse(_noData);
            }

            try
            {
                var edi = await ReadBodyAsync(readParameters.CharSet);
                var result = SerialGate.Run(GetApiKey(), () => EdiFabricX12.Parse(edi, ParseMode.Json));
                return Content(result.Transactions, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.ToString());
                return ErrorHandler.ToResponse(ex);
            }
        }

        [Route("write")]
        [HttpPost]
        [Consumes("application/json")]
        public async Task<IActionResult> Write([FromQuery] WriteParameters writeParameters)
        {
            if (Request.ContentLength == 0 || Request.Body == null)
            {
                _logger.LogError(_noData);
                return ErrorHandler.ToResponse(_noData);
            }

            try
            {
                using var reader = new StreamReader(Request.Body, Encoding.UTF8);
                var json = await reader.ReadToEndAsync();
                var edi = SerialGate.Run(GetApiKey(), () => EdiFabricX12.Build(json, writeParameters.Postfix));
                var result = new MemoryStream(Encoding.UTF8.GetBytes(edi));
                return File(result, writeParameters.ToContentType());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.ToString());
                return ErrorHandler.ToResponse(ex);
            }
        }

        [Route("validate")]
        [HttpPost]
        [Consumes("application/octet-stream", "text/plain", "application/json")]
        public async Task<IActionResult> Validate([FromQuery] ValidateParameters validateParameters)
        {
            if (Request.ContentLength == 0 || Request.Body == null)
            {
                _logger.LogError(_noData);
                return ErrorHandler.ToResponse(_noData);
            }

            try
            {
                var body = await ReadBodyAsync();
                var config = validateParameters.ToConfig();
                var result = SerialGate.Run(GetApiKey(), () => EdiFabricX12.Parse(ToEdi(body), ParseMode.JsonValidate, config));
                return Content(result.Report, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.ToString());
                return ErrorHandler.ToResponse(ex);
            }
        }

        [Route("ack")]
        [HttpPost]
        [Consumes("application/octet-stream", "text/plain", "application/json")]
        public async Task<IActionResult> Ack([FromQuery] AckParameters ackParameters)
        {
            if (Request.ContentLength == 0 || Request.Body == null)
            {
                _logger.LogError(_noData);
                return ErrorHandler.ToResponse(_noData);
            }

            try
            {
                var body = await ReadBodyAsync();
                var config = ackParameters.ToConfig();
                var result = SerialGate.Run(GetApiKey(), () => EdiFabricX12.Parse(ToEdi(body), ParseMode.JsonValidateAck, config));
                return Content(result.Report, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.ToString());
                return ErrorHandler.ToResponse(ex);
            }
        }

        /// <summary>
        /// ediFabric Cloud v3 Parse X12: a raw X12 file in, its JSON out, with the validation report in mode 2 and the
        /// acknowledgment in mode 3, in one call. In modes 2 and 3 the body is two JSON documents back to back; the report
        /// starts at the byte offset in the X-EdiFabric-Offset header.
        /// </summary>
        [Route("parse")]
        [HttpPost]
        [Consumes("application/octet-stream")]
        [RequestSizeLimit(ParseRequestLimit)]
        public async Task<IActionResult> Parse([FromQuery] ParseParameters parseParameters)
        {
            if (Request.ContentLength == 0 || Request.Body == null)
            {
                _logger.LogError(_noData);
                return ErrorHandler.ToResponse(_noData);
            }

            try
            {
                var mode = parseParameters.ToMode();
                var edi = await ReadBodyAsync(parseParameters.CharSet);
                if (edi.Length == 0)
                    return ErrorHandler.ToResponse(_noData);

                var (output, length, offset) = SerialGate.Run(GetApiKey(), () => EdiFabricX12.ParseUtf8(edi, mode, parseParameters.Config));
                Response.Headers[OffsetHeader] = (mode == ParseMode.Json ? 0 : offset).ToString();
                return File(output.AsMemory(0, length).ToArray(), mode == ParseMode.Json ? "application/json; charset=utf-8" : "application/octet-stream");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.ToString());
                return ErrorHandler.ToResponse(ex);
            }
        }

        /// <summary>
        /// ediFabric Cloud v3 Build X12: an X12Interchange, or an array of them, in the v3 JSON format, out as raw X12.
        /// The segments are written as they are, so the JSON must include SE, GE and IEA with the correct counts.
        /// </summary>
        [Route("build")]
        [HttpPost]
        [Consumes("application/json")]
        [RequestSizeLimit(BuildRequestLimit)]
        public async Task<IActionResult> Build([FromQuery] BuildParameters buildParameters)
        {
            if (Request.ContentLength == 0 || Request.Body == null)
            {
                _logger.LogError(_noData);
                return ErrorHandler.ToResponse(_noData);
            }

            try
            {
                var json = await ReadBodyAsync();
                if (json.Length == 0)
                    return ErrorHandler.ToResponse(_noData);

                var (output, length) = SerialGate.Run(GetApiKey(), () => EdiFabricX12.BuildUtf8(WithoutBom(json), buildParameters.Postfix));
                return File(output.AsMemory(0, length).ToArray(), "application/octet-stream; charset=utf-8");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.ToString());
                return ErrorHandler.ToResponse(ex);
            }
        }

        private static ReadOnlySpan<byte> WithoutBom(ReadOnlySpan<byte> bytes)
            => bytes.StartsWith(Encoding.UTF8.Preamble) ? bytes[Encoding.UTF8.Preamble.Length..] : bytes;

        // Validate and ack also take transaction JSON, which is built into X12 first. Native, so it runs inside SerialGate.
        private byte[] ToEdi(byte[] body)
        {
            if (Request.ContentType != null && Request.ContentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase))
                return Encoding.UTF8.GetBytes(EdiFabricX12.Build(Encoding.UTF8.GetString(WithoutBom(body))));

            return body;
        }

        private async Task<byte[]> ReadBodyAsync(string? charSet = null)
        {
            using var buffer = new MemoryStream();
            await Request.Body.CopyToAsync(buffer);
            var bytes = buffer.ToArray();

            if (string.IsNullOrEmpty(charSet))
                return bytes;

            var text = GetEncoding(charSet).GetString(bytes);
            return Encoding.UTF8.GetBytes(text);
        }

        // An unknown charSet is the caller's mistake (400), as in ediFabric Cloud.
        private static Encoding GetEncoding(string charSet)
        {
            try
            {
                return Encoding.GetEncoding(charSet);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidDataException($"Invalid charSet '{charSet}'.", ex);
            }
        }

        // The serial of the request, as in ediFabric Cloud, or the configured one. SerialGate runs the native calls under it.
        private string GetApiKey()
        {
            if (Request.Headers.TryGetValue("Ocp-Apim-Subscription-Key", out var apiKeys))
            {
                var headerKey = apiKeys.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(headerKey))
                    return headerKey.Trim();
            }

            return _apiKey;
        }
    }
}
