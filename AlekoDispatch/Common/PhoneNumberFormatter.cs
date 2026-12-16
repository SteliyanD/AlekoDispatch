namespace AlekoDispatch.Common;

public static class PhoneNumberFormatter
{
    public static string? Normalize(string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return null;
        }

        var trimmed = phoneNumber.Trim();
        var hasLeadingPlus = trimmed.StartsWith('+');
        var digits = new string(trimmed.Where(char.IsDigit).ToArray());

        if (string.IsNullOrWhiteSpace(digits))
        {
            return null;
        }

        // Convert standard 10-digit local Bulgarian numbers (e.g., 0888123456 -> +359 888 123 456)
        if (!hasLeadingPlus && digits.StartsWith('0') && digits.Length == 10)
        {
            hasLeadingPlus = true;
            digits = "359" + digits[1..];
        }

        if (hasLeadingPlus)
        {
            // Standardize +359 numbers as "+359 888 123 456" (matches DbInitializer seed format)
            if (digits.StartsWith("359") && digits.Length == 12)
            {
                return $"+{digits[..3]} {digits[3..6]} {digits[6..9]} {digits[9..]}";
            }

            // Format other international numbers with '+' and 3-digit groups (e.g., "+49 170 123 4567")
            if (digits.Length > 4)
            {
                var countryCodeLength = digits.StartsWith('1') || digits.StartsWith('7') ? 1 : 2;
                var countryCode = digits[..countryCodeLength];
                var subscriberDigits = digits[countryCodeLength..];
                var groups = ChunkDigits(subscriberDigits);

                return $"+{countryCode} {string.Join(" ", groups)}";
            }

            return $"+{digits}";
        }

        // Other local numbers without a '+' country code
        if (digits.Length >= 7)
        {
            var prefixLength = digits.StartsWith('0') ? 4 : 3;
            var prefix = digits[..prefixLength];
            var rest = digits[prefixLength..];
            var groups = ChunkDigits(rest);

            return $"{prefix} {string.Join(" ", groups)}";
        }

        return digits;
    }

    private static IEnumerable<string> ChunkDigits(string digits)
    {
        for (int i = 0; i < digits.Length; i += 3)
        {
            int remaining = digits.Length - i;

            if (remaining == 4)
            {
                yield return digits[i..];
                yield break;
            }

            yield return digits.Substring(i, Math.Min(3, remaining));
        }
    }
}
