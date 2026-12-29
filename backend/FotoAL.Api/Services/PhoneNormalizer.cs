using System.Text.RegularExpressions;

namespace FotoAL.Api.Services;

public static class PhoneNormalizer
{
    public static string? NormalizeTurkeyPhone(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var digits = Regex.Replace(input, @"\D", "");
        if (digits.StartsWith("90") && digits.Length == 12)
            return "+" + digits;
        if (digits.StartsWith("0") && digits.Length == 11)
            return "+9" + digits;
        if (digits.Length == 10 && digits.StartsWith("5"))
            return "+90" + digits;
        return "+" + digits;
    }
}
