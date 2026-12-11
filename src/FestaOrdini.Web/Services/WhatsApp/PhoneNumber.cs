namespace FestaOrdini.Web.Services.WhatsApp;

public static class PhoneNumber
{
    /// <summary>
    /// Porta un numero scritto dal cliente nel formato internazionale senza "+" richiesto da WhatsApp
    /// (es. "333 123 4567" → "393331234567"). Restituisce null se il numero non è valido.
    /// </summary>
    public static string? Normalize(string? input, string defaultCountryCode)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var trimmed = input.Trim();
        var digits = new string(trimmed.Where(char.IsDigit).ToArray());

        if (trimmed.StartsWith('+')) { /* già internazionale */ }
        else if (digits.StartsWith("00")) digits = digits[2..];
        else if (!digits.StartsWith(defaultCountryCode) || digits.Length <= 10) digits = defaultCountryCode + digits;

        return digits.Length is >= 8 and <= 15 ? digits : null;
    }
}
