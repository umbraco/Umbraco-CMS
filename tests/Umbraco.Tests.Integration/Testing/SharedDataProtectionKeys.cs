using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace Umbraco.Cms.Tests.Integration.Testing;

/// <summary>
///     Keeps the data protection keys of the test run in memory, shared by every host the tests build.
/// </summary>
/// <remarks>
///     Every test builds its own host, and each host loads the key ring when it starts. The default key store is a
///     folder in the user profile that collects keys from everything run on the machine, all of which would be read
///     and parsed again for each test.
/// </remarks>
internal static class SharedDataProtectionKeys
{
    private static readonly InMemoryXmlRepository _repository = new();

    /// <summary>
    ///     Configures data protection to store its keys in the repository shared across the test run.
    /// </summary>
    public static IServiceCollection AddSharedDataProtectionKeys(this IServiceCollection services)
        => services.Configure<KeyManagementOptions>(options => options.XmlRepository = _repository);

    private sealed class InMemoryXmlRepository : IXmlRepository
    {
        private readonly List<XElement> _elements = [];

        public IReadOnlyCollection<XElement> GetAllElements()
        {
            lock (_elements)
            {
                return _elements.Select(element => new XElement(element)).ToArray();
            }
        }

        public void StoreElement(XElement element, string friendlyName)
        {
            lock (_elements)
            {
                _elements.Add(new XElement(element));
            }
        }
    }
}
