using System.ComponentModel.DataAnnotations;

namespace EdiFabric.Api.ASPNET.Models
{
    public class WriteParameters
    {
        public string? ContentType { get; set; }
        public string? CharSet { get; set; }
        // A postfix such as %0D%0A decodes to whitespace, which ASP.NET Core would otherwise bind as null.
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? Postfix { get; set; }

        public string ToContentType()
        {
            if (!string.IsNullOrEmpty(ContentType))
                return ContentType;

            if (!string.IsNullOrEmpty(CharSet))
                return $"application/octet-stream; charset={CharSet}";

            return "application/octet-stream; charset=utf-8";
        }
    }
}
