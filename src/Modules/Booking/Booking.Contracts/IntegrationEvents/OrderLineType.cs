using System.Text.Json.Serialization;

namespace Booking.Contracts.IntegrationEvents;

/// <summary>
/// The kind of a purchased order item.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderLineType
{
    DedicatedSeat = 0,
    GeneralAdmission = 1,
}
