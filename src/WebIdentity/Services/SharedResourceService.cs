using System.Reflection;
using ArtsakhApp.WebIdentity.Resources;
using Microsoft.Extensions.Localization;

namespace ArtsakhApp.WebIdentity.Services;
public class SharedResourceService {
    private readonly IStringLocalizer localizer;
    public SharedResourceService(IStringLocalizerFactory factory) {
        var assemblyName = new AssemblyName(typeof(SharedResource).GetTypeInfo().Assembly.FullName!);
        localizer = factory.Create(nameof(SharedResource), assemblyName.Name!);
    }

    public string Get(string key, params object[] args) {
        return localizer[key, args];
    }
}
