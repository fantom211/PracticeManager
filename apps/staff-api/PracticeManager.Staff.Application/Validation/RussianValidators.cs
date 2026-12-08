using System.Text.RegularExpressions;

namespace PracticeManager.Staff.Application.Validation;

/// <summary>Russian requisites and name helpers used by API validation and document generation.</summary>
public static partial class RussianValidators
{
    private static readonly int[] Inn10Weights = [2, 4, 10, 3, 5, 9, 4, 6, 8];
    private static readonly int[] Inn12FirstWeights = [7, 2, 4, 10, 3, 5, 9, 4, 6, 8];
    private static readonly int[] Inn12SecondWeights = [3, 7, 2, 4, 10, 3, 5, 9, 4, 6, 8];

    public static bool IsInn(string? value)
    {
        if (value is null || !DigitsOnly().IsMatch(value)) return false;
        if (value.Length == 10)
            return Checksum(value, Inn10Weights) == value[9] - '0';
        if (value.Length != 12) return false;
        return Checksum(value, Inn12FirstWeights) == value[10] - '0'
               && Checksum(value, Inn12SecondWeights) == value[11] - '0';
    }

    public static bool IsKpp(string? value) => value is not null && Regex.IsMatch(value, "^[0-9]{9}$");

    public static bool IsOgrn(string? value)
    {
        if (value is null || !DigitsOnly().IsMatch(value)) return false;
        return value.Length switch
        {
            13 => Checksum(value[..12], Enumerable.Repeat(1, 12).ToArray()) == value[12] - '0',
            15 => Checksum(value[..14], Enumerable.Repeat(1, 14).ToArray()) == value[14] - '0',
            _ => false
        };
    }

    private static int Checksum(string value, int[] weights)
    {
        var sum = 0;
        for (var i = 0; i < weights.Length && i < value.Length; i++)
            sum += (value[i] - '0') * weights[i];
        var modulus = weights.Length == 12 ? 13 : weights.Length == 14 ? 13 : 11;
        return sum % modulus % 10;
    }

    /// <summary>Returns a dative full name using first-name endings; never guesses from the middle name only.</summary>
    public static (string Value, bool Warning) ToDative(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2) return (string.Join(' ', parts), true);
        if (LooksDative(parts))
        {
            if (parts.Length == 3) parts[2] = DativeMiddle(parts[2], false);
            return (string.Join(' ', parts), false);
        }

        var first = parts[1];
        var male = first.EndsWith("й", StringComparison.OrdinalIgnoreCase)
                   || first.EndsWith("ий", StringComparison.OrdinalIgnoreCase)
                   || first.EndsWith("ев", StringComparison.OrdinalIgnoreCase)
                   || first.EndsWith("ов", StringComparison.OrdinalIgnoreCase)
                   || first.EndsWith("ин", StringComparison.OrdinalIgnoreCase);
        var female = first.EndsWith("а", StringComparison.OrdinalIgnoreCase)
                     || first.EndsWith("я", StringComparison.OrdinalIgnoreCase)
                     || first.EndsWith("на", StringComparison.OrdinalIgnoreCase);

        parts[0] = Ending(parts[0], male ? "ов" : "а", male ? "овичу" : "овне");
        parts[1] = Ending(first, male ? "й" : "а", male ? "ю" : "е");
        if (parts.Length == 3) parts[2] = DativeMiddle(parts[2], male);
        return (string.Join(' ', parts), !male && !female);
    }

    private static bool LooksDative(string[] parts)
        => parts.Length >= 2 && (parts[1].EndsWith("у", StringComparison.OrdinalIgnoreCase)
            || parts[1].EndsWith("е", StringComparison.OrdinalIgnoreCase)
            || parts[1].EndsWith("ю", StringComparison.OrdinalIgnoreCase));

    private static string Ending(string word, string maleEnding, string maleDative)
    {
        if (word.EndsWith(maleEnding, StringComparison.OrdinalIgnoreCase))
            return word[..^maleEnding.Length] + maleDative;
        if (word.EndsWith("а", StringComparison.OrdinalIgnoreCase))
            return word[..^1] + "е";
        return word.EndsWith("я", StringComparison.OrdinalIgnoreCase) ? word[..^1] + "е" : word + "у";
    }

    private static string DativeMiddle(string middle, bool male)
    {
        if (middle.EndsWith("на", StringComparison.OrdinalIgnoreCase)) return middle[..^2] + "не";
        if (middle.EndsWith("на", StringComparison.OrdinalIgnoreCase)) return middle[..^1] + "е";
        if (male) return middle.EndsWith("й", StringComparison.OrdinalIgnoreCase) ? middle[..^1] + "ю" : middle + "у";
        return middle.EndsWith("а", StringComparison.OrdinalIgnoreCase) ? middle[..^1] + "е" : middle + "е";
    }

    [GeneratedRegex("^[0-9]+$")]
    private static partial Regex DigitsOnly();
}
