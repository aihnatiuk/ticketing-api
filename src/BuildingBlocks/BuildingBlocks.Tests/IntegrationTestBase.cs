using System.Net.Http.Headers;
using System.Text.Json;
using BuildingBlocks.Infrastructure.Messaging.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BuildingBlocks.Tests;

public abstract class IntegrationTestBase : IAsyncLifetime
{
    private readonly IntegrationTestWebApplicationFactory _factory;
    private readonly AsyncServiceScope _testScope;

    protected readonly CancellationToken CancellationToken = TestContext.Current.CancellationToken;

    protected IntegrationTestBase(IntegrationTestWebApplicationFactory factory)
    {
        _factory = factory;

        ApiClient = factory.CreateClient();
        ApiClient.DefaultRequestHeaders.CacheControl = new CacheControlHeaderValue { NoStore = true, NoCache = true };

        _testScope = factory.Services.CreateAsyncScope();
        Services = _testScope.ServiceProvider;
    }

    public HttpClient ApiClient { get; }

    public IServiceProvider Services { get; }

    public virtual async ValueTask InitializeAsync() => await _factory.ResetDatabaseAsync();

    public virtual async ValueTask DisposeAsync()
    {
        ApiClient.Dispose();
        await _testScope.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    protected async Task<TEvent> GetSingleOutboxEventAsync<TContext, TEvent>()
        where TContext : DbContext
        where TEvent : class
    {
        string eventType = typeof(TEvent).FullName!;

        List<OutboxMessage> outboxList = await GetOutboxQuery<TContext>()
            .Where(x => x.Type == eventType)
            .ToListAsync(CancellationToken);

        OutboxMessage outbox = Assert.Single(outboxList);

        return DeserializeOutboxMessage<TEvent>(outbox);
    }

    private static TEvent DeserializeOutboxMessage<TEvent>(OutboxMessage outboxMessage)
        where TEvent : class
    {
        return JsonSerializer.Deserialize<TEvent>(outboxMessage.Payload)
            ?? throw new InvalidOperationException(
                $"Failed to deserialize outbox message with Id {outboxMessage.Id} to type {typeof(TEvent).FullName}"
            );
    }

    private IQueryable<OutboxMessage> GetOutboxQuery<TContext>()
        where TContext : DbContext
    {
        TContext dbContext = Services.GetRequiredService<TContext>();
        return dbContext.Set<OutboxMessage>().AsNoTracking().OrderBy(m => m.OccurredAt);
    }
}
