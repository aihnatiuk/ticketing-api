using System.Net.Http.Headers;
using BuildingBlocks.Tests.Fakes.Mailtrap;
using E2ETests.ApiClients;
using E2ETests.Utils;

namespace E2ETests;

public class E2ETestBase : IAsyncLifetime
{
    private readonly E2ETestWebApplicationFactory _factory;
    private readonly HttpClient _apiClient;

    protected readonly CancellationToken CancellationToken = TestContext.Current.CancellationToken;

    public E2ETestBase(E2ETestWebApplicationFactory factory)
    {
        _factory = factory;

        _apiClient = _factory.CreateClient();
        _apiClient.DefaultRequestHeaders.CacheControl = new CacheControlHeaderValue { NoStore = true, NoCache = true };

        CatalogApi = new CatalogApi(_apiClient);
        BookingApi = new BookingApi(_apiClient);
        PaymentApi = new PaymentApi(_apiClient);

        TestScenario = new TestScenario(CatalogApi, BookingApi, CancellationToken);
        MailtrapEmailClientFake = new SendEmailClientFake();
    }

    protected CatalogApi CatalogApi { get; }

    protected BookingApi BookingApi { get; }

    protected PaymentApi PaymentApi { get; }

    protected TestScenario TestScenario { get; }

    protected SendEmailClientFake MailtrapEmailClientFake { get; }

    public async ValueTask InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        _factory.MailtrapSendEmailClient = MailtrapEmailClientFake;
    }

    public ValueTask DisposeAsync()
    {
        _apiClient.Dispose();
        GC.SuppressFinalize(this);

        return ValueTask.CompletedTask;
    }
}
