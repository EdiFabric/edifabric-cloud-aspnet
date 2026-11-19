using System.ComponentModel.DataAnnotations;

namespace EdiFabric.Api.ASPNET.Models
{
    /// <summary>The query parameters of POST /x12/build, as in ediFabric Cloud v3.</summary>
    public class BuildParameters
    {
        /// <summary>The postfix after each segment separator, for example %0D%0A for a new line. By default, there is none.</summary>
        // A postfix such as %0D%0A decodes to whitespace, which ASP.NET Core would otherwise bind as null.
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? Postfix { get; set; }
    }
}
