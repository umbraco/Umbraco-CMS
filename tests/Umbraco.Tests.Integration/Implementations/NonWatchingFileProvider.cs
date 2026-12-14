using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace Umbraco.Cms.Tests.Integration.Implementations;

/// <summary>
///     A physical file provider that never reports file changes.
/// </summary>
/// <remarks>
///     The test host environment outlives every host built from it. A watching provider would keep the change
///     callbacks each host registers, and with them the whole host, alive for the rest of the test run.
/// </remarks>
internal sealed class NonWatchingFileProvider : IFileProvider
{
    private readonly PhysicalFileProvider _inner;

    public NonWatchingFileProvider(string root) => _inner = new PhysicalFileProvider(root);

    public IFileInfo GetFileInfo(string subpath) => _inner.GetFileInfo(subpath);

    public IDirectoryContents GetDirectoryContents(string subpath) => _inner.GetDirectoryContents(subpath);

    public IChangeToken Watch(string filter) => NullChangeToken.Singleton;
}
