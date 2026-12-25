using System.Diagnostics.CodeAnalysis;
using PhoneNumbers;
using ParsedNumber = PhoneNumbers.PhoneNumber;

namespace FwAssist.AppLogic.Services;

/// <summary>
/// A phone number written by a person, as a Wehr writes it into its <c>kontakte.json</c>, made into
/// the form that is dialled. Ported from Lagebuch's <c>PhoneNumber</c> (lagebuch #700), so both apps
/// accept the same numbers.
/// </summary>
/// <remarks>
/// Parsing is libphonenumber's, whose metadata knows every German Vorwahl. The dialling form is an
/// RFC 3966 global number, "+491712345678", which <see cref="TelUri"/> then turns into the URI. A
/// number with neither a Vorwahl nor a country code ("112", an internal extension) is not valid on
/// its own, so it has no global form.
/// </remarks>
public static class PhoneNumber
{
    private const string DefaultRegion = "DE";
    private const int MaxInputLength = 64;

    private static readonly PhoneNumberUtil Util = PhoneNumberUtil.GetInstance();

    /// <summary>
    /// The RFC 3966 global number ("+491712345678") a <c>tel:</c> URI is built from, or <c>false</c>
    /// where the input cannot be made into one.
    /// </summary>
    public static bool TryGetGlobalNumber([NotNullWhen(true)] string? input, [NotNullWhen(true)] out string? global)
    {
        global = null;
        if (!TryParse(input?.Trim() ?? string.Empty, out var number))
        {
            return false;
        }

        global = Util.Format(number, PhoneNumberFormat.E164);
        return true;
    }

    // Only digits, a leading '+' and the separators people put between groups are handed to
    // libphonenumber, which would otherwise dig a number out of "Zentrale 089 1234567" or accept
    // "*#06#" and ";ext=": anything else is not (only) a number, and it is never dialled. A number
    // has to be valid, not merely possible, to count.
    private static bool TryParse(string raw, [NotNullWhen(true)] out ParsedNumber? number)
    {
        number = null;
        if (raw.Length == 0 || raw.Length > MaxInputLength || !raw.Any(char.IsAsciiDigit))
        {
            return false;
        }

        for (var i = 0; i < raw.Length; i++)
        {
            if (!char.IsAsciiDigit(raw[i])
                && raw[i] is not (' ' or ' ' or '.' or '(' or ')' or '/' or '-')
                && !(raw[i] == '+' && i == 0))
            {
                return false;
            }
        }

        try
        {
            // libphonenumber takes a national number without its trunk 0 too, so "6535823" would
            // become 06535 823. Here a number with neither the 0 nor a country code is local. It
            // also reads a leading "49" as the country code without + or 00, so "49 89 1234567", a
            // local number or a slip, would be dialled abroad: a country code needs its + or 00.
            var parsed = Util.ParseAndKeepRawInput(raw, DefaultRegion);
            var source = parsed.CountryCodeSource;
            var national = source == ParsedNumber.Types.CountryCodeSource.FROM_DEFAULT_COUNTRY;
            if ((national && raw.First(char.IsAsciiDigit) != '0')
                || source == ParsedNumber.Types.CountryCodeSource.FROM_NUMBER_WITHOUT_PLUS_SIGN
                || !Util.IsValidNumber(parsed))
            {
                return false;
            }

            number = parsed;
            return true;
        }
        catch (NumberParseException)
        {
            return false;
        }
    }
}
