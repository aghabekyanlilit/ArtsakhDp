using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Interfaces;

public interface ILocalizerService
{
    string Get(Language language, string key, Dictionary<string, object>? parameters = null);
}
