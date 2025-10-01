using PhoneNumbers;

namespace ArtsakhApp.Application._Common.Helpers;
public static class PhoneValidationHelper
{
    public static bool BeValidPhone(string? countryCode, string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(countryCode) || string.IsNullOrWhiteSpace(phoneNumber))
            return false;

        try
        {
            var phoneUtil = PhoneNumberUtil.GetInstance();

            // Clean inputs
            var normalizedCountryCode = countryCode.Trim();
            var normalizedPhone = phoneNumber.Trim();

            // Full number string like +37497112233
            var fullNumber = $"{normalizedCountryCode}{normalizedPhone}";

            // Parse (region is null, since we already pass + code)
            var numberProto = phoneUtil.Parse(fullNumber, null);

            return phoneUtil.IsValidNumber(numberProto);
        }
        catch (NumberParseException)
        {
            return false;
        }
        catch (Exception)
        {
            // Catch anything unexpected like "Index was outside the bounds..."
            return false;
        }
    }
}
