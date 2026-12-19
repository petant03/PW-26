using System.Text;

namespace Crm.Models;

public static class ErrorCodeExtensions
{
    /// <summary>Forma testuale stabile del codice, es. <c>EXPIRATION_DATE_EXCEEDED</c>.</summary>
    public static string ToWireCode(this ErrorCode code)
    {
        var name = code.ToString();
        var sb = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i])) sb.Append('_');
            sb.Append(char.ToUpperInvariant(name[i]));
        }
        return sb.ToString();
    }
}
