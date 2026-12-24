using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Internal;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Infrastructure.HybridCache;
using Umbraco.Cms.Infrastructure.HybridCache.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.PublishedCache.HybridCache.Extensions;

/// <summary>
/// Provides tests to cover the <see cref="HybridCacheExtensions"/> class.
/// </summary>
/// <remarks>
/// Hat-tip: https://github.com/dotnet/aspnetcore/discussions/57191.
/// </remarks>
[TestFixture]
public class HybridCacheExtensionsTests
{
    private Mock<Microsoft.Extensions.Caching.Hybrid.HybridCache> _cacheMock;

    [SetUp]
    public void TestInitialize() => _cacheMock = new Mock<Microsoft.Extensions.Caching.Hybrid.HybridCache>();

    [Test]
    public async Task ExistsAsync_WhenKeyExists_ShouldReturnTrue()
    {
        // Arrange
        string key = "test-key";
        var expectedValue = new ContentCacheNode { Id = 1234 };

        _cacheMock
            .Setup(cache => cache.GetOrCreateAsync(
                key,
                It.IsAny<Func<CancellationToken, ValueTask<ContentCacheNode?>>>(),
                It.IsAny<Func<Func<CancellationToken, ValueTask<ContentCacheNode?>>, CancellationToken, ValueTask<ContentCacheNode?>>>(),
                It.IsAny<HybridCacheEntryOptions>(),
                null,
                CancellationToken.None))
            .ReturnsAsync(expectedValue);

        // Act
        var exists = await HybridCacheExtensions.ExistsAsync<ContentCacheNode?>(_cacheMock.Object, key, new HybridCacheEntryOptions(), CancellationToken.None);

        // Assert
        Assert.That(exists, Is.True);
    }

    [Test]
    public async Task ExistsAsync_WhenKeyDoesNotExist_ShouldReturnFalse()
    {
        // Arrange
        string key = "test-key";

        _cacheMock
            .Setup(cache => cache.GetOrCreateAsync(
                key,
                It.IsAny<Func<CancellationToken, ValueTask<ContentCacheNode?>>>(),
                It.IsAny<Func<Func<CancellationToken, ValueTask<ContentCacheNode?>>, CancellationToken, ValueTask<ContentCacheNode?>>>(),
                It.IsAny<HybridCacheEntryOptions>(),
                null,
                CancellationToken.None))
            .Returns((
                string key,
                Func<CancellationToken, ValueTask<ContentCacheNode?>> state,
                Func<Func<CancellationToken, ValueTask<ContentCacheNode?>>, CancellationToken, ValueTask<ContentCacheNode?>> factory,
                HybridCacheEntryOptions? options,
                IEnumerable<string>? tags,
                CancellationToken token) =>
            {
                return factory(state, token);
            });

        // Act
        var exists = await HybridCacheExtensions.ExistsAsync<ContentCacheNode?>(_cacheMock.Object, key, new HybridCacheEntryOptions(), CancellationToken.None);

        // Assert
        Assert.That(exists, Is.False);
    }

    [Test]
    public async Task TryGetValueAsync_WhenKeyExists_ShouldReturnTrueAndValueAsString()
    {
        // Arrange
        string key = "test-key";
        var expectedValue = "test-value";

        _cacheMock
            .Setup(cache => cache.GetOrCreateAsync(
                key,
                It.IsAny<Func<CancellationToken, ValueTask<string>>>(),
                It.IsAny<Func<Func<CancellationToken, ValueTask<string>>, CancellationToken, ValueTask<string>>>(),
                It.IsAny<HybridCacheEntryOptions>(),
                null,
                CancellationToken.None))
            .ReturnsAsync(expectedValue);

        // Act
        var (exists, value) = await HybridCacheExtensions.TryGetValueAsync<string>(_cacheMock.Object, key, new HybridCacheEntryOptions(), CancellationToken.None);

        // Assert
        Assert.That(exists, Is.True);
        Assert.That(value, Is.EqualTo(expectedValue));
    }

    [Test]
    public async Task TryGetValueAsync_WhenKeyExists_ShouldReturnTrueAndValueAsInteger()
    {
        // Arrange
        string key = "test-key";
        var expectedValue = 5;

        _cacheMock
            .Setup(cache => cache.GetOrCreateAsync(
                key,
                It.IsAny<Func<CancellationToken, ValueTask<int>>>(),
                It.IsAny<Func<Func<CancellationToken, ValueTask<int>>, CancellationToken, ValueTask<int>>>(),
                It.IsAny<HybridCacheEntryOptions>(),
                null,
                CancellationToken.None))
            .ReturnsAsync(expectedValue);

        // Act
        var (exists, value) = await HybridCacheExtensions.TryGetValueAsync<int>(_cacheMock.Object, key, new HybridCacheEntryOptions(), CancellationToken.None);

        // Assert
        Assert.That(exists, Is.True);
        Assert.That(value, Is.EqualTo(expectedValue));
    }

    [Test]
    public async Task TryGetValueAsync_WhenKeyExistsButValueIsNull_ShouldReturnTrueAndNullValue()
    {
        // Arrange
        string key = "test-key";

        _cacheMock
            .Setup(cache => cache.GetOrCreateAsync(
                key,
                It.IsAny<Func<CancellationToken, ValueTask<object>>>(),
                It.IsAny<Func<Func<CancellationToken, ValueTask<object>>, CancellationToken, ValueTask<object>>>(),
                It.IsAny<HybridCacheEntryOptions>(),
                null,
                CancellationToken.None))
            .ReturnsAsync(null!);

        // Act
        var (exists, value) = await HybridCacheExtensions.TryGetValueAsync<int?>(_cacheMock.Object, key, new HybridCacheEntryOptions(), CancellationToken.None);

        // Assert
        Assert.That(exists, Is.True);
        Assert.That(value, Is.Null);
    }

    [Test]
    public async Task TryGetValueAsync_WhenKeyDoesNotExist_ShouldReturnFalseAndNull()
    {
        // Arrange
        string key = "test-key";

        _cacheMock.Setup(cache => cache.GetOrCreateAsync(
                key,
                It.IsAny<Func<CancellationToken, ValueTask<object>>>(),
                It.IsAny<Func<Func<CancellationToken, ValueTask<object>>, CancellationToken, ValueTask<object>>>(),
                It.IsAny<HybridCacheEntryOptions>(),
                null,
                CancellationToken.None))
            .Returns((
                string key,
                Func<CancellationToken, ValueTask<object>> state,
                Func<Func<CancellationToken, ValueTask<object>>, CancellationToken, ValueTask<object>> factory,
                HybridCacheEntryOptions? options,
                IEnumerable<string>? tags,
                CancellationToken token) =>
            {
                return factory(state, token);
            });

        // Act
        var (exists, value) = await HybridCacheExtensions.TryGetValueAsync<object>(_cacheMock.Object, key, new HybridCacheEntryOptions(), CancellationToken.None);

        // Assert
        Assert.That(exists, Is.False);
        Assert.That(value, Is.Null);
    }

    /// <summary>
    /// Verifies that the existence probe excludes the distributed (L2) cache from the temporary entry it creates on a miss.
    /// </summary>
    /// <remarks>
    /// HybridCache has no "try get" operation, so the probe calls <c>GetOrCreateAsync</c> with a factory that records the
    /// miss and returns null. HybridCache stores whatever that factory returns, which is why a miss leaves a temporary
    /// null entry that the probe then has to remove.
    /// HybridCache writes a factory result to L2 in the background, after <c>GetOrCreateAsync</c> has returned to the caller.
    /// If the probe's temporary null entry were written to L2, that write could complete after the probe's own
    /// <c>RemoveAsync</c>. Other servers, or this server once its local entry expired, would then read a cached null
    /// for a key that exists, and skip the database. That would make published content resolve to nothing (see
    /// https://github.com/umbraco/Umbraco-CMS/issues/23405 and https://github.com/umbraco/Umbraco-CMS/issues/24066).
    /// </remarks>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    [Test]
    public async Task TryGetValueAsync_ShouldNotWriteProbeEntryToDistributedCache()
    {
        // Arrange
        string key = "test-key";
        var entryOptions = new HybridCacheEntryOptions
        {
            Expiration = TimeSpan.FromHours(1),
            LocalCacheExpiration = TimeSpan.FromMinutes(30),
        };
        HybridCacheEntryOptions? capturedOptions = null;

        _cacheMock
            .Setup(cache => cache.GetOrCreateAsync(
                key,
                It.IsAny<Func<CancellationToken, ValueTask<ContentCacheNode?>>>(),
                It.IsAny<Func<Func<CancellationToken, ValueTask<ContentCacheNode?>>, CancellationToken, ValueTask<ContentCacheNode?>>>(),
                It.IsAny<HybridCacheEntryOptions>(),
                null,
                CancellationToken.None))
            .Callback((
                string key,
                Func<CancellationToken, ValueTask<ContentCacheNode?>> state,
                Func<Func<CancellationToken, ValueTask<ContentCacheNode?>>, CancellationToken, ValueTask<ContentCacheNode?>> factory,
                HybridCacheEntryOptions? options,
                IEnumerable<string>? tags,
                CancellationToken token) => capturedOptions = options)
            .ReturnsAsync((ContentCacheNode?)null);

        // Act
        await HybridCacheExtensions.TryGetValueAsync<ContentCacheNode?>(_cacheMock.Object, key, entryOptions, CancellationToken.None);

        // Assert
        Assert.That(capturedOptions, Is.Not.Null);
        Assert.That(capturedOptions!.Flags?.HasFlag(HybridCacheEntryFlags.DisableDistributedCacheWrite), Is.True);
        Assert.That(capturedOptions.Expiration, Is.EqualTo(entryOptions.Expiration));
        Assert.That(capturedOptions.LocalCacheExpiration, Is.EqualTo(entryOptions.LocalCacheExpiration));
    }

    /// <summary>
    /// Verifies that concurrent existence probes for the same key are serialized, including a probe that arrives
    /// while another caller is still waiting on the key's lock.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The per-key lock was previously removed when its holder released it, even if another caller was still waiting.
    /// A third caller then created a second lock for the same key, so two probes could be inside
    /// <c>GetOrCreateAsync</c> at once. HybridCache joins concurrent calls for a key into a single factory invocation,
    /// so the joining probe's own factory never ran. It reported the key as present with a null value, which callers
    /// treat as a cached "resolves to nothing", so they skipped the database read.
    /// </para>
    /// <para>
    /// Under concurrent cold-start traffic this dropped published children from <c>Children()</c> and left media pickers
    /// empty (see https://github.com/umbraco/Umbraco-CMS/issues/24066).
    /// </para>
    /// <para>
    /// The test drives three probes through an always-missing cache that holds each call open, so the interleaving is
    /// deterministic: A holds the lock, B waits, A completes, and C arrives while B is in flight.
    /// </para>
    /// </remarks>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    [Test]
    public async Task TryGetValueAsync_WhenProbedConcurrently_ShouldNeverOverlapProbesForTheSameKey()
    {
        // Arrange
        string key = Guid.NewGuid().ToString();
        var cache = new GatedHybridCache();

        // Act
        // - A enters the cache while B queues behind it on the key lock.
        Task<(bool Exists, ContentCacheNode? Value)> probeA = cache.TryGetValueAsync<ContentCacheNode?>(key, new HybridCacheEntryOptions(), CancellationToken.None);
        await cache.WaitForEntryAsync();
        Task<(bool Exists, ContentCacheNode? Value)> probeB = cache.TryGetValueAsync<ContentCacheNode?>(key, new HybridCacheEntryOptions(), CancellationToken.None);

        // - Once A completes, B takes over the lock. C arrives while B is still in the cache, so must queue behind it.
        cache.ReleaseNext();
        await cache.WaitForEntryAsync();
        await probeA;
        Task<(bool Exists, ContentCacheNode? Value)> probeC = cache.TryGetValueAsync<ContentCacheNode?>(key, new HybridCacheEntryOptions(), CancellationToken.None);
        var maxInFlightWhileBHeldTheLock = cache.MaxInFlight;

        cache.ReleaseNext();
        await cache.WaitForEntryAsync();
        cache.ReleaseNext();
        (bool Exists, ContentCacheNode? Value)[] results = await Task.WhenAll(probeA, probeB, probeC);

        // Assert
        Assert.That(maxInFlightWhileBHeldTheLock, Is.EqualTo(1));
        Assert.That(cache.MaxInFlight, Is.EqualTo(1));
        Assert.That(results.All(result => result.Exists is false), Is.True);
        Assert.That(HybridCacheExtensions.HasKeyLock(key), Is.False);
    }

    /// <summary>
    /// Verifies that a probe cancelled while waiting on the key's lock gives up its reference to that lock. The lock
    /// should be discarded once the holder completes, and later probes should proceed unblocked.
    /// </summary>
    /// <remarks>
    /// A lock is only removed once no caller holds or waits on it. A cancelled wait that kept its reference would leave
    /// the lock in place for the lifetime of the process, so one lock would leak for each such key.
    /// </remarks>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    [Test]
    public async Task TryGetValueAsync_WhenCancelledWhileWaitingForLock_ShouldReleaseTheLock()
    {
        // Arrange
        string key = Guid.NewGuid().ToString();
        var cache = new GatedHybridCache();
        using var cancellationTokenSource = new CancellationTokenSource();

        Task<(bool Exists, ContentCacheNode? Value)> holdingProbe = cache.TryGetValueAsync<ContentCacheNode?>(key, new HybridCacheEntryOptions(), CancellationToken.None);
        await cache.WaitForEntryAsync();
        Task<(bool Exists, ContentCacheNode? Value)> cancelledProbe = cache.TryGetValueAsync<ContentCacheNode?>(key, new HybridCacheEntryOptions(), cancellationTokenSource.Token);

        // Act
        cancellationTokenSource.Cancel();

        // Assert
        await Assert.ThatAsync(async () => await cancelledProbe, Throws.TypeOf<OperationCanceledException>());

        cache.ReleaseNext();
        await holdingProbe;
        Assert.That(HybridCacheExtensions.HasKeyLock(key), Is.False);

        Task<(bool Exists, ContentCacheNode? Value)> laterProbe = cache.TryGetValueAsync<ContentCacheNode?>(key, new HybridCacheEntryOptions(), CancellationToken.None);
        await cache.WaitForEntryAsync();
        cache.ReleaseNext();
        Assert.That((await laterProbe).Exists, Is.False);
        Assert.That(cache.MaxInFlight, Is.EqualTo(1));
    }

    /// <summary>
    /// A cache that always misses, holding each <see cref="GetOrCreateAsync{TState, T}"/> call until the test releases it,
    /// and recording how many calls were in flight at once.
    /// </summary>
    private sealed class GatedHybridCache : Microsoft.Extensions.Caching.Hybrid.HybridCache
    {
        private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

        private readonly object _sync = new();
        private readonly Queue<TaskCompletionSource> _gates = new();
        private readonly SemaphoreSlim _entered = new(0);
        private int _inFlight;

        public int MaxInFlight { get; private set; }

        public async Task WaitForEntryAsync()
        {
            if (await _entered.WaitAsync(_timeout) is false)
            {
                Assert.Fail("Timed out waiting for a probe to enter the cache.");
            }
        }

        public void ReleaseNext()
        {
            lock (_sync)
            {
                _gates.Dequeue().SetResult();
            }
        }

        public override async ValueTask<T> GetOrCreateAsync<TState, T>(
            string key,
            TState state,
            Func<TState, CancellationToken, ValueTask<T>> factory,
            HybridCacheEntryOptions? options = null,
            IEnumerable<string>? tags = null,
            CancellationToken cancellationToken = default)
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (_sync)
            {
                _inFlight++;
                MaxInFlight = Math.Max(MaxInFlight, _inFlight);
                _gates.Enqueue(gate);
            }

            _entered.Release();
            try
            {
                await gate.Task.WaitAsync(_timeout, cancellationToken);
            }
            finally
            {
                lock (_sync)
                {
                    _inFlight--;
                }
            }

            return await factory(state, cancellationToken);
        }

        public override ValueTask SetAsync<T>(string key, T value, HybridCacheEntryOptions? options = null, IEnumerable<string>? tags = null, CancellationToken cancellationToken = default)
            => ValueTask.CompletedTask;

        public override ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
            => ValueTask.CompletedTask;

        public override ValueTask RemoveByTagAsync(string tag, CancellationToken cancellationToken = default)
            => ValueTask.CompletedTask;
    }

    [Test]
    public async Task TryGetValueAsync_WhenValueComesFromDistributedCache_ShouldKeepItInMemoryForTheLocalCacheDuration()
    {
        // Arrange: the entry is only in the distributed cache, as after a restart.
        const string key = "distributed-only-key";
        var entryOptions = new HybridCacheEntryOptions
        {
            Expiration = TimeSpan.FromDays(365),
            LocalCacheExpiration = TimeSpan.FromDays(1),
        };
        var distributedCache = new TestDistributedCache();
        var clock = new TestClock { UtcNow = DateTimeOffset.UtcNow };

        await using ServiceProvider writer = CreateServiceProvider(distributedCache, clock);
        await writer.GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>().SetAsync(key, "value", entryOptions);

        await using ServiceProvider reader = CreateServiceProvider(distributedCache, clock);
        var cache = reader.GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await cache.TryGetValueAsync<string>(key, entryOptions, CancellationToken.None);

        // Act: past HybridCache's default lifetime, and with nothing left in the distributed cache to fall back to.
        await distributedCache.RemoveAsync(key);
        clock.UtcNow += TimeSpan.FromHours(1);
        (bool exists, string? value) = await cache.TryGetValueAsync<string>(key, entryOptions, CancellationToken.None);

        // Assert
        Assert.That(exists, Is.True);
        Assert.That(value, Is.EqualTo("value"));
    }

    private static ServiceProvider CreateServiceProvider(IDistributedCache distributedCache, ISystemClock clock)
    {
        var services = new ServiceCollection();
        services.AddMemoryCache(options => options.Clock = clock);
        services.AddSingleton(distributedCache);
        services.AddHybridCache();
        return services.BuildServiceProvider();
    }

    // HybridCache ignores a MemoryDistributedCache used as the distributed cache, but not a type derived from it.
    private sealed class TestDistributedCache : MemoryDistributedCache
    {
        public TestDistributedCache()
            : base(Options.Create(new MemoryDistributedCacheOptions()))
        {
        }
    }

    private sealed class TestClock : ISystemClock
    {
        public DateTimeOffset UtcNow { get; set; }
    }
}
