using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace ArtsakhApp.Domain.Entities;
public class Audit
{
    public Guid Id { get; set; }
    public string TableName { get; set; }
    public DateTimeOffset LoggedAt { get; set; }
    public string KeyValues { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }

    public Dictionary<string, object> GetKeyValues() => DeserializeDictionary(KeyValues);
    public Dictionary<string, object> GetOldValues() => DeserializeDictionary(OldValues);
    public Dictionary<string, object> GetNewValues() => DeserializeDictionary(NewValues);

    private static Dictionary<string, object> DeserializeDictionary(string? json)
    {
        if (string.IsNullOrEmpty(json)) return new();

        var dict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);
        return dict == null
            ? new Dictionary<string, object>()
            : dict.ToDictionary(
                kvp => kvp.Key,
                kvp => ConvertJsonElement(kvp.Value) ?? DBNull.Value
            );
    }

    private static object? ConvertJsonElement(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.TryGetInt64(out var l) ? l : element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null,
            JsonValueKind.Object => JsonSerializer.Deserialize<Dictionary<string, object>>(element.GetRawText()),
            JsonValueKind.Array => element.EnumerateArray().Select(ConvertJsonElement).ToList(),
            _ => element.GetRawText()
        };
    }
}

public class AuditEntry
{
    public AuditEntry(EntityEntry entry)
    {
        Entry = entry;
    }


    public EntityEntry Entry { get; }
    public string TableName { get; set; }
    public Dictionary<string, object> KeyValues { get; } = [];
    public Dictionary<string, object> OldValues { get; } = [];
    public Dictionary<string, object> NewValues { get; } = [];
    public List<PropertyEntry> TemporaryProperties { get; } = [];

    public bool HasTemporaryProperties => TemporaryProperties.Count != 0;

    public Audit ToAudit()
    {
        var audit = new Audit
        {
            TableName = TableName,
            LoggedAt = DateTime.UtcNow,
            KeyValues = JsonSerializer.Serialize(KeyValues),
            OldValues = OldValues.Count == 0 ? null : JsonSerializer.Serialize(OldValues),
            NewValues = NewValues.Count == 0 ? null : JsonSerializer.Serialize(NewValues)
        };
        return audit;
    }
}

