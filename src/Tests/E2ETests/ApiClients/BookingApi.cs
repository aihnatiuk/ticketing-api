using System.Net;
using System.Net.Http.Json;
using Booking.Application.Features.Availability.GetAvailability;
using Booking.Application.Features.Orders.Common;
using Booking.Application.Features.Orders.CreateOrder;
using Booking.Application.Features.Orders.InitiatePayment;

namespace E2ETests.ApiClients;

public sealed class BookingApi(HttpClient httpClient)
{
    public async Task<AvailabilityDto?> GetAvailabilityAsync(
        long eventId,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage responseMessage = await httpClient.GetAsync(
            $"events/{eventId}/availability",
            cancellationToken
        );
        if (responseMessage.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await responseMessage.EnsureApiSuccessAsync(cancellationToken);

        return await responseMessage.ReadApiResponseAsync<AvailabilityDto>(cancellationToken);
    }

    public async Task<OrderDto> GetOrderAsync(long orderId, CancellationToken cancellationToken)
    {
        HttpResponseMessage responseMessage = await httpClient.GetAsync(
            $"orders/{orderId}",
            cancellationToken
        );

        await responseMessage.EnsureApiSuccessAsync(cancellationToken);

        return await responseMessage.ReadApiResponseAsync<OrderDto>(cancellationToken);
    }

    public async Task<OrderDto> CreateOrderAsync(
        CreateOrderCommand command,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage responseMessage = await httpClient.PostAsJsonAsync(
            "orders",
            command,
            cancellationToken
        );

        await responseMessage.EnsureApiSuccessAsync(cancellationToken);

        return await responseMessage.ReadApiResponseAsync<OrderDto>(cancellationToken);
    }

    public async Task<OrderDto> AddItemsToOrderAsync(
        long orderId,
        OrderItemsRequestDto items,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage responseMessage = await httpClient.PostAsJsonAsync(
            $"orders/{orderId}/items",
            items,
            cancellationToken
        );

        await responseMessage.EnsureApiSuccessAsync(cancellationToken);

        return await responseMessage.ReadApiResponseAsync<OrderDto>(cancellationToken);
    }

    public async Task<OrderDto> RemoveItemFromOrderAsync(
        long orderId,
        long orderItemId,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage responseMessage = await httpClient.DeleteAsync(
            $"orders/{orderId}/items/{orderItemId}",
            cancellationToken
        );

        await responseMessage.EnsureApiSuccessAsync(cancellationToken);

        return await responseMessage.ReadApiResponseAsync<OrderDto>(cancellationToken);
    }

    public async Task<PaymentInitiatedDto> InitiatePaymentAsync(
        long orderId,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage responseMessage = await httpClient.PostAsync(
            $"orders/{orderId}/payment",
            content: null,
            cancellationToken
        );

        await responseMessage.EnsureApiSuccessAsync(cancellationToken);

        return await responseMessage.ReadApiResponseAsync<PaymentInitiatedDto>(cancellationToken);
    }
}
