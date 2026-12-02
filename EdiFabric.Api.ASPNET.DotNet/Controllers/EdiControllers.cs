using EdiFabric.Api.DotNet;
using Microsoft.AspNetCore.Mvc;

namespace EdiFabric.Api.ASPNET.DotNet.Controllers
{
    /// <summary>
    /// The EdiNation InHouse operations of one standard: POST /{standard}/read, /write and /validate, with the same query parameters
    /// and JSON as EdiNation, so a client only changes the URL. Read takes the EDI file as the body, the others an interchange in JSON.
    /// </summary>
    [ApiController]
    public abstract class EdiController : ControllerBase
    {
        private const string NoData = "No data in request body.";
        protected readonly ILogger Logger;

        protected EdiController(ILogger logger)
        {
            Logger = logger;
        }

        protected abstract EdiService Service { get; }

        [HttpPost("read")]
        [Consumes("application/octet-stream", "text/plain")]
        public Task<IActionResult> Read([FromQuery] ReadParams parameters) =>
            RunAsync(async body => Content(await Service.ReadAsync(body, parameters, HttpContext.RequestAborted), "application/json"));

        [HttpPost("write")]
        [Consumes("application/json")]
        public Task<IActionResult> Write([FromQuery] WriteParams parameters) =>
            RunAsync(async body => File(await Service.WriteAsync(body, parameters, HttpContext.RequestAborted), parameters.ToContentType()));

        [HttpPost("validate")]
        [Consumes("application/json")]
        public Task<IActionResult> Validate([FromQuery] ValidateParams parameters) =>
            RunAsync(async body => Content(await Service.ValidateAsync(body, parameters, HttpContext.RequestAborted), "application/json"));

        protected async Task<IActionResult> RunAsync(Func<Stream, Task<IActionResult>> operation)
        {
            try
            {
                // The body is buffered first: ediFabric .NET reads it in its own way, and ASP.NET Core allows only async reads.
                using var body = new MemoryStream();
                await Request.Body.CopyToAsync(body, HttpContext.RequestAborted);
                if (body.Length == 0)
                {
                    Logger.LogError(NoData);
                    return ErrorHandler.ToResponse(NoData);
                }

                body.Position = 0;
                return await operation(body);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "{Message}", ex.Message);
                return ErrorHandler.ToResponse(ex);
            }
        }
    }

    /// <summary>The standards with acknowledgments add POST /{standard}/ack.</summary>
    public abstract class EdiAckController : EdiController
    {
        protected EdiAckController(ILogger logger) : base(logger)
        {
        }

        [HttpPost("ack")]
        [Consumes("application/json")]
        public Task<IActionResult> Ack([FromQuery] AckParams parameters) =>
            RunAsync(async body => Content(await Service.AckAsync(body, parameters, HttpContext.RequestAborted), "application/json"));
    }

    /// <summary>X12 and HIPAA.</summary>
    [Route("x12")]
    public class X12Controller(ILogger<X12Controller> logger) : EdiAckController(logger)
    {
        protected override EdiService Service => EdiServices.X12;
    }

    /// <summary>EDIFACT, EANCOM, EDIGAS and IATA.</summary>
    [Route("edifact")]
    public class EdifactController(ILogger<EdifactController> logger) : EdiAckController(logger)
    {
        protected override EdiService Service => EdiServices.Edifact;
    }

    /// <summary>HL7 version 2.</summary>
    [Route("hl7")]
    public class Hl7Controller(ILogger<Hl7Controller> logger) : EdiController(logger)
    {
        protected override EdiService Service => EdiServices.Hl7;
    }

    /// <summary>NCPDP Telecommunication.</summary>
    [Route("ncpdp")]
    public class NcpdpController(ILogger<NcpdpController> logger) : EdiController(logger)
    {
        protected override EdiService Service => EdiServices.Ncpdp;
    }

    /// <summary>VDA.</summary>
    [Route("vda")]
    public class VdaController(ILogger<VdaController> logger) : EdiController(logger)
    {
        protected override EdiService Service => EdiServices.Vda;
    }
}
