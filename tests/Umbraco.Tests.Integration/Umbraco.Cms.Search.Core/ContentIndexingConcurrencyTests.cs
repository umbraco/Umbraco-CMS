using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.HostedServices;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Search.Core.Persistence;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Search.Core;

/// <summary>
/// Verifies that content changes made while an earlier change is still being indexed leave both the index and the
/// persisted change-detection snapshots reflecting the latest content.
/// </summary>
public class ContentIndexingConcurrencyTests : ContentTestBase
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private SerialBackgroundTaskQueue _queue = null!;

    private GateContentIndexer _gate = null!;

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        base.CustomTestSetup(builder);

        _queue = new SerialBackgroundTaskQueue();
        _gate = new GateContentIndexer();

        // TestBase registers a no-op IIndexDocumentRepository, which would hide stale snapshots being replayed - use
        // the real, database-backed repository instead.
        builder.Services.AddUnique<IIndexDocumentRepository, IndexDocumentRepository>();
        builder.Services.AddUnique<IBackgroundTaskQueue>(_ => _queue);
        builder.Services.AddTransient<IContentIndexer>(_ => _gate);
    }

    [SetUp]
    public void SetupTest() => IndexerAndSearcher.Reset();

    [TearDown]
    public void StopQueue()
    {
        _gate.Release();
        _queue.Dispose();
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Index_Latest_Content_When_Changed_While_Previous_Change_Is_Being_Indexed(bool published)
    {
        IContentType contentType = new ContentTypeBuilder()
            .WithAlias("noProperties")
            .Build();
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        Content content = new ContentBuilder()
            .WithContentType(contentType)
            .WithName("Original")
            .Build();
        SaveAndPublishIfNeeded(content, published);
        await _queue.WaitUntilIdleAsync();
        Assert.That(IndexedNames(published), Is.EqualTo(new[] { "Original" }));

        // the first change is being indexed: its content is loaded, but its snapshot is not yet persisted
        _gate.Arm(published);
        Rename(content.Key, "First", published);
        await _gate.Reached.WaitAsync(Timeout);

        Rename(content.Key, "Second", published);

        _gate.Release();
        await _queue.WaitUntilIdleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(IndexedNames(published), Is.EqualTo(new[] { "Second" }), "The index does not reflect the latest content.");
            Assert.That(StoredNames(content.Key, published), Is.EqualTo(new[] { "Second" }), "The persisted snapshot does not reflect the latest content.");
        });
    }

    private void Rename(Guid key, string name, bool published)
    {
        IContent content = ContentService.GetById(key) ?? throw new InvalidOperationException("Content was not found");
        content.Name = name;
        SaveAndPublishIfNeeded(content, published);
    }

    private void SaveAndPublishIfNeeded(IContent content, bool published)
    {
        ContentService.Save(content);
        if (published)
        {
            ContentService.Publish(content, ["*"]);
        }
    }

    private string[] IndexedNames(bool published)
        => Names(IndexerAndSearcher.Dump(published ? IndexAliases.PublishedContent : IndexAliases.DraftContent).Single().Fields);

    private string[] StoredNames(Guid key, bool published)
    {
        using (GetRequiredService<ICoreScopeProvider>().CreateCoreScope(autoComplete: true))
        {
            IndexDocument document = GetRequiredService<IIndexDocumentRepository>().GetAsync(key, published).GetAwaiter().GetResult()
                                     ?? throw new InvalidOperationException("No persisted snapshot was found");
            return Names(document.Fields);
        }
    }

    private static string[] Names(IEnumerable<IndexField> fields)
        => fields
            .Where(field => field.FieldName == Constants.Search.FieldNames.Name)
            .SelectMany(field => field.Value.TextsR1 ?? [])
            .ToArray();

    // Blocks the first collection for the given publish state, after the content has been loaded.
    private sealed class GateContentIndexer : IContentIndexer
    {
        private readonly object _lock = new();
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private bool? _armedFor;

        public Task Reached => _reached.Task;

        public void Arm(bool published)
        {
            lock (_lock)
            {
                _armedFor = published;
            }
        }

        public void Release() => _release.TrySetResult();

        public async Task<IEnumerable<IndexField>> GetIndexFieldsAsync(IContentBase content, string?[] cultures, bool published, CancellationToken cancellationToken)
        {
            bool shouldBlock;
            lock (_lock)
            {
                shouldBlock = _armedFor == published;
                if (shouldBlock)
                {
                    _armedFor = null;
                }
            }

            if (shouldBlock)
            {
                _reached.TrySetResult();
                await _release.Task;
            }

            return [];
        }
    }

    // Runs queued work items one at a time on a thread of its own, like the hosted service does in production, so the
    // thread making content changes carries on while earlier changes are still being indexed.
    private sealed class SerialBackgroundTaskQueue : IBackgroundTaskQueue, IDisposable
    {
        private readonly Channel<Func<CancellationToken, Task>> _channel = Channel.CreateUnbounded<Func<CancellationToken, Task>>();
        private readonly ConcurrentQueue<Exception> _failures = new();
        private readonly CancellationTokenSource _cancellationTokenSource = new();
        private readonly Task _consumer;
        private int _pending;
        private bool _disposed;

        public SerialBackgroundTaskQueue()
        {
            using (ExecutionContext.SuppressFlow())
            {
                _consumer = Task.Run(ConsumeAsync);
            }
        }

        public void QueueBackgroundWorkItem(Func<CancellationToken, Task> workItem)
        {
            Interlocked.Increment(ref _pending);
            _channel.Writer.TryWrite(workItem);
        }

        public Task<Func<CancellationToken, Task>?> DequeueAsync(CancellationToken cancellationToken)
            => throw new NotImplementedException($"{nameof(SerialBackgroundTaskQueue)} runs its own consumer, so {nameof(DequeueAsync)} is not implemented.");

        public async Task WaitUntilIdleAsync()
        {
            var stopwatch = Stopwatch.StartNew();
            while (Volatile.Read(ref _pending) > 0)
            {
                if (stopwatch.Elapsed > Timeout)
                {
                    throw new TimeoutException("Background work did not complete");
                }

                await Task.Delay(10);
            }

            if (_failures.IsEmpty is false)
            {
                throw new AggregateException(_failures);
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _channel.Writer.Complete();
            _cancellationTokenSource.Cancel();
            try
            {
                _consumer.GetAwaiter().GetResult();
            }
            catch (OperationCanceledException)
            {
            }

            _cancellationTokenSource.Dispose();
        }

        private async Task ConsumeAsync()
        {
            await foreach (Func<CancellationToken, Task> workItem in _channel.Reader.ReadAllAsync(_cancellationTokenSource.Token))
            {
                try
                {
                    await workItem(_cancellationTokenSource.Token);
                }
                catch (Exception ex)
                {
                    _failures.Enqueue(ex);
                }
                finally
                {
                    Interlocked.Decrement(ref _pending);
                }
            }
        }
    }
}
