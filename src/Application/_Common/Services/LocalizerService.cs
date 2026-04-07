using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Domain.Enums;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace ArtsakhApp.Application._Common.Services;

public class LocalizerService : ILocalizerService
{
    private readonly string _i18nPath;
    private readonly ConcurrentDictionary<Language, JObject> _cache = new();
    private static readonly Regex ParameterRegex = new Regex(@"\{\{([^}]+)\}\}", RegexOptions.Compiled);

    public LocalizerService(IHostEnvironment hostEnvironment)
    {
        // Path to the i18n JSON files relative to the web project root
        _i18nPath = Path.Combine(hostEnvironment.ContentRootPath, "ClientApp", "src", "assets", "i18n");
    }

    public string Get(Language language, string key, Dictionary<string, object>? parameters = null)
    {
        var translations = GetTranslations(language);
        if (translations == null) return key;

        var value = GetValueByPath(translations, key);
        if (value == null) return key;

        return Interpolate(value, parameters);
    }

    private JObject? GetTranslations(Language language)
    {
        if (_cache.TryGetValue(language, out var cached))
            return cached;

        var fileName = $"{language.ToString().ToLower()}.json";
        var filePath = Path.Combine(_i18nPath, fileName);

        if (!File.Exists(filePath))
            return null;

        try
        {
            var json = File.ReadAllText(filePath);
            var obj = JsonConvert.DeserializeObject<JObject>(json);
            if (obj != null)
                _cache.TryAdd(language, obj);
            return obj;
        }
        catch
        {
            return null;
        }
    }

    private string? GetValueByPath(JObject translations, string keyPath)
    {
        var parts = keyPath.Split('.');
        JToken? current = translations;

        foreach (var part in parts)
        {
            if (current is JObject obj && obj.TryGetValue(part, out var next))
            {
                current = next;
            }
            else
            {
                return null;
            }
        }

        return current.ToString();
    }

    private string Interpolate(string value, Dictionary<string, object>? parameters)
    {
        if (parameters == null || parameters.Count == 0)
            return value;

        return ParameterRegex.Replace(value, match =>
        {
            var paramName = match.Groups[1].Value.Trim();
            return parameters.TryGetValue(paramName, out var paramValue) 
                ? paramValue?.ToString() ?? string.Empty 
                : match.Value;
        });
    }
}
