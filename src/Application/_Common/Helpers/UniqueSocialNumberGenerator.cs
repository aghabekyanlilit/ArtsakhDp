using System.Security.Cryptography;
using System.Text;

public static class UniqueSocialNumberGenerator
{
    private const string Prefix = "G";
    private const int CodeLength = 10;
    private const int RandomPartLength = CodeLength - 2;

    private static readonly char[] Base36Chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray();

    public static string Generate()
    {
        byte[] randomBytes = new byte[RandomPartLength];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(randomBytes);
        }

        var randomPart = new StringBuilder(RandomPartLength);
        foreach (byte b in randomBytes)
        {
            randomPart.Append(Base36Chars[b % 36]);
        }

        char checkDigit = CalculateLuhnCheckDigit(randomPart.ToString());

        return $"{Prefix}{randomPart}{checkDigit}";
    }

    private static char CalculateLuhnCheckDigit(string input)
    {
        int sum = 0;
        bool doubleDigit = true;

        for (int i = input.Length - 1; i >= 0; i--)
        {
            int val = CharToBase36Value(input[i]);

            if (doubleDigit)
            {
                val *= 2;
                if (val >= 36)
                    val = (val / 36) + (val % 36);
            }

            sum += val;
            doubleDigit = !doubleDigit;
        }

        int mod = sum % 36;
        int checkVal = (36 - mod) % 36;

        return Base36Chars[checkVal];
    }

    private static int CharToBase36Value(char c)
    {
        if (c >= '0' && c <= '9')
            return c - '0';
        if (c >= 'A' && c <= 'Z')
            return c - 'A' + 10;
        throw new ArgumentException("Invalid character for Base36");
    }

    public static bool IsSystemGeneratedSSN(string ssn)
    {
        return !string.IsNullOrWhiteSpace(ssn) && ssn.Any(c => !char.IsDigit(c));
    }

    public static bool IsValidGeneratedSSN(string ssn)
    {
        if (string.IsNullOrWhiteSpace(ssn) || ssn.Length != 10) return false;

        if (!ssn.StartsWith(Prefix)) return false;

        var middlePart = ssn.Substring(1, 8);
        if (!middlePart.All(c => char.IsDigit(c) || (c >= 'A' && c <= 'Z'))) return false;

        return true;
    }
}
