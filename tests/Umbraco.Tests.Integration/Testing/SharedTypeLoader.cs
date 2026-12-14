using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Umbraco.Cms.Core.Composing;
using Constants = Umbraco.Cms.Core.Constants;

namespace Umbraco.Cms.Tests.Integration.Testing;

/// <summary>
///     Shares one <see cref="TypeLoader" /> per entry assembly and type finder configuration across the test run.
/// </summary>
/// <remarks>
///     Every test builds its own host, and a new <see cref="TypeLoader" /> would scan the loaded assemblies again for each
///     one. The scan result only depends on the entry assembly and the type finder settings, so it is safe to reuse.
/// </remarks>
internal static class SharedTypeLoader
{
    private static readonly ConcurrentDictionary<string, TypeLoader> _typeLoaders = new();

    /// <summary>
    ///     Registers the shared <see cref="TypeLoader" /> and its <see cref="ITypeFinder" />, creating them on first use.
    /// </summary>
    public static TypeLoader AddSharedTypeLoader(this IServiceCollection services, Assembly entryAssembly, IConfiguration configuration)
    {
        TypeLoader typeLoader = _typeLoaders.GetOrAdd(
            CreateKey(entryAssembly, configuration),
            _ => new ServiceCollection().AddTypeLoader(entryAssembly, NullLoggerFactory.Instance, configuration));

        services.TryAddSingleton(typeLoader.TypeFinder);
        services.TryAddSingleton(typeLoader);

        return typeLoader;
    }

    private static string CreateKey(Assembly entryAssembly, IConfiguration configuration)
    {
        IEnumerable<string> typeFinderSettings = configuration
            .GetSection(Constants.Configuration.ConfigTypeFinder)
            .AsEnumerable()
            .OrderBy(setting => setting.Key, StringComparer.Ordinal)
            .Select(setting => $"{setting.Key}={setting.Value}");

        return $"{entryAssembly.FullName};{string.Join(";", typeFinderSettings)}";
    }
}
