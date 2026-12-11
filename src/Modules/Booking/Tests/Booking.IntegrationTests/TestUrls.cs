namespace Booking.IntegrationTests;

public static class TestUrls
{
    public const string Orders = "/orders";

    public static string GetRemoveOrderItemUrl(long orderId, long orderItemId) =>
        $"{Orders}/{orderId}/items/{orderItemId}";
}
