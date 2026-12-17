using BuildingBlocks.Contracts;

namespace Booking.Contracts;

public interface IBookingModule : IModule
{
    const string Name = "booking";

    static string IModule.ModuleName => Name;
}
