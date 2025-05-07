namespace ArtsakhApp.Application._Common.Helpers;
public static class GuidParserHelper
{
    public static List<Guid> ParseGuids(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return new List<Guid>();

        return raw
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty)
            .Where(g => g != Guid.Empty)
            .ToList();
    }
}
