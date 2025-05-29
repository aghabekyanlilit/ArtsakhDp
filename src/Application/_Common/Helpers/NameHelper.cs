namespace ArtsakhApp.Application._Common.Helpers;
public static class NameHelper
{
    public static string GetLastNameInitial(string lastName)
    {
        return !string.IsNullOrWhiteSpace(lastName)
            ? lastName.Substring(0, 1) + "."
            : string.Empty;
    }
}

