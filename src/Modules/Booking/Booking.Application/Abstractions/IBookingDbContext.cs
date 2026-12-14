using Booking.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Booking.Application.Abstractions;

public interface IBookingDbContext
{
    DbSet<DedicatedSeat> DedicatedSeats { get; }

    DbSet<GeneralAdmission> GeneralAdmissions { get; }

    DbSet<Order> Orders { get; }

    DbSet<OrderItem> OrderItems { get; }
}
