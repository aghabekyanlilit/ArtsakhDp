namespace ArtsakhApp.Application._Common.Helpers;
public class AgeHelper
{
    public static bool IsAtLeastAge(string birthdate)
    {
        if (!DateTime.TryParse(birthdate, out var dt))
            return false;

        int minimumAge = 10;

        var today = DateTime.Today;
        int years = today.Year - dt.Year;
        int months = today.Month - dt.Month;
        int days = today.Day - dt.Day;

        if (days < 0)
        {
            months--;
            days += DateTime.DaysInMonth(today.Year, today.Month == 1 ? 12 : today.Month - 1);
        }

        if (months < 0)
        {
            years--;
            months += 12;
        }

        return years > minimumAge || (years == minimumAge && months >= 0);
    }
}
