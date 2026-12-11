namespace Catalog.IntegrationTests;

public static class TestUrls
{
    public const string EventsPublish = "/events/{eventId}/publish";

    public static string GetEventPublishUrl(long eventId)
    {
        return EventsPublish.Replace("{eventId}", eventId.ToString());
    }
}
